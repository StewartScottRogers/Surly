# Shared Key signer for Azurite (devstoreaccount1 uses Azurite's published well-known dev key, not a secret).
# usage: azsk.py VERB /container[/blob] "query k=v&.." content-length content-type [extra x-ms headers as k:v ...]
import sys,base64,hmac,hashlib,email.utils
acct="devstoreaccount1"; key=base64.b64decode("Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==")
verb,path,query,clen,ctype=sys.argv[1:6]; extra=sys.argv[6:]
date=email.utils.formatdate(usegmt=True)
h={"x-ms-date":date,"x-ms-version":"2025-11-05"}
for e in extra: k,v=e.split(":",1); h[k.lower()]=v
ch="".join(f"{k}:{h[k]}\n" for k in sorted(h))
cr=f"/{acct}/{acct}{path}"
if query:
  qs=sorted(p.split("=",1) for p in query.split("&"))
  cr+="".join(f"\n{k.lower()}:{v}" for k,v in qs)
sts="\n".join([verb,"","",clen if clen!="0" else "","",ctype,"","","","","","",])+"\n"+ch+cr
sig=base64.b64encode(hmac.new(key,sts.encode(),hashlib.sha256).digest()).decode()
for k in h: print(f"-H\n{k}: {h[k]}")
print(f"-H\nAuthorization: SharedKey {acct}:{sig}")
