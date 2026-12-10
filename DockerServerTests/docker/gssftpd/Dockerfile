# MIT krb5-appl 1.0.3 gssftpd (RFC 2228 AUTH GSSAPI / ADAT / PBSZ / PROT) with OpenMandriva's patches
# (github.com/OpenMandrivaAssociation/krb5-appl @ 6cea45a49a35f43f4b0fec4292880531bbf64d93).
FROM debian:trixie-slim@sha256:8aa5a7bf5a1955bddbe7d74fcdd0b91ab30e74362a8b73af672b0481b35b44a0 AS build
ARG OMV=6cea45a49a35f43f4b0fec4292880531bbf64d93
RUN apt-get update && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends \
      build-essential patch curl ca-certificates byacc \
      libkrb5-dev=1.21.3-5+deb13u2 comerr-dev libncurses-dev \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /src
RUN curl -fsSL -o krb5-appl-1.0.3.tar.gz https://file-store.openmandriva.org/api/v1/file_stores/15c518bf9c4595a5a0c2feaf524fc8172c6bfad1 \
 && echo 'e3cf2bb02008d731e748251e4db2c89b557a042b84181ec88e415701130b9bd4  krb5-appl-1.0.3.tar.gz' | sha256sum -c - \
 && tar xzf krb5-appl-1.0.3.tar.gz
WORKDIR /src/krb5-appl-1.0.3
# "name:plevel" in the spec's order. Skipped: 161 (man-page renames) and 160 (PAM: it needs configure regenerated,
# which autoconf 2.72 cannot do for this 2011 tree), so the build uses the shipped configure, without PAM.
RUN set -e; base=https://raw.githubusercontent.com/OpenMandrivaAssociation/krb5-appl/$OMV; \
    for p in krb5-appl-1.0-fix-format-errors.patch:1 krb5-appl-1.0.3-fix-typedef.patch:1 \
             krb5-1.3-netkit-rsh.patch:3 krb5-appl-1.0-rlogind-environ.patch:1 krb5-1.2.1-passive.patch:3 \
             krb5-1.3-ftp-glob.patch:3 krb5-appl-1.0-io.patch:1 krb5-1.7-rcp-markus.patch:3 \
             krb5-1.4.1-telnet-environ.patch:3 krb5-appl-1.0-login_chdir.patch:1 krb5-1.6.3-ftp_fdleak.patch:3 \
             krb5-1.6.3-ftp_glob_runique.patch:3 krb5-trunk-ftp_mget_case.patch:2 krb5-1.7-sizeof.patch:3 \
             krb5-appl-1.0.2-largefile.patch:1; do \
      f=${p%%:*}; l=${p##*:}; curl -fsSL -o /tmp/$f $base/$f; echo "== $f"; patch -p$l < /tmp/$f; \
    done
RUN ./configure --prefix=/usr/local \
      CFLAGS="-O2 -g -std=gnu89 -fno-strict-aliasing -I/usr/include/et -Wno-implicit-function-declaration -Wno-implicit-int -Wno-int-conversion -Wno-incompatible-pointer-types -Wno-return-mismatch" \
 && make -C libmissing && make -C libpty && make -C gssftp \
 && ls -l gssftp/ftpd/ftpd gssftp/ftp/ftp

FROM debian:trixie-slim@sha256:8aa5a7bf5a1955bddbe7d74fcdd0b91ab30e74362a8b73af672b0481b35b44a0
RUN apt-get update && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends \
      libkrb5-3=1.21.3-5+deb13u2 libgssapi-krb5-2=1.21.3-5+deb13u2 libcom-err2 libncurses6 \
      inetutils-inetd=2:2.6-3+deb13u3 \
 && rm -rf /var/lib/apt/lists/* \
 && useradd -m -s /bin/sh test && echo 'test:test' | chpasswd \
 && echo 'hello from gssftpd' > /home/test/hello.txt && mkdir /home/test/upload && chown -R test /home/test \
 && touch /etc/ftpusers
COPY --from=build /src/krb5-appl-1.0.3/gssftp/ftpd/ftpd /usr/local/sbin/gssftpd
COPY --from=build /src/krb5-appl-1.0.3/gssftp/ftp/ftp /usr/local/bin/gssftp
COPY krb5.conf /etc/krb5.conf
COPY entrypoint.sh /entrypoint.sh
RUN chmod +x /entrypoint.sh
EXPOSE 21
# The keytab (/etc/krb5.keytab, ftp/<name> keys) is mounted or copied in at run time; never baked in.
ENTRYPOINT ["/entrypoint.sh"]
