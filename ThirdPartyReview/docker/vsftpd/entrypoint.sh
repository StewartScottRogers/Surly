#!/bin/sh
# Env: PASV_ADDRESS (default 127.0.0.1), PASV_MIN/PASV_MAX (must equal the host-published range),
#      FTPS = off | optional | required  (explicit AUTH TLS on port 21; required => force TLS for login+data)
: "${PASV_ADDRESS:=127.0.0.1}" "${PASV_MIN:=21100}" "${PASV_MAX:=21110}" "${FTPS:=off}"
C=/etc/vsftpd/vsftpd.conf
cat > $C <<CONF
listen=YES
listen_ipv6=NO
background=NO
anonymous_enable=NO
local_enable=YES
write_enable=YES
local_umask=022
chroot_local_user=YES
allow_writeable_chroot=YES
secure_chroot_dir=/var/run/vsftpd/empty
seccomp_sandbox=NO
pam_service_name=vsftpd
pasv_enable=YES
pasv_address=$PASV_ADDRESS
pasv_min_port=$PASV_MIN
pasv_max_port=$PASV_MAX
port_enable=YES
connect_from_port_20=NO
xferlog_enable=YES
vsftpd_log_file=/var/log/vsftpd.log
log_ftp_protocol=YES
CONF
if [ "$FTPS" != off ]; then
  F=NO; [ "$FTPS" = required ] && F=YES
  cat >> $C <<CONF
ssl_enable=YES
rsa_cert_file=/etc/vsftpd/ssl/cert.pem
rsa_private_key_file=/etc/vsftpd/ssl/key.pem
ssl_tlsv1=YES
ssl_sslv2=NO
ssl_sslv3=NO
require_ssl_reuse=YES
ssl_ciphers=HIGH
force_local_logins_ssl=$F
force_local_data_ssl=$F
CONF
fi
exec /usr/sbin/vsftpd $C
