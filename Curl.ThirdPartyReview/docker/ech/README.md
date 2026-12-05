# curlreview/ech:1

TLS **Encrypted Client Hello** test server on Fedora 45 (pinned by digest), OpenSSL **4.0.3-1.fc45** and nginx
**1.30.7-2.fc45**. Three modes, chosen with `-e MODE=`:

| MODE | Server | Use |
|---|---|---|
| `www` (default) | `openssl s_server -WWW -tls1_3 -ech_key /ech/good.pem` | serves `/www` files (`/hello.txt`) |
| `status` | `openssl s_server -www ...` | status page; contains `ECH success: outer sni: public.test, inner sni: backend.test` |
| `nginx` | nginx `ssl_ech_file /ech/good.pem`, h2 on | body: `nginx ech_status=<SUCCESS/GREASE/NOT_TRIED/...> sni=<inner> outer=<outer>` |

At **container start** `entrypoint.sh` writes into `/ech` (nothing secret is in the image or repo):
`ca.crt` (CA for `--cacert`), server cert/key (SAN `backend.test`, `public.test`, `localhost`),
`good.pem` (ECH key the server loads, public_name `public.test`), `other.pem` (a key it does **not** load),
and `good.ecl` / `other.ecl`: the base64 ECHConfigList for `curl --ech ecl:<base64>`. The good ECHConfigList is
also printed in the log. Each container generates its own set.

No DNS HTTPS record is served: the client must get the config with `--ech ecl:`.

## Run

```
docker build -t curlreview/ech:1 docker/ech
docker network create <net>
docker run -d --name ech --network <net> --network-alias public.test --network-alias backend.test \
  -p 127.0.0.1:<P>:443 curlreview/ech:1            # add -e MODE=nginx or -e MODE=status
for f in ca.crt good.ecl other.ecl; do docker cp ech:/ech/$f <dir>/; done
```

Clean up with `docker rm -fv ech` and `docker network rm <net>`.

Reference ECH client: `i81b4u/byo-curl:8.23.0-2026120101` (curl 8.23, OpenSSL 4.1.1, `ECH` feature), on the same
network with `<dir>` mounted at `/e`. Fedora's curl and both host reference curls have no ECH. To test the port on
the host: `--ech hard --ech ecl:<good.ecl> --cacert ca.crt --resolve backend.test:<P>:127.0.0.1 https://backend.test:<P>/hello.txt`.

## Smoke results (2026-12-02; byo-curl in network `h1-net`)

| Server | byo-curl arguments (plus `--cacert /e/ca.crt`) | Result |
|---|---|---|
| s_server | `--ech hard --ech ecl:<good> https://backend.test/hello.txt` | exit 0, `ECH: result 'succeeded' (inner=backend.test, outer=public.test)`, body served |
| s_server | `--ech hard --ech ecl:<other>` | exit **101**; client sends `ECH required` alert, logs `retry_configs <good config>` and `ECH: rejected` |
| s_server | `--ech true --ech ecl:<other>` | also exit 101 (curl does not retry with the retry_configs) |
| s_server | `--ech grease` | 200; `sent GREASE, got retry-configs` |
| s_server | `--ech false` | 200 |
| s_server | `--ech hard` with no config | exit 35 |
| s_server (`status`) | `--ech hard --ech ecl:<good>` | page shows `ECH success: outer sni: public.test, inner sni: backend.test` |
| nginx | `--ech hard --ech ecl:<good> --connect-to ::ngx.test:443 https://backend.test/` | exit 0, HTTP/2, `ech_status=SUCCESS sni=backend.test outer=public.test` |
| nginx | `--ech hard --ech ecl:<other>` | exit 101, retry_configs logged |
| nginx | `--ech grease` / `--ech false` | `ech_status=GREASE` / `ech_status=NOT_TRIED` |
| s_server | Git for Windows curl 8.22, `--resolve backend.test:39020:127.0.0.1 --ssl-no-revoke` (no ECH) | 200 |

## Gotchas

- `s_server` handles one connection at a time and answers HTTP/1.0; use nginx mode for HTTP/2 or parallel tests.
- The retry_configs a client sees are the good config: a client that implements retry (curl 8.23 does not) can
  reconnect with them.
- `fedora:45` floats; the Dockerfile pins the digest and the RPM releases. Image ~330 MB.
