#!/usr/bin/with-contenv bash
# OpenSSH 10 disables finite-field DH KEX by default. Git for Windows curl uses libssh2 with the
# WinCNG backend, which has no curve25519/ECDH, so re-enable the DH group KEX for it.
C=/config/sshd/sshd_config
grep -q '^KexAlgorithms' "$C" || echo 'KexAlgorithms +diffie-hellman-group14-sha256,diffie-hellman-group16-sha512,diffie-hellman-group-exchange-sha256' >> "$C"
