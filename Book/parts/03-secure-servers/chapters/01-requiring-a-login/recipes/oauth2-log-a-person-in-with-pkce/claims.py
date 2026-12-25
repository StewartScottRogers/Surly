# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Reads token answers, one a line, and prints each one's error or the claims in its ID token.
# It decodes the token and does not check the signature.
# Usage: python3 claims.py < answers
import base64
import json
import sys

for line in sys.stdin:
    answer = json.loads(line)
    if "error" in answer:
        print(answer["error"])
        continue
    payload = answer["id_token"].split(".")[1]
    claims = json.loads(base64.urlsafe_b64decode(payload + "=" * (-len(payload) % 4)))
    print(" ".join(f"{name}={claims[name]}" for name in ("sub", "aud", "nonce", "email")))
