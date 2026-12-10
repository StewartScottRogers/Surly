# curlreview/apache-gssapi:1

Apache 2.4 (Debian bookworm) with `mod_auth_gssapi` 1.6.4 and **gss-ntlmssp 1.3.2 built from source**: a Linux
stand-in for IIS Windows Authentication. It answers HTTP `Negotiate` (Kerberos) and `NTLM`.

| Path | Challenge | Accepts |
|---|---|---|
| `/hello.txt` | none | anonymous |
| `/negotiate/` | `WWW-Authenticate: Negotiate` | Kerberos (`HTTP/web.test.local@TEST.LOCAL`) |
| `/ntlm/` | `Negotiate` and `NTLM` | NTLM (`TEST\ntlmuser` / `NtlmPass-2026`, from `ntlm_users`) |
| `/both/` | `Negotiate` and `NTLM` | Kerberos or NTLM |

Kerberos keys come from `curlreview/krb5-kdc:1`: share its `/keytabs` volume (it writes `service.keytab` for
`HTTP/web.test.local`). Credentials are test-only.

## Build and run

```
docker build -t curlreview/apache-gssapi:1 docker/apache-gssapi
docker network create <net>
docker volume create <keytabs>
docker run -d --name kdc --hostname kdc --network <net> --network-alias kdc -v <keytabs>:/keytabs curlreview/krb5-kdc:1
docker exec kdc chmod 644 /keytabs/service.keytab
MSYS_NO_PATHCONV=1 docker run -d --name web --hostname web.test.local --network <net> --network-alias web.test.local \
  -p 127.0.0.1:<P>:80 -v <keytabs>:/keytabs:ro curlreview/apache-gssapi:1
```

Clean up with `docker rm -fv web kdc`, `docker volume rm <keytabs>`, `docker network rm <net>`.
Add `-e GSSNTLMSSP_DEBUG=/tmp/ntlm.log` (then `touch` and `chmod 666` it) to trace NTLM decisions.

## Smoke results (2026-11-25, two runs each)

| Client | Case | Result |
|---|---|---|
| Linux curl 7.88 (GSS-API, `krb5.conf` from `docker/krb5-kdc`) | `kinit test` then `--negotiate -u :` on `/negotiate/` and `/both/` | 200 |
| Linux curl 7.88 | `--negotiate -u :` with no ticket | 401 |
| **Git for Windows curl 8.22 (SSPI)** | `--ntlm -u 'TEST\ntlmuser:NtlmPass-2026'` on `/ntlm/` | **200** |
| Git for Windows curl 8.22 | `--ntlm` with a wrong password | 401 |
| Git for Windows curl 8.22 | `--negotiate` / `--anyauth` with user:password | 401: SSPI refuses on the client side (`SEC_E_NO_CREDENTIALS`) and sends no token. A client limitation on a non-domain PC, not a server fault. |
| Linux curl 7.88, WSL curl 8.18 (curl's own NTLM) | `--ntlm` | **401** (see Limits) |

## Limits

- **curl's own NTLM (Linux builds, and the port if it builds messages the same way) is refused.** curl sends
  minimal NTLM messages without the optional version field. gss-ntlmssp 1.3.2 rejected the 32-byte type-1 message
  outright; the Dockerfile patches that one length check (MS-NLMP makes the field optional, and the library's own
  decoder already handles its absence). The type-3 message is still rejected inside `ntlm_decode_auth_msg`
  (`gss_sec_ctx.c:838`, ERR_DECODE); not yet diagnosed. Until then, compare the port's NTLM against the Windows
  reference curl here, or against the Python NTLM mock.
- Windows `--negotiate` cannot be compared here (client-side SSPI refusal above); Kerberos is compared with Linux curl.
- NTLM through `Negotiate` (SPNEGO-wrapped NTLM) is untested.
- This is Apache plus gss-ntlmssp, not Microsoft's server: IIS-specific behaviour (header order, connection binding
  details) is only approximated. The IIS plan stays in `docker/iis/`.
