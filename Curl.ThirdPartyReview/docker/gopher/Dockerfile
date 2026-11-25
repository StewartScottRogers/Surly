FROM debian:bookworm-slim
RUN apt-get update && apt-get install -y --no-install-recommends gophernicus socat \
 && rm -rf /var/lib/apt/lists/* \
 && mkdir -p /srv/gopher/docs \
 && printf 'hello from gophernicus\n' > /srv/gopher/hello.txt \
 && printf 'nested document\n' > /srv/gopher/docs/readme.txt \
 && printf 'iWelcome to the curl review gopher server\t\terror.host\t1\n0Hello text\t/hello.txt\t__HOST__\t__PORT__\n1Docs\t/docs\t__HOST__\t__PORT__\n' > /srv/gopher/gophermap.tmpl
# GOPHER_HOST/GOPHER_PORT are what menus advertise (set them to the host-published address).
ENV GOPHER_HOST=localhost GOPHER_PORT=70
EXPOSE 70
CMD ["sh", "-c", "sed -e \"s/__HOST__/$GOPHER_HOST/g\" -e \"s/__PORT__/$GOPHER_PORT/g\" /srv/gopher/gophermap.tmpl > /srv/gopher/gophermap && exec socat TCP-LISTEN:70,fork,reuseaddr EXEC:\"/usr/sbin/gophernicus -h $GOPHER_HOST -p $GOPHER_PORT -r /srv/gopher -nf\",su=nobody"]
