FROM alpine:3.24.4
RUN apk add --no-cache nginx=1.30.8-r1 nginx-mod-http-nchan=1.30.8-r1
COPY nginx.conf /etc/nginx/nginx.conf
EXPOSE 8080
CMD ["nginx", "-g", "daemon off;"]
