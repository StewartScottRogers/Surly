# Prints an AWS SigV4 presigned GET URL (path style, region us-east-1, service s3).
# usage: python -I presign.py http://127.0.0.1:39490 /bucket/key ACCESS SECRET [expires-seconds]
import sys, hmac, hashlib, datetime, urllib.parse
base, path, ak, sk = sys.argv[1:5]
exp = sys.argv[5] if len(sys.argv) > 5 else "300"
host = urllib.parse.urlparse(base).netloc
now = datetime.datetime.now(datetime.timezone.utc)
amzdate, day = now.strftime("%Y%m%dT%H%M%SZ"), now.strftime("%Y%m%d")
scope = f"{day}/us-east-1/s3/aws4_request"
q = {"X-Amz-Algorithm": "AWS4-HMAC-SHA256", "X-Amz-Credential": f"{ak}/{scope}", "X-Amz-Date": amzdate,
     "X-Amz-Expires": exp, "X-Amz-SignedHeaders": "host"}
cq = "&".join(f"{urllib.parse.quote(k, safe='-_.~')}={urllib.parse.quote(v, safe='-_.~')}" for k, v in sorted(q.items()))
creq = "\n".join(["GET", urllib.parse.quote(path, safe="/-_.~"), cq, f"host:{host}\n", "host", "UNSIGNED-PAYLOAD"])
sts = "\n".join(["AWS4-HMAC-SHA256", amzdate, scope, hashlib.sha256(creq.encode()).hexdigest()])
k = ("AWS4" + sk).encode()
for part in (day, "us-east-1", "s3", "aws4_request"):
    k = hmac.new(k, part.encode(), hashlib.sha256).digest()
sig = hmac.new(k, sts.encode(), hashlib.sha256).hexdigest()
print(f"{base}{path}?{cq}&X-Amz-Signature={sig}")
