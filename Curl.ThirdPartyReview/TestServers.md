# Test servers used by fitness reviews

This file records every Docker image the reviews use as a **test server**, and why. Keep it current:
when a run uses a new image, or uses an image for a new reason, add it here in the same commit as the report.

## How Docker is used

- The .NET port under test is **never** run inside Docker. It runs on the Windows host (`curl.exe`) and in WSL Ubuntu
  (the Linux build), next to the reference curls.
- Docker only supplies **real protocol servers**. Python mocks can return any reply, including malformed ones, which is
  needed for edge cases. A real server checks that the port interoperates with real software: real password checking,
  real SASL, real wire formats.
- Each review agent names its containers with its own agent ID prefix (for example `d6-dovecot`), maps ports only inside
  its assigned port range, and removes only its own containers when it finishes. Containers are never left running.
  Images stay cached so the next run can reuse them.
- Docker Desktop is at `%LOCALAPPDATA%\Programs\DockerDesktop\Docker Desktop.exe`. Start it before launching agents.

## Images

| Image | Part | Protocols tested | Why a real server | First used |
|---|---|---|---|---|
| `osixia/openldap:1.5.0` | A | ldap, ldaps | Real OpenLDAP for binds, SASL (DIGEST-MD5, PLAIN), StartTLS and search output, compared with WinLDAP and OpenLDAP curl | 2026-11 (early runs) |
| `dovecot/dovecot:2.3.21` | A | imap, pop3 (plain, STARTTLS, imaps, pop3s) | Real SASL: PLAIN, LOGIN, CRAM-MD5, DIGEST-MD5, SCRAM, APOP. Its quoted DIGEST-MD5 challenge found STD-200; its lack of OAuth found STD-199 | 2026-11-24T1358 |
| `greenmail/standalone:2.1.2` | A | imap, pop3, smtp (and imaps, pop3s, smtps) | Mail delivery is verified end to end: send with SMTP, read back with IMAP/POP3. Covers dot-stuffing, MIME `-F`, APPEND, DELE | 2026-11-24T1358 |
| `dperson/samba` | A | smb, smbs | Real Samba 4 with real NTLM password checking (impacket, used before, accepts any password). Byte-identical upload/download checks on both port builds | 2026-11-24T1358 |
| `eclipse-mosquitto:2` | A, B | mqtt, mqtts, mqtt5, mqtt5+ws | Real broker for publish/subscribe, retained messages, credentials | 2026-11 (early runs) |
| `rabbitmq:4-alpine` | B | amqp, amqp1, stomp | Real AMQP 0-9-1, native AMQP 1.0 and STOMP plugin | 2026-11 (early runs) |
| `nats:2-alpine` | B | nats, natss | Real NATS with token auth and `tls_required` | 2026-11 (early runs) |
| `redis:7-alpine` | B | redis, rediss | Real Redis with ACL users and a TLS port | 2026-11 (early runs) |
| `apache/kafka:3.9.0` | B | kafka, kafkas | Real KRaft broker with PLAINTEXT, SCRAM-only and SASL_SSL listeners | 2026-11 (early runs) |
| `prosody/prosody` | B | xmpp, xmpps | Real XMPP server: STARTTLS required, SASL login, offline message storage to check the delivered body (found EXT-124) | 2026-11 (early runs) |
| `registry:2` | B | oci | Real OCI registry for push/pull, digests, blob redirects | 2026-11 (early runs) |
| `chrislusf/seaweedfs` | B | s3 | Real S3-compatible server with SigV4 identities: multipart uploads, special-character keys, error codes (found EXT-122) | 2026-11 (early runs) |
| `mcr.microsoft.com/azure-storage/azurite` | B | az, abfs, abfss | Azure Storage emulator with Shared Key auth over TLS: block-list uploads, listing | 2026-11 (early runs) |
| `fsouza/fake-gcs-server` | B | gs | GCS emulator for reads and listing. It rejects XML-API PUT, so gs uploads stay untested | 2026-11 (early runs) |

## Images on this machine that the reviews did not create

`a6-img`, `darkfactory-cell`, `mcr.microsoft.com/dotnet/sdk:11.0` and an untagged `alpine` are on the machine. No review
run is recorded as creating them. Do not remove them as review clean-up.
