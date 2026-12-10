FROM python:3.12.16-slim@sha256:191083cdf6c7bda8c76158983163ead5d5cf7b77cf3033e805bb0f5296f51b4b
RUN pip install --no-cache-dir asyncssh==2.24.2 \
 && mkdir -p /srv/sftp/upload && echo 'hello from asyncssh' > /srv/sftp/hello.txt
COPY server.py /server.py
# SIGALGS: the server-sig-algs list. asyncssh's full default list makes libssh2 1.11.1 (WSL curl, OpenSSL backend)
# abort with heap corruption; run with -e SIGALGS= to get asyncssh's full default list back.
ENV PYTHONWARNINGS=ignore \
    SIGALGS=rsa-sha2-256,rsa-sha2-512,ssh-rsa,ssh-ed25519,ecdsa-sha2-nistp256
EXPOSE 22
# Host keys are generated at start (never baked in). HOSTKEY=ed25519|ecdsa|rsa (default ed25519).
CMD ["python", "-u", "/server.py"]
