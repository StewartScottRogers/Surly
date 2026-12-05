# curlreview/pyftpdlib:1 = pyftpdlib 2.2.0 with a scriptable handler (server.py):
#  - user "acct" gets "332 Need account for login." after PASS and must send ACCT (curl --ftp-account)
#  - user "dos" gets MS-DOS / IIS style LIST lines; user "test" gets the normal UNIX style
FROM python:3.12.16-slim
RUN pip install --no-cache-dir pyftpdlib==2.2.0
WORKDIR /srv
COPY server.py /srv/server.py
COPY data/ /srv/ftp/
EXPOSE 21
ENTRYPOINT ["python", "-u", "/srv/server.py"]
