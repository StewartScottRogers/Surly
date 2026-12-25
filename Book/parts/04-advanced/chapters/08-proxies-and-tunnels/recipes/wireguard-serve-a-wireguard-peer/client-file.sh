#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Writes the wg-quick file for one client of surl's WireGuard peer.
# Usage: sh client-file.sh <surl's port> <client's private key file> <client's tunnel address>
cat <<END
[Interface]
PrivateKey = $(cat "$2")
Address = $3/32

[Peer]
PublicKey = o36t54TthDR49N+nj4R6A2d9RTATGMZwrfnzYDhbgmY=
Endpoint = 127.0.0.1:$1
AllowedIPs = 10.77.0.0/24
END
