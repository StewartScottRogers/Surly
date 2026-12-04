#!/bin/sh -e
# Generates the TLS pair, the SSH host keys and the ftpuser account (password from FTPUSER_PASS) at every start
# (nothing secret is stored in the image), writes the passive settings into vhosts.conf, then runs the upstream
# entrypoint.
: "${FTPUSER_PASS:=secret}"
: "${PASV_ADDRESS:=127.0.0.1}"
export PASV_ADDRESS
openssl req -x509 -newkey rsa:2048 -nodes -days 30 -subj "/CN=${TLS_CN:-localhost}" \
  -addext "subjectAltName=DNS:${TLS_CN:-localhost},IP:127.0.0.1" \
  -keyout /etc/proftpd/tls/key.pem -out /etc/proftpd/tls/cert.pem 2>/dev/null
chmod 600 /etc/proftpd/tls/key.pem
mkdir -p /etc/ssh
test -f /etc/ssh/ssh_host_rsa_key   || ssh-keygen -q -m PEM -f /etc/ssh/ssh_host_rsa_key -N '' -t rsa -b 2048
test -f /etc/ssh/ssh_host_ecdsa_key || ssh-keygen -q -m PEM -f /etc/ssh/ssh_host_ecdsa_key -N '' -t ecdsa -b 256
if ! id -u "$FTPUSER_NAME" >/dev/null 2>&1; then
  # The upstream entrypoint would create the home as a literal "~ftpuser" folder; create the user here instead.
  adduser -u "$FTPUSER_UID" -s /bin/sh -g "ftp user" -D "$FTPUSER_NAME"
  echo "$FTPUSER_NAME:$(openssl passwd -6 "$FTPUSER_PASS")" | chpasswd -e
  echo "hello from proftpd" > "/home/$FTPUSER_NAME/hello.txt"
  mkdir -p "/home/$FTPUSER_NAME/sub"
  chown -R "$FTPUSER_NAME" "/home/$FTPUSER_NAME"
fi
sed -i -e "s:{{ PASV_ADDRESS }}:$PASV_ADDRESS:g" \
       -e "s:{{ PASV_MIN_PORT }}:$PASV_MIN_PORT:g" \
       -e "s:{{ PASV_MAX_PORT }}:$PASV_MAX_PORT:g" /etc/proftpd/conf.d/vhosts.conf
exec /usr/local/bin/entrypoint.sh
