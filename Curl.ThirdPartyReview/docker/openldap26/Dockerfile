# OpenLDAP 2.6 (Alpine package) replacing osixia/openldap:1.5.0 (OpenLDAP 2.4).
FROM alpine:3.24.4
RUN apk add --no-cache openldap=2.6.15-r0 openldap-back-mdb=2.6.15-r0 openldap-clients=2.6.15-r0 \
        openldap-passwd-pbkdf2=2.6.15-r0 openssl
COPY slapd.conf seed.ldif entrypoint.sh /etc/openldap/review/
RUN chmod 755 /etc/openldap/review/entrypoint.sh
EXPOSE 389 636
ENTRYPOINT ["/etc/openldap/review/entrypoint.sh"]
