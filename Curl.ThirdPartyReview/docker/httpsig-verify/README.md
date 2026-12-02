# curlreview/httpsig-verify:1

RFC 9421 HTTP Message Signatures verifier for the port's `--httpsig-*` extension options. ~150 lines of Go on
`yaronf/httpsign` v0.6.5 `WrapHandler`; the same binary can also **sign** a request so reference curl (which cannot
sign) can send it.

- Keys: the **published RFC 9421 Appendix B.1 test keys** (not secrets):
  `keyid="test-shared-secret"` (B.1.5, `hmac-sha256`) and `keyid="test-key-ed25519"` (B.1.4, `ed25519`).
  The server picks the key from the `keyid` of the first signature label in `Signature-Input`.
- Required covered components: `@method`, `@authority`, `@path`. Extra covered headers are verified too.
- `created` must be within the last 300 s (and at most 30 s in the future).
- Any path except `/health` is protected: 200 `verified ...` when valid, 401 `signature not verified: <reason>` otherwise.

Build: `docker build -t curlreview/httpsig-verify:1 .` (builder `golang:1.27.4-alpine3.24`, runtime `alpine:3.24.4`).

Run: `docker run -d --name hsig -p 127.0.0.1:<PORT>:8080 curlreview/httpsig-verify:1`

Smoke (Git Bash; reference curl sends headers produced by the signer):

```
U="http://127.0.0.1:<PORT>/api/items?x=1"
mapfile -t H < <(docker run --rm curlreview/httpsig-verify:1 sign ed25519 GET "$U" "X-Test: a")   # or: sign hmac ...
curl -s -w ' [%{http_code}]\n' -H "${H[0]}" -H "${H[1]}" -H "X-Test: a" "$U"   # 200 verified GET /api/items?x=1 signatures=[sig1]
curl -s -w ' [%{http_code}]\n' -H "${H[0]}" -H "${H[1]}" -H "X-Test: b" "$U"   # 401 signature verification failed
curl -s -w ' [%{http_code}]\n' "$U"                                            # 401 could not fetch a Verifier (unsigned)
```

Result (2026-12-02): hmac and ed25519 both 200 when valid; tampered header, changed path, changed method and unsigned
all 401.

Gotchas:
- `httpsign` v0.6.5 needs Go 1.27; a 1.25 builder fails with `requires go >= 1.27.0`.
- `@authority` is the `Host` header: sign with the exact host:port the client will send.
- The signer stamps `created` at signing time; sign again if more than 300 s pass.
- No `Content-Digest` is required; if a client signs `content-digest`, the wrapper also checks the digest over the body.
