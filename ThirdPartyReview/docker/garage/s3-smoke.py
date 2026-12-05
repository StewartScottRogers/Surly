# S3 smoke with boto3: put/get, 6 MiB upload_fileobj, multipart, SigV4 presigned GET (+ tampered), wrong secret.
# argv: endpoint region access-key secret bucket
import sys, boto3, botocore, urllib.request
from botocore.config import Config
ep, region, key, sec, bucket = sys.argv[1:6]
def cli(s, **kw): return boto3.client("s3", endpoint_url=ep, region_name=region, aws_access_key_id=key, aws_secret_access_key=s, config=Config(signature_version="s3v4", s3={"addressing_style":"path"}, **kw))
s3 = cli(sec)
try: s3.create_bucket(Bucket=bucket)
except Exception as e: print("create_bucket:", type(e).__name__, str(e)[:80])
s3.put_object(Bucket=bucket, Key="b.txt", Body=b"hello boto")
print("get:", s3.get_object(Bucket=bucket, Key="b.txt")["Body"].read())
# streaming aws-chunked upload (unsigned payload trailer checksum, boto default since 1.36)
s3c = cli(sec, request_checksum_calculation="when_supported")
import io
s3c.upload_fileobj(io.BytesIO(b"x"*(6*1024*1024)), bucket, "big.bin")
print("big size:", s3.head_object(Bucket=bucket, Key="big.bin")["ContentLength"])
mp = s3.create_multipart_upload(Bucket=bucket, Key="mp.bin")
p1 = s3.upload_part(Bucket=bucket, Key="mp.bin", UploadId=mp["UploadId"], PartNumber=1, Body=b"a"*5*1024*1024)
p2 = s3.upload_part(Bucket=bucket, Key="mp.bin", UploadId=mp["UploadId"], PartNumber=2, Body=b"b"*10)
s3.complete_multipart_upload(Bucket=bucket, Key="mp.bin", UploadId=mp["UploadId"], MultipartUpload={"Parts":[{"PartNumber":1,"ETag":p1["ETag"]},{"PartNumber":2,"ETag":p2["ETag"]}]})
print("multipart size:", s3.head_object(Bucket=bucket, Key="mp.bin")["ContentLength"])
url = s3.generate_presigned_url("get_object", Params={"Bucket":bucket,"Key":"b.txt"}, ExpiresIn=300)
print("presigned:", urllib.request.urlopen(url).read())
try: urllib.request.urlopen(url.replace("X-Amz-Signature=", "X-Amz-Signature=0")); print("tampered presign: ACCEPTED")
except Exception as e: print("tampered presign:", e)
try: cli("wrong").get_object(Bucket=bucket, Key="b.txt"); print("bad secret: ACCEPTED")
except botocore.exceptions.ClientError as e: print("bad secret:", e.response["Error"]["Code"], e.response["ResponseMetadata"]["HTTPStatusCode"])
