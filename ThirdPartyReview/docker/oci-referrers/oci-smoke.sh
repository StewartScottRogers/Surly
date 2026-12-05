#!/bin/bash
# usage: oci-smoke.sh BASEURL [curl extra args]
B=$1; shift; C="C:/Program Files/Git/ucrt64/bin/curl.exe"
W=$(mktemp -d); cd "$W"
c(){ "$C" -sS "$@" 2>&1 | grep -v '^WARNING: this libcurl'; }
sha(){ sha256sum "$1" | cut -d' ' -f1; }
printf 'hello oci' > blob; printf '{}' > cfg
for f in blob cfg; do
  d=sha256:$(sha $f)
  loc=$(c -i -X POST "$@" "$B/v2/smoke/app/blobs/uploads/" | tr -d '\r' | awk -F': ' 'tolower($1)=="location"{print $2}')
  case $loc in http*) ;; *) loc="$B$loc";; esac
  sep='?'; case $loc in *\?*) sep='&';; esac
  c -o /dev/null -w "blob $f PUT %{http_code}\n" -X PUT "$@" -H 'Content-Type: application/octet-stream' --data-binary @$f "$loc${sep}digest=$d"
done
bs=$(stat -c%s blob)
printf '{"schemaVersion":2,"mediaType":"application/vnd.oci.image.manifest.v1+json","config":{"mediaType":"application/vnd.oci.image.config.v1+json","digest":"sha256:%s","size":2},"layers":[{"mediaType":"application/vnd.oci.image.layer.v1.tar","digest":"sha256:%s","size":%s}]}' $(sha cfg) $(sha blob) $bs > m1
c -o /dev/null -w "manifest PUT %{http_code}\n" -X PUT "$@" -H 'Content-Type: application/vnd.oci.image.manifest.v1+json' --data-binary @m1 "$B/v2/smoke/app/manifests/v1"
md=sha256:$(sha m1); ms=$(stat -c%s m1)
printf '{"schemaVersion":2,"mediaType":"application/vnd.oci.image.manifest.v1+json","artifactType":"application/vnd.example.sbom","config":{"mediaType":"application/vnd.oci.empty.v1+json","digest":"sha256:44136fa355b3678a1146ad16f7e8649e94fb4fc21fe77e8310c060f61caaff8a","size":2},"layers":[{"mediaType":"application/vnd.oci.image.layer.v1.tar","digest":"sha256:%s","size":%s}],"subject":{"mediaType":"application/vnd.oci.image.manifest.v1+json","digest":"%s","size":%s}}' $(sha blob) $bs $md $ms > m2
# empty config blob
printf '{}' > e; d=sha256:$(sha e)
c -o /dev/null -w "referrer manifest PUT %{http_code} " -D h2 -X PUT "$@" -H 'Content-Type: application/vnd.oci.image.manifest.v1+json' --data-binary @m2 "$B/v2/smoke/app/manifests/sha256:$(sha m2)"; tr -d '\r' < h2 | grep -i oci-subject || echo "(no OCI-Subject)"
echo "GET manifest:"; c -w " [%{http_code}]\n" "$@" -H 'Accept: application/vnd.oci.image.manifest.v1+json' "$B/v2/smoke/app/manifests/v1" | head -c 200; echo
echo "GET blob:"; c -w " [%{http_code}]\n" -L "$@" "$B/v2/smoke/app/blobs/sha256:$(sha blob)"
echo "tags:"; c "$@" "$B/v2/smoke/app/tags/list"; echo
echo "referrers:"; c -w " [%{http_code}]\n" "$@" "$B/v2/smoke/app/referrers/$md"
echo "referrers filtered:"; c -i "$@" "$B/v2/smoke/app/referrers/$md?artifactType=application/vnd.example.sbom" | tr -d '\r' | grep -i -E '^HTTP|oci-filters|artifactType' | head -c 400; echo
echo "missing manifest:"; c -w " [%{http_code}]\n" "$@" -H 'Accept: application/vnd.oci.image.manifest.v1+json' "$B/v2/smoke/app/manifests/nope"
