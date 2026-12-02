# Prints an HS256 JWT for the Azure SignalR emulator (or Azure SignalR Service).
# usage: python -I jwt.py <audience-url> [user-id] [lifetime-seconds] [access-key]
# The default key is the emulator's fixed public test key from its startup banner.
import sys, json, time, hmac, hashlib, base64
aud = sys.argv[1]
sub = sys.argv[2] if len(sys.argv) > 2 else ""
life = int(sys.argv[3]) if len(sys.argv) > 3 else 3600
key = sys.argv[4] if len(sys.argv) > 4 else "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789ABCDEFGH"
b64 = lambda b: base64.urlsafe_b64encode(b).rstrip(b"=").decode()
now = int(time.time())
claims = {"aud": aud, "iat": now, "nbf": now, "exp": now + life}
if sub:
    claims["nameid"] = sub
head = b64(json.dumps({"alg": "HS256", "typ": "JWT"}).encode()) + "." + b64(json.dumps(claims).encode())
print(head + "." + b64(hmac.new(key.encode(), head.encode(), hashlib.sha256).digest()))
