/* Minimal libcurl client for Debian's GnuTLS libcurl flavour (Debian ships no
   curl binary for it). Usage: curl-gnutls [-k] [--cacert F] [--connect-to H:P:H2:P2] [--resolve H:P:IP]
   [--http3-only|--http3|--http2|--http1.1] [-v] URL
   Prints the body to stdout and "backend=... http_version=... status=..." to stderr. Exit = CURLcode. */
#include <stdio.h>
#include <string.h>
#include <curl/curl.h>
int main(int argc, char **argv) {
  const char *url = NULL, *cacert = NULL; struct curl_slist *ct = NULL, *rs = NULL; int insecure = 0, verbose = 0;
  long ver = CURL_HTTP_VERSION_NONE;
  for (int i = 1; i < argc; i++) {
    if (!strcmp(argv[i], "-k")) insecure = 1;
    else if (!strcmp(argv[i], "-v")) verbose = 1;
    else if (!strcmp(argv[i], "--cacert") && i + 1 < argc) cacert = argv[++i];
    else if (!strcmp(argv[i], "--connect-to") && i + 1 < argc) ct = curl_slist_append(ct, argv[++i]);
    else if (!strcmp(argv[i], "--resolve") && i + 1 < argc) rs = curl_slist_append(rs, argv[++i]);
    else if (!strcmp(argv[i], "--http3-only")) ver = CURL_HTTP_VERSION_3ONLY;
    else if (!strcmp(argv[i], "--http3")) ver = CURL_HTTP_VERSION_3;
    else if (!strcmp(argv[i], "--http2")) ver = CURL_HTTP_VERSION_2TLS;
    else if (!strcmp(argv[i], "--http1.1")) ver = CURL_HTTP_VERSION_1_1;
    else if (!strcmp(argv[i], "-V")) { printf("%s\n", curl_version()); return 0; }
    else url = argv[i];
  }
  if (!url) { fprintf(stderr, "usage: curl-gnutls [-k] [--cacert F] [--http3-only] [-v] URL\n"); return 2; }
  curl_global_init(CURL_GLOBAL_DEFAULT);
  CURL *h = curl_easy_init();
  curl_easy_setopt(h, CURLOPT_URL, url);
  curl_easy_setopt(h, CURLOPT_HTTP_VERSION, ver);
  curl_easy_setopt(h, CURLOPT_VERBOSE, (long)verbose);
  if (insecure) { curl_easy_setopt(h, CURLOPT_SSL_VERIFYPEER, 0L); curl_easy_setopt(h, CURLOPT_SSL_VERIFYHOST, 0L); }
  if (cacert) curl_easy_setopt(h, CURLOPT_CAINFO, cacert);
  if (ct) curl_easy_setopt(h, CURLOPT_CONNECT_TO, ct);
  if (rs) curl_easy_setopt(h, CURLOPT_RESOLVE, rs);
  CURLcode rc = curl_easy_perform(h);
  long code = 0, hv = 0;
  curl_easy_getinfo(h, CURLINFO_RESPONSE_CODE, &code);
  curl_easy_getinfo(h, CURLINFO_HTTP_VERSION, &hv);
  const char *hvs = hv == CURL_HTTP_VERSION_3 ? "3" : hv == CURL_HTTP_VERSION_2_0 ? "2" : hv == CURL_HTTP_VERSION_1_1 ? "1.1" : "?";
  fprintf(stderr, "\nbackend=%s http_version=%s status=%ld rc=%d %s\n",
          curl_version_info(CURLVERSION_NOW)->ssl_version, hvs, code, rc, rc ? curl_easy_strerror(rc) : "");
  curl_easy_cleanup(h);
  return (int)rc;
}
