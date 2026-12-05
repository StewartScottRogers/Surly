FROM python:3.12.16-slim
RUN pip install --no-cache-dir --root-user-action=ignore aioquic==1.9.2
COPY server.py /app/server.py
ENV PORT=4433 PYTHONUNBUFFERED=1
EXPOSE 4433/udp
USER nobody
CMD ["python", "-I", "/app/server.py"]
