# Third SMTP implementation (OpenSMTPD 7.8.0) with STARTTLS, smtps, AUTH and local maildir delivery.
# The upstream image is a relay only (and has no openssl), so add openssl and our own smtpd.conf.
FROM wodby/opensmtpd:7.8.0-r19
RUN apk add --no-cache openssl \
 && adduser -D -h /home/test -s /sbin/nologin test
COPY smtpd.conf /etc/smtpd/smtpd.conf
COPY start.sh /start.sh
EXPOSE 25 465 587
ENTRYPOINT ["sh", "/start.sh"]
