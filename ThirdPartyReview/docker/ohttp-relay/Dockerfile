# curlreview/ohttp-relay:1 - thibmeu/ohttp-relay (TypeScript, Node.js self-hosted entry point) at commit ccefb8f:
# a real RFC 9458 OHTTP relay (forwards message/ohttp-req to one fixed gateway, strips client-identifying headers).
# Upstream has no tags; the commit is pinned. Needs Node >= 24.2 (type stripping).
FROM node:24.23.0-alpine3.24
RUN apk add --no-cache git
RUN git clone https://github.com/thibmeu/ohttp-relay /app && cd /app \
 && git checkout ccefb8f65b43ec77bf27d245fb81d339dd651637 && npm ci --omit=dev && rm -rf .git
WORKDIR /app
# GATEWAY_URL is required (full gateway resource URL, http or https), e.g. http://gateway:8080/gateway
ENV PORT=3000 MAX_REQUEST_SIZE=1048576 CORS_ORIGIN=*
USER node
EXPOSE 3000
CMD ["node", "src/server.ts"]
