#!/bin/sh
# OpenSSH 10 disables finite-field DH KEX by default; Git for Windows curl (libssh2 + WinCNG) needs it.
grep -q '^KexAlgorithms' /etc/ssh/sshd_config || echo 'KexAlgorithms +diffie-hellman-group14-sha256,diffie-hellman-group16-sha512,diffie-hellman-group-exchange-sha256' >> /etc/ssh/sshd_config
