# Curl bug report, 2026-12-10 23:15

Found while writing the book's batch-18 recipes (ADR-0023: a triplet for each curl feature with no URL scheme). Build: Curl v0.4.0-preview.17 (3e981616e1), `curl 8.23.0 (Windows) libcurl/8.23.0 Schannel`, from nuget.org, win-x64. Each repro was run again on 2026-12-10 before this report was written. None of these has been filed before.

| # | Area | Finding | Severity |
|---|---|---|---|
| 1 | `--ws-extended-connect h2` | On `wss://`, curl offers no ALPN at all, so a TLS server cannot choose h2 and curl exits 16 | High: the feature cannot work over TLS |
| 2 | `--ohttp-relay` | `-d` is refused with exit 2, "--ohttp-relay cannot send a form (-F)" | Medium: no request with a body can go through a relay |
| 3 | `--ssh-jump` | The jump host's key is checked only against `$HOME/.ssh/known_hosts`; `--knownhosts` and `--hostpubsha256` have no effect on it | Low: a request, ADR-1167 says this is how it works today |

## 1. `--ws-extended-connect h2` offers no ALPN on wss://

ADR-1111 says: "`h2` asks for a TCP connection with ALPN `h2` (TLS for wss ...) and fails with exit 16 (HTTP/2) when a TLS server negotiates anything else." The ClientHello carries no ALPN extension at all, so every TLS server negotiates nothing and the transfer fails with exit 16.

Repro: a TLS server that prints the ALPN list each client offers. The probe used is `alpn_probe.py` (Python standard library; it reads extension 16 from the ClientHello); any server that logs ALPN does the same.

```
openssl req -x509 -newkey rsa:2048 -nodes -keyout k.pem -out c.pem -days 2 -subj "/CN=127.0.0.1"
python alpn_probe.py 47991 c.pem k.pem 2 &
curl -sk --ws-extended-connect h2 wss://127.0.0.1:47991/chat -d hi -m 5; echo "exit $?"
curl -sk --http2 https://127.0.0.1:47991/ -o /dev/null -m 3
```

Observed:

```
exit 16
client offered ALPN []; selected None                  <- --ws-extended-connect h2, wss://
client offered ALPN ['h2', 'http/1.1']; selected h2    <- --http2, https://
```

Expected: the wss:// ClientHello offers ALPN `h2`, the server selects it, and the WebSocket opens by extended CONNECT (RFC 8441). Over cleartext `ws://` with prior knowledge the same option works (the book's recipe passes 10 of 11 cases, all but the TLS one).

Book recipe that waits on this: `ws-extended-connect-open-a-websocket-over-http2` (parked, case `over-tls`), and its C# and agent twins.

## 2. `--ohttp-relay` refuses `-d`

ADR-1157 says the request sent through the relay carries "the `-d` body" and "`-d`'s form Content-Type where no line gives them". The option check refuses `-d` as if it were `-F`.

Repro (no server needed: the refusal comes before any connection; `not-keys.txt` is any file):

```
curl -sS -d name=ann --ohttp-relay http://127.0.0.1:9/relay --ohttp-keys not-keys.txt http://surl.test/; echo "exit $?"
curl -sS --ohttp-relay http://127.0.0.1:9/relay --ohttp-keys not-keys.txt http://surl.test/; echo "exit $?"
```

Observed:

```
curl: (2) --ohttp-relay cannot send a form (-F)
exit 2
curl: (8) Oblivious HTTP: The Oblivious HTTP key configuration list ends inside a configuration.
exit 8
```

Expected: the first command gets past the option check as the second does (and, with real keys and a relay, POSTs `name=ann` as `application/x-www-form-urlencoded` inside the encapsulated request). Only `-F` should be refused.

Book recipe affected: `ohttp-relay-send-a-request-through-oblivious-http` covers only requests with no body until this is fixed.

## 3. `--ssh-jump` ignores `--knownhosts` and `--hostpubsha256` for the jump host

ADR-1167 says the jump host's key "is checked against the user's known-hosts file", and that is what happens. But curl's own SFTP and SCP honour `--knownhosts` and `--hostpubsha256`, and with `--ssh-jump` there is no way to trust a jump host's key without writing to the user's own `~/.ssh/known_hosts` (`-k` does not help either). A test, a CI job or a container has to fake `HOME` to use it.

Repro (from the book's recipe `ssh-jump-reach-a-server-through-a-jump-host`, case `knownhosts-does-not-reach-jump`, which passes on this build): a surl SSH server as the jump host, a known-hosts file that trusts its key in `jumper/.ssh/known_hosts`, and `HOME` set to a folder with no known-hosts file.

```
ssh-keygen -t rsa -b 3072 -N "" -f host_key
surl --hostkey host_key --user alice:s3cret sftp://127.0.0.1:2222/ &
mkdir -p jumper/.ssh stranger
printf '[127.0.0.1]:2222 %s\n' "$(cut -d ' ' -f 1,2 host_key.pub)" > jumper/.ssh/known_hosts
HOME=$PWD/stranger curl -sS --knownhosts jumper/.ssh/known_hosts --ssh-jump alice:s3cret@127.0.0.1:2222 http://127.0.0.1:8080/hello.txt; echo "exit $?"
```

Observed: exit 60, "SSH jump host alice@127.0.0.1:2222 ... SSL peer certificate or SSH remote key was not OK". The same happens with `--hostpubsha256 <the key's SHA-256>` and with `-k`.

Asked: let `--knownhosts` and `--hostpubsha256` apply to the jump host as they do to SFTP and SCP (or give the jump host its own options), so a jump host can be trusted without touching the user's own known-hosts file. If ADR-1167 keeps the current behaviour, the book will say so; please tell us which.

## Filed

2026-12-10, by the Curl session, on work/dark-factory (Curl commit 119423173d): item 1 as BL-6716 (High), item 2 as BL-6717 (Normal), item 3 as BL-6718 (Normal). On item 3 Curl answered that ADR-1167 does not keep the current behaviour: `--knownhosts` is the file the jump host's key is checked against, `-k` skips the jump host's check, and `--hostpubsha256` pins the jump host when the target is not itself sftp or scp; a new ADR will supersede that part of ADR-1167. The fixes come in the next v0.4.0-preview tag; the book re-pins then, and the parked `ws-extended-connect-open-a-websocket-over-http2` and the ssh-jump and ohttp-relay recipes get revision tasks.
