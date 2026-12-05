FROM node:22.23.5-alpine
WORKDIR /app
RUN npm init -y >/dev/null && npm install --omit=dev @modelcontextprotocol/server-everything@2.3.1 && npm cache clean --force
ENV PORT=3001 HOST=0.0.0.0
EXPOSE 3001
USER node
ENTRYPOINT ["node", "/app/node_modules/@modelcontextprotocol/server-everything/dist/index.js"]
CMD ["streamableHttp"]
