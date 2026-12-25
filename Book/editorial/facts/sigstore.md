<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# sigstore facts
Checked against: Surl v0.4.0-preview.32 / Curl v0.4.0-preview.31, 2026-12-24, windows.

- `curl --sigstore-bundle b.json --sigstore-key release.pub [--sigstore-trusted-root r.json]`: the bundle has `verificationMaterial.publicKey.hint` and no certificate; the hint is not compared. Curl.Api: extension options `sigstore-key` and companions.
- Exit 60: another key `the bundle's signature does not verify with the key of --sigstore-key`; identity instead of key `the bundle is signed with a managed key, and --sigstore-key does not name it`; certificate bundle with a key `the bundle is signed with a certificate's key, not with the key of --sigstore-key`; no inclusion proof; a log not trusted `the bundle does not prove when it was signed`.
- Exit 2: a key with an identity, issuer or `--sigstore-root`; a key with no bundle. Exit 26: a file with no PEM public key.
- Test log entries: 1 to 3 belong to sigstore-verify-a-signed-download, 4 to sigstore-verify-with-a-public-key; `build/sigstore_log.py` signs them all again with one new log key, so give a new entry its own index.
