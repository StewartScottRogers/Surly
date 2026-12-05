#!/bin/sh
# Wrapper for apache/james:memory-3.9.1. The image ships no TLS keystore and dies at start without one, so make a
# throw-away self-signed PKCS12 keystore here (password = the image's published default from imapserver.xml).
set -e
cd /root
if [ ! -f conf/keystore ]; then
  keytool -genkeypair -alias james -keyalg RSA -keysize 2048 -validity 30 -storetype PKCS12 \
    -keystore conf/keystore -storepass james72laBalle -keypass james72laBalle \
    -dname "CN=${JAMES_HOST:-localhost}" -ext "SAN=dns:localhost,ip:127.0.0.1" >/dev/null 2>&1
fi
# POP3 (port 110, no TLS) is disabled in the image; switch it on.
sed -i 's/<pop3server enabled="false">/<pop3server enabled="true">/' conf/pop3server.xml
exec java -Dlogback.configurationFile=/root/conf/logback.xml -Dworking.directory=/root/ \
  -Djdk.tls.ephemeralDHKeySize=2048 -Dextra.props=/root/conf/jvm.properties \
  -cp @/root/jib-classpath-file org.apache.james.MemoryJamesServerMain
