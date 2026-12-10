FROM node:22.23.5-alpine
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci --omit=dev --no-audit --no-fund && npm cache clean --force
COPY server.js ./
ENV LIMIT=3 WINDOW_MS=30000
EXPOSE 8080
USER node
CMD ["node", "/app/server.js"]
