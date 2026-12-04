# STREAMING-AWS4-HMAC-SHA256-PAYLOAD (aws-chunked, signed chunks) PUT; argv: host port region key secret bucket objkey [tamper]
import sys, hashlib, hmac, datetime, http.client
host, port, region, ak, sk, bucket, key = sys.argv[1:8]; tamper = len(sys.argv) > 8
data = b"0123456789" * 7000  # 70000 bytes -> chunks 65536 + 4464 + 0
H = lambda b: hashlib.sha256(b).hexdigest()
def hm(k, m): return hmac.new(k, m.encode(), hashlib.sha256).digest()
now = datetime.datetime.now(datetime.timezone.utc); amz = now.strftime("%Y%m%dT%H%M%SZ"); day = amz[:8]
scope = f"{day}/{region}/s3/aws4_request"
kk = hm(hm(hm(hm(("AWS4"+sk).encode(), day), region), "s3"), "aws4_request")
CH = 65536; chunks = [data[i:i+CH] for i in range(0, len(data), CH)] + [b""]
def clen(c): return len(f"{len(c):x};chunk-signature=".encode()) + 64 + 2 + len(c) + 2
body_len = sum(clen(c) for c in chunks)
hostport = f"{host}:{port}"
hdrs = {"host": hostport, "x-amz-content-sha256": "STREAMING-AWS4-HMAC-SHA256-PAYLOAD", "x-amz-date": amz,
        "x-amz-decoded-content-length": str(len(data)), "content-encoding": "aws-chunked", "content-length": str(body_len)}
sh = sorted(hdrs); creq = "\n".join(["PUT", f"/{bucket}/{key}", "", *[f"{h}:{hdrs[h]}" for h in sh], "", ";".join(sh), "STREAMING-AWS4-HMAC-SHA256-PAYLOAD"])
sts = "\n".join(["AWS4-HMAC-SHA256", amz, scope, H(creq.encode())])
seed = hmac.new(kk, sts.encode(), hashlib.sha256).hexdigest()
auth = f"AWS4-HMAC-SHA256 Credential={ak}/{scope}, SignedHeaders={';'.join(sh)}, Signature={seed}"
prev = seed; body = b""
for i, c in enumerate(chunks):
    s = hmac.new(kk, "\n".join(["AWS4-HMAC-SHA256-PAYLOAD", amz, scope, prev, H(b""), H(c)]).encode(), hashlib.sha256).hexdigest()
    prev = s
    if tamper and i == 1: s = ("0" if s[0] != "0" else "1") + s[1:]
    body += f"{len(c):x};chunk-signature={s}\r\n".encode() + c + b"\r\n"
conn = http.client.HTTPConnection(host, int(port)); h2 = dict(hdrs); h2["Authorization"] = auth; del h2["host"]
conn.request("PUT", f"/{bucket}/{key}", body=body, headers=h2); r = conn.getresponse()
print("tampered" if tamper else "valid", "PUT", r.status, r.read()[:160])
