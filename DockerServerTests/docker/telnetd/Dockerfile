FROM alpine:3.20
# BusyBox in alpine:3.20 is built without telnetd; busybox-extras provides it.
RUN apk add --no-cache busybox-extras \
 && adduser -D -s /bin/sh test && echo 'test:test' | chpasswd \
 && echo 'hello from telnetd' > /home/test/hello.txt
EXPOSE 23
CMD ["telnetd", "-F", "-p", "23", "-l", "/bin/login"]
