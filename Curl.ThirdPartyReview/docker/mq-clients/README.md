# Reference clients for AMQP / STOMP brokers (Part B `amqp`, `amqp1`, `stomp`)

Scripts, no image. Run in `python:3.12.16-slim` on the broker's network:

    docker run -d --name <id>-pycli --network <net> python:3.12.16-slim sleep 1800
    docker cp mq.py <id>-pycli:/mq.py
    docker exec <id>-pycli sh -c 'apt-get update -qq && apt-get install -y -qq gcc libc6-dev libssl-dev pkg-config &&
      pip install -q pika==1.3.2 python-qpid-proton==0.40.0 websocket-client==1.8.0'
    docker exec <id>-pycli python -I /mq.py stomp|amqp091|amqp10 <host> <port> <user> <pass> [amqp1.0 address]

(python-qpid-proton has no wheels on PyPI: it compiles, hence gcc.) Each mode sends and receives one message, then
retries with a wrong password. `wsstomp.py ws://<host>:15674/ws` does STOMP 1.2 over WebSocket (`v12.stomp`).

Smoke 2026-12-02:

| Broker | Run | Proven |
|---|---|---|
| `apache/qpid-broker-j:10.1.1-alpine` (admin/admin = image defaults) | `docker run -d --name <id>-qpid -p 127.0.0.1:<P>:5672 apache/qpid-broker-j:10.1.1-alpine` | 0-9-1: product "Apache Qpid Broker-J Core" 10.1.1, publish/get, wrong pw -> 530; 1.0: send/receive, wrong pw -> `amqp:unauthorized-access` |
| `cloudamqp/lavinmq:2.11.2` (guest/guest, remote allowed by the image) | `docker run -d --name <id>-lavin -p 127.0.0.1:<P>:5672 cloudamqp/lavinmq:2.11.2` | 0-9-1: product LavinMQ 2.11.2, publish/get, wrong pw -> 403 `ACCESS_REFUSED`. **No AMQP 1.0** (answers the 1.0 header with `AMQP 0 0 9 1`) and no STOMP |
| `rabbitmq:4.4.0-alpine` + `rabbitmq_web_stomp` | `docker run -d --name <id>-rmqws -p 127.0.0.1:<P>:15674 rabbitmq:4.4.0-alpine sh -c "rabbitmq-plugins enable --offline rabbitmq_web_stomp && exec docker-entrypoint.sh rabbitmq-server"` | `GET /ws` upgrade -> 101 `sec-websocket-protocol: v12.stomp` (Git curl); `wsstomp.py`: CONNECTED RabbitMQ/4.4.0, SEND -> MESSAGE, wrong pw -> ERROR "Access refused" |

Gotchas:
- Qpid Broker-J does **not** auto-create AMQP 1.0 targets (`amqp:not-found`): declare the queue first (0-9-1
  `queue_declare` or the REST API on 8080). Re-checked 2026-12-04: run `mq.py amqp091` first, then
  `mq.py amqp10 <host> 5672 admin admin smoke091` (the queue that step declares) -> send/receive ok. Qpid has no STOMP.
- RabbitMQ `guest` works only from loopback: run the web-stomp client with `--network container:<id>-rmqws`, or add
  a user.
- ActiveMQ Classic: see `docker/activemq-classic/`.

Re-checked 2026-12-04: qpid 0-9-1 + 1.0, LavinMQ 0-9-1 (1.0 header answered with `AMQP 0 0 9 1`), RabbitMQ web-stomp via `wsstomp.py`: same results, wrong passwords refused.
