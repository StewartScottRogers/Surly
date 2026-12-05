FROM node:22.23.5-alpine
WORKDIR /app
RUN npm init -y >/dev/null && npm install --omit=dev socket.io@4.8.4 && npm cache clean --force
COPY server.js /app/server.js
ENV PORT=3000
EXPOSE 3000
USER node
CMD ["node", "/app/server.js"]
