FROM python:3.12.16-slim
WORKDIR /app
COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt
# Throwaway self-signed certificate made at build time (never committed). Copy it out with
# docker cp <container>:/certs/server.crt . to use as a CA file.
RUN mkdir /certs && openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -days 3650 \
      -keyout /certs/server.key -out /certs/server.crt -subj "/CN=localhost" \
      -addext "subjectAltName=DNS:localhost,IP:127.0.0.1" 2>/dev/null \
 && chmod 644 /certs/server.key
COPY server.py .
ENV PORT=5000 TLS_PORT=5443 PYTHONUNBUFFERED=1
EXPOSE 5000 5443
USER nobody
CMD ["python", "-I", "/app/server.py"]
