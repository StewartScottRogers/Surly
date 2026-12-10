# GOOG4-HMAC-SHA256 header-signed GET; argv: host port accessId secret path payloadmode(empty|unsigned|header)
import sys, hashlib, hmac, datetime, http.client
host, port, ak, sk, path, mode = sys.argv[1:7]
H=lambda b: hashlib.sha256(b).hexdigest(); hm=lambda k,m: hmac.new(k,m.encode(),hashlib.sha256).digest()
t=datetime.datetime.now(datetime.timezone.utc).strftime("%Y%m%dT%H%M%SZ"); d=t[:8]; scope=f"{d}/auto/storage/goog4_request"
ph = "UNSIGNED-PAYLOAD" if mode=="unsigned" else H(b"")
h={"host":f"{host}:{port}","x-goog-date":t}
if mode=="header": h["x-goog-content-sha256"]=ph
sh=sorted(h); creq="\n".join(["GET",path,"",*[f"{k}:{h[k]}" for k in sh],"",";".join(sh),ph])
k=hm(hm(hm(hm(("GOOG4"+sk).encode(),d),"auto"),"storage"),"goog4_request")
sig=hmac.new(k,"\n".join(["GOOG4-HMAC-SHA256",t,scope,H(creq.encode())]).encode(),hashlib.sha256).hexdigest()
c=http.client.HTTPConnection(host,int(port)); h2={x:h[x] for x in h if x!="host"}
h2["Authorization"]=f"GOOG4-HMAC-SHA256 Credential={ak}/{scope}, SignedHeaders={';'.join(sh)}, Signature={sig}"
c.request("GET",path,headers=h2); r=c.getresponse(); print(mode, r.status, r.read()[:120])
