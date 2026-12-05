#!/bin/sh -e
# Creates the login user (SSH_USER / SSH_PASS, test values) and an ECDSA P-256 host key at every start.
: "${SSH_USER:=test}"; : "${SSH_PASS:=secret}"
id -u "$SSH_USER" >/dev/null 2>&1 || useradd -m -s /bin/sh "$SSH_USER"
echo "$SSH_USER:$SSH_PASS" | chpasswd
[ -f "/home/$SSH_USER/hello.txt" ] || { echo "hello from wolfsshd" > "/home/$SSH_USER/hello.txt"; chown "$SSH_USER" "/home/$SSH_USER/hello.txt"; }
openssl ecparam -genkey -name prime256v1 -noout -out /etc/wolfsshd/ssh_host_ecdsa_key 2>/dev/null
chmod 600 /etc/wolfsshd/ssh_host_ecdsa_key
exec /usr/local/sbin/wolfsshd -D -f /etc/wolfsshd/sshd_config "$@"
