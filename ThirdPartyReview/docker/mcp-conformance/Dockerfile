# Official MCP conformance harness (@modelcontextprotocol/conformance) on Node 22.
FROM node:22.23.5-alpine
WORKDIR /app
RUN npm init -y >/dev/null && npm install --omit=dev @modelcontextprotocol/conformance@0.1.16 && npm cache clean --force
ENV PATH=/app/node_modules/.bin:$PATH
WORKDIR /work
ENTRYPOINT ["conformance"]
CMD ["--help"]
