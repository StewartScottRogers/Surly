# apache/activemq-classic:6.2.0 (Part B `stomp`, `amqp1`)

Pulled image. STOMP 1.0-1.2 on 61613, AMQP **1.0 only** on 5672 (an AMQP 0-9-1 header gets the 1.0 SASL header
back), MQTT 1883, WS 61614, console 8161.

Run (the user and password are test values; without them the broker **accepts any password**):

    docker run -d --name <id>-amq -e ACTIVEMQ_CONNECTION_USER=smoke -e ACTIVEMQ_CONNECTION_PASSWORD=smokepw \
      -p 127.0.0.1:<P1>:61613 -p 127.0.0.1:<P2>:5672 apache/activemq-classic:6.2.0

Smoke 2026-12-02 (`docker/mq-clients/mq.py`, python 3.12 + python-qpid-proton 0.40.0):

    mq.py stomp  <host> 61613 smoke smokepw   -> CONNECTED server:ActiveMQ/6.2.0 version:1.2; RECEIPT r1; MESSAGE "hello stomp"
                                                 wrong password -> ERROR "User name [smoke] or password is invalid."
    mq.py amqp10 <host> 5672 smoke smokepw smoke10 -> product ActiveMQ 6.2.0; send + receive "hello amqp1.0"
                                                 wrong password -> amqp:unauthorized-access
    Git for Windows curl telnet://127.0.0.1:<P1> -T stomp-connect-frame -> CONNECTED

Gotchas:
- `ACTIVEMQ_CONNECTION_USER` adds `simpleAuthenticationPlugin` on first start only (marker file in the container).
- Queues auto-create. Address prefixes `queue://` / `topic://` are advertised in the AMQP open properties.
- No STOMP over TLS configured.

Re-checked 2026-12-04: `mq.py stomp` and `mq.py amqp10`: same results, wrong password refused on both.
