# gss-ntlmssp is built from source: Debian bookworm/trixie ship 1.2.0, whose NTLM acceptor rejects Windows SSPI
# clients at the MIC check and curl's OEM-only NTLM type-1 message.
FROM debian:bookworm-slim AS ntlmssp
ARG GSSNTLMSSP_VERSION=v1.3.2
RUN apt-get update \
 && apt-get install -y --no-install-recommends ca-certificates git build-essential autoconf automake libtool \
      pkg-config gettext libssl-dev libkrb5-dev libunistring-dev zlib1g-dev xsltproc docbook-xsl docbook-xml libxml2-utils \
 && git clone --depth 1 --branch ${GSSNTLMSSP_VERSION} https://github.com/gssapi/gss-ntlmssp /src \
 && cd /src \
 # Patch: ntlm_decode_msg_type() demands a 40-byte NEGOTIATE message, but MS-NLMP makes the 8-byte version field
 # optional and ntlm_decode_neg_msg() already handles its absence. curl's own NTLM sends 32 bytes (no version),
 # which IIS accepts; without this patch every curl --ntlm (except Windows SSPI builds) fails with ERR_DECODE.
 && sed -i 's/if (buffer->length < sizeof(struct wire_neg_msg)) {/if (buffer->length < sizeof(struct wire_neg_msg) - sizeof(struct wire_version)) {/' src/ntlm.c \
 && grep -q 'sizeof(struct wire_neg_msg) - sizeof(struct wire_version)' src/ntlm.c \
 && autoreconf -fi \
 && ./configure --prefix=/usr --sysconfdir=/etc --without-wbclient --disable-nls \
 && make -j"$(nproc)" && make install DESTDIR=/out

FROM debian:bookworm-slim
RUN apt-get update \
 && apt-get install -y --no-install-recommends apache2 libapache2-mod-auth-gssapi krb5-user libunistring2 \
 && rm -rf /var/lib/apt/lists/* \
 && a2enmod auth_gssapi \
 && echo 'ServerName web.test.local' > /etc/apache2/conf-enabled/servername.conf
COPY --from=ntlmssp /out/usr/lib/ /usr/lib/
RUN mkdir -p /etc/gss/mech.d \
 && so=$(find /usr/lib -name gssntlmssp.so | head -1) \
 && printf 'gssntlmssp_v1\t1.3.6.1.4.1.311.2.2.10\t%s\n' "$so" > /etc/gss/mech.d/ntlmssp.conf
COPY krb5.conf /etc/krb5.conf
COPY gssapi.conf /etc/apache2/conf-enabled/gssapi.conf
COPY ntlm_users /etc/apache2/ntlm_users
# Both GSSAPI mechanisms read their credentials from the process environment:
# gss-ntlmssp (NTLM) from NTLM_USER_FILE, MIT Kerberos from KRB5_KTNAME (the KDC's shared keytab volume).
RUN echo 'export NTLM_USER_FILE=/etc/apache2/ntlm_users' >> /etc/apache2/envvars \
 && echo 'export KRB5_KTNAME=/keytabs/service.keytab' >> /etc/apache2/envvars \
 && chown root:www-data /etc/apache2/ntlm_users && chmod 640 /etc/apache2/ntlm_users \
 && mkdir -p /var/www/html/negotiate /var/www/html/ntlm /var/www/html/both \
 && for d in negotiate ntlm both; do echo "hello from apache-gssapi /$d" > /var/www/html/$d/hello.txt; done \
 && echo 'hello from apache-gssapi (anonymous)' > /var/www/html/hello.txt
EXPOSE 80
CMD ["apache2ctl", "-D", "FOREGROUND"]
