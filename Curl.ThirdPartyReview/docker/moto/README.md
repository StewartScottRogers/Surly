# motoserver/moto:5.2.6

AWS service emulator (Python, Flask). With `INITIAL_NO_AUTH_ACTION_COUNT=N` the first N requests are not
authenticated and every later request has its **SigV4 signature checked** against IAM access keys created during
those N requests. Gives `--aws-sigv4` real STS, SQS, IAM, DynamoDB... endpoints beyond S3.

```
docker run -d --name moto -e INITIAL_NO_AUTH_ACTION_COUNT=3 -p 127.0.0.1:<P>:5000 motoserver/moto:5.2.6
```

Setup (the 3 unauthenticated actions; any signature works, curl's `--aws-sigv4` is used only to route to IAM):

```
C="C:/Program Files/Git/ucrt64/bin/curl.exe"; U=http://127.0.0.1:<P>/
"$C" -s --aws-sigv4 aws:amz:us-east-1:iam -u setup:setup -d 'Action=CreateUser&UserName=alice&Version=2010-05-08' $U
"$C" -s --aws-sigv4 aws:amz:us-east-1:iam -u setup:setup -d 'Action=PutUserPolicy&UserName=alice&PolicyName=all&PolicyDocument=%7B%22Version%22%3A%222012-10-17%22%2C%22Statement%22%3A%5B%7B%22Effect%22%3A%22Allow%22%2C%22Action%22%3A%22*%22%2C%22Resource%22%3A%22*%22%7D%5D%7D&Version=2010-05-08' $U
"$C" -s --aws-sigv4 aws:amz:us-east-1:iam -u setup:setup -d 'Action=CreateAccessKey&UserName=alice&Version=2010-05-08' $U
# -> <AccessKeyId>AKIA...</AccessKeyId> <SecretAccessKey>...</SecretAccessKey>  (random per container)
```

Clean up with `docker rm -fv moto`.

## Smoke results (2026-12-02, port 39060)

| Client | Command | Result |
|---|---|---|
| Git for Windows curl 8.22 | `--aws-sigv4 aws:amz:us-east-1:sts -u "$AK:$SK" -d 'Action=GetCallerIdentity&Version=2011-06-15' $U` | 200, `<Arn>arn:aws:iam::123456789012:user/alice` |
| Git for Windows curl 8.22 | same with `-u "$AK:wrongsecret"` | **403 `SignatureDoesNotMatch`** |
| Git for Windows curl 8.22 | same with an unknown key id | 403 `InvalidClientTokenId` |
| WSL curl 8.18 | GetCallerIdentity with the good key | 200, same ARN |
| WSL curl 8.18 | `--aws-sigv4 aws:amz:us-east-1:sqs ... -d 'Action=CreateQueue&QueueName=q1&Version=2012-11-05'` | 200, `<QueueUrl>.../123456789012/q1` |
| WSL curl 8.18 | SQS `ListQueues` with a bad secret | 403 `SignatureDoesNotMatch` |

## Gotchas

- Run WSL curl as `wsl -e curl ...` from Git Bash: plain `wsl curl` passes the line to bash, which splits `-d`
  bodies at `&`.
- **Moto does not check the credential-scope region**: signing for `eu-west-1` against this server still gets 200.
  Region mistakes in the port will not show here.
- A request with **no** `Authorization` header after the setup count gets **500** (moto KeyError), not 403.
- The counter is per container: restart the container to redo setup; keys change each time.
