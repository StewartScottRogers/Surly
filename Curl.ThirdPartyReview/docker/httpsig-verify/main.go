// curlreview/httpsig-verify: RFC 9421 HTTP Message Signatures verifier for --httpsig-* smoke tests.
// Keys are the PUBLISHED RFC 9421 Appendix B.1 test keys (not secrets):
//   keyid "test-shared-secret" (B.1.5, hmac-sha256), keyid "test-key-ed25519" (B.1.4, ed25519).
// Usage: httpsig-verify serve [addr]            (default :8080)
//        httpsig-verify sign <hmac|ed25519> <METHOD> <URL> [name:value ...]
//                                                 prints Signature-Input/Signature header lines for curl -H
package main

import (
	"crypto/ed25519"
	"crypto/x509"
	"encoding/base64"
	"encoding/pem"
	"fmt"
	"log"
	"net/http"
	"os"
	"strings"
	"time"

	"github.com/yaronf/httpsign"
)

// RFC 9421 B.1.5 test-shared-secret (published test value)
const hmacB64 = "uzvJfB4u3N0Jy4T7NZ75MDVcr8zSTInedJtkgcu46YW4XByzNJjxBdtjUkdJPBtbmHhIDi6pcl8jsasjlTMtDQ=="

// RFC 9421 B.1.4 test-key-ed25519 (published test values)
const edPub = "-----BEGIN PUBLIC KEY-----\nMCowBQYDK2VwAyEAJrQLj5P/89iXES9+vFgrIy29clF9CC/oPPsw3c5D0bs=\n-----END PUBLIC KEY-----\n"
const edPriv = "-----BEGIN PRIVATE KEY-----\nMC4CAQAwBQYDK2VwBCIEIJ+DYvh6SEqVTm50DFtMDoQikTmiCqirVv9mWG9qfSnF\n-----END PRIVATE KEY-----\n"

var required = []string{"@method", "@authority", "@path"}

func pemKey(s string, priv bool) any {
	b, _ := pem.Decode([]byte(s))
	var k any
	var err error
	if priv {
		k, err = x509.ParsePKCS8PrivateKey(b.Bytes)
	} else {
		k, err = x509.ParsePKIXPublicKey(b.Bytes)
	}
	if err != nil {
		log.Fatal(err)
	}
	return k
}

func fetchVerifier(r *http.Request) (string, *httpsign.Verifier) {
	names, err := httpsign.RequestSignatureNames(r, false)
	if err != nil || len(names) == 0 {
		return "sig1", nil // unsigned -> 401
	}
	d, err := httpsign.RequestDetails(names[0], r)
	if err != nil || d.KeyID == nil {
		return names[0], nil
	}
	cfg := httpsign.NewVerifyConfig().SetKeyID(*d.KeyID).SetNotOlderThan(300 * time.Second).SetNotNewerThan(30 * time.Second)
	f := *httpsign.NewFields().AddHeaders(required...)
	var v *httpsign.Verifier
	switch *d.KeyID {
	case "test-shared-secret":
		key, _ := base64.StdEncoding.DecodeString(hmacB64)
		v, err = httpsign.NewHMACSHA256Verifier(key, cfg, f)
	case "test-key-ed25519":
		v, err = httpsign.NewEd25519Verifier(pemKey(edPub, false).(ed25519.PublicKey), cfg, f)
	}
	if err != nil {
		return names[0], nil
	}
	return names[0], v
}

func notVerified(w http.ResponseWriter, _ *http.Request, l *log.Logger, err error) {
	l.Println("rejected:", err)
	w.Header().Set("Content-Type", "text/plain")
	w.WriteHeader(http.StatusUnauthorized)
	fmt.Fprintf(w, "signature not verified: %v\n", err)
}

func serve(addr string) {
	ok := http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		names, _ := httpsign.RequestSignatureNames(r, false)
		w.Header().Set("Content-Type", "text/plain")
		fmt.Fprintf(w, "verified %s %s signatures=%v\n", r.Method, r.URL.RequestURI(), names)
	})
	cfg := httpsign.NewHandlerConfig().SetFetchVerifier(fetchVerifier).SetReqNotVerified(notVerified)
	mux := http.NewServeMux()
	mux.HandleFunc("/health", func(w http.ResponseWriter, _ *http.Request) { fmt.Fprintln(w, "ok") })
	mux.Handle("/", httpsign.WrapHandler(ok, *cfg))
	log.Printf("listening on %s, required components %v", addr, required)
	log.Fatal(http.ListenAndServe(addr, mux))
}

func sign(alg, method, url string, hdrs []string) {
	req, err := http.NewRequest(method, url, nil)
	if err != nil {
		log.Fatal(err)
	}
	f := httpsign.NewFields().AddHeaders(required...)
	for _, h := range hdrs {
		n, v, _ := strings.Cut(h, ":")
		req.Header.Add(n, strings.TrimSpace(v))
		f.AddHeader(strings.ToLower(n))
	}
	var s *httpsign.Signer
	switch alg {
	case "hmac":
		key, _ := base64.StdEncoding.DecodeString(hmacB64)
		s, err = httpsign.NewHMACSHA256Signer(key, httpsign.NewSignConfig().SetKeyID("test-shared-secret"), *f)
	case "ed25519":
		s, err = httpsign.NewEd25519Signer(pemKey(edPriv, true).(ed25519.PrivateKey), httpsign.NewSignConfig().SetKeyID("test-key-ed25519"), *f)
	default:
		log.Fatal("alg must be hmac or ed25519")
	}
	if err != nil {
		log.Fatal(err)
	}
	si, sg, err := httpsign.SignRequest("sig1", *s, req)
	if err != nil {
		log.Fatal(err)
	}
	fmt.Printf("Signature-Input: %s\nSignature: %s\n", si, sg)
}

func main() {
	if len(os.Args) >= 5 && os.Args[1] == "sign" {
		sign(os.Args[2], os.Args[3], os.Args[4], os.Args[5:])
		return
	}
	addr := ":8080"
	if len(os.Args) >= 3 {
		addr = os.Args[2]
	}
	// sanity: the published public key must match the published private key
	if !pemKey(edPriv, true).(ed25519.PrivateKey).Public().(ed25519.PublicKey).Equal(pemKey(edPub, false).(ed25519.PublicKey)) {
		log.Fatal("RFC 9421 ed25519 test key pair mismatch")
	}
	serve(addr)
}
