import base64,hmac,hashlib,urllib.parse
acct="devstoreaccount1"; key=base64.b64decode("Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==")
sp="racwdl"; ss="b"; srt="sco"; st="2026-01-01T00:00:00Z"; se="2030-01-01T00:00:00Z"; spr="http"; sv="2019-12-12"
sts="\n".join([acct,sp,ss,srt,st,se,"",spr,sv,""])
sig=base64.b64encode(hmac.new(key,sts.encode(),hashlib.sha256).digest()).decode()
print(urllib.parse.urlencode(dict(sv=sv,ss=ss,srt=srt,sp=sp,st=st,se=se,spr=spr,sig=sig)))
