<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: wireguard-serve-a-wireguard-peer

Independent review against Book/REVIEW.md, 2026-12-24, by a reviewer who did not write the recipe. It replaces the writer's own check.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI. surl's own help, decision records and source at that tag were read for the claims no case shows.

**Verdict: accept, minor findings fixed.**

1. Fixed: a reader with keys of their own was not told that `client-file.sh` holds the public half of the test `surl.key`. The Discussion now says so.
2. The committed keys are test keys, said in the text, in `recipe.yml` and in the keys themselves.
3. Accepted: the start warning of `--wireguard-accept-any-peer` has a citation (Surl ADR-0219) and no case.
4. Accepted: a bare `wireguard://` listen URL with no other option starts a peer nobody can use. The text does not claim otherwise; it is a fault for Surl.
5. Not run: `public-key-from-private` is left out on macOS, whose own openssl was not tried.
