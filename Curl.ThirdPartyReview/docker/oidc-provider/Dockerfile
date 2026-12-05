FROM node:22.23.5-alpine
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci --omit=dev --no-audit --no-fund && npm cache clean --force
COPY server.js dpop-proof.mjs ./
ENV PORT=3000 ISSUER=http://127.0.0.1:3000 SHORT_TTL=15 NODE_ENV=production
EXPOSE 3000
USER node
CMD ["node", "/app/server.js"]
