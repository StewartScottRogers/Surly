FROM python:3.12.16-slim@sha256:191083cdf6c7bda8c76158983163ead5d5cf7b77cf3033e805bb0f5296f51b4b
COPY patch_basic_auth.py /tmp/patch_basic_auth.py
RUN pip install --no-cache-dir impacket==0.13.1 \
 && python /tmp/patch_basic_auth.py /usr/local/lib/python3.12/site-packages/impacket/smbserver.py \
 && rm /tmp/patch_basic_auth.py \
 && mkdir -p /srv/share/upload && echo 'hello from impacket' > /srv/share/hello.txt && chmod -R 777 /srv/share
ENV PYTHONWARNINGS=ignore PYTHONUNBUFFERED=1
EXPOSE 445
# SMB1 (NT LM 0.12) only; add -smb2support to get a server that prefers SMB2 (negative case for curl).
ENTRYPOINT ["smbserver.py", "-port", "445"]
CMD ["SHARE", "/srv/share", "-username", "test", "-password", "test"]
