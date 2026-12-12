# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A MASQUE proxy for this recipe, in Python's standard library alone. It takes the
# HTTP/1.1 upgrade of RFC 9298 (CONNECT-UDP) and RFC 9484 (CONNECT-IP) on a TCP port
# and relays the datagrams in the tunnel to the target over real UDP.
#   GET /udp/<host>/<port>/   Upgrade: connect-udp   (the proxy resolves <host>)
#   GET /ip/<address>/17/     Upgrade: connect-ip    (UDP in IPv4 packets only)
# Anything else is answered 404, and a target the proxy will not reach 403.
# --host NAME=ADDRESS gives the proxy a name only it can resolve.
# Usage: python3 masque-proxy.py <tcp port> [--host NAME=ADDRESS]...
import socket
import struct
import sys
import threading

DATAGRAM, ADDRESS_ASSIGN, ADDRESS_REQUEST = 0x00, 0x01, 0x02
ASSIGNED = socket.inet_aton("192.0.2.10")      # the address every CONNECT-IP client is given


def read_varint(stream):
    first = stream.read(1)
    if not first:
        raise EOFError
    length = 1 << (first[0] >> 6)
    value = first[0] & 0x3F
    for byte in stream.read(length - 1):
        value = (value << 8) | byte
    return value


def varint(value):
    if value < 0x40:
        return bytes([value])
    if value < 0x4000:
        return struct.pack("!H", 0x4000 | value)
    return struct.pack("!I", 0x80000000 | value)


def capsule(kind, payload):
    return varint(kind) + varint(len(payload)) + payload


def checksum(header):
    total = sum(struct.unpack(f"!{len(header) // 2}H", header))
    while total >> 16:
        total = (total & 0xFFFF) + (total >> 16)
    return ~total & 0xFFFF


def ipv4_udp(source, destination, source_port, destination_port, payload):
    """One IPv4 packet carrying one UDP datagram; the UDP checksum is 0, meaning none."""
    udp = struct.pack("!HHHH", source_port, destination_port, 8 + len(payload), 0) + payload
    header = struct.pack("!BBHHHBBH4s4s", 0x45, 0, 20 + len(udp), 0, 0x4000, 64, 17, 0, source, destination)
    header = header[:10] + struct.pack("!H", checksum(header)) + header[12:]
    return header + udp


def answer(connection, status, extra=""):
    connection.sendall(f"HTTP/1.1 {status}\r\n{extra}Content-Length: 0\r\n\r\n".encode())


def tunnel(connection, hosts):
    stream = connection.makefile("rb")
    head = []
    while True:
        line = stream.readline().decode("latin-1").rstrip("\r\n")
        if not line:
            break
        head.append(line)
    if not head:
        return
    path = head[0].split(" ")[1]
    if "://" in path:                                   # absolute form: keep only the path
        path = "/" + path.split("://", 1)[1].split("/", 1)[1]
    fields = {k.strip().lower(): v.strip() for k, _, v in (h.partition(":") for h in head[1:])}
    parts = path.strip("/").split("/")
    upgrade = fields.get("upgrade", "").lower()
    if len(parts) != 3 or (parts[0], upgrade) not in (("udp", "connect-udp"), ("ip", "connect-ip")):
        answer(connection, "404 Not Found")
        return
    kind, target, port_or_protocol = parts[0], parts[1].replace("%3A", ":"), parts[2]
    address = hosts.get(target, target)
    try:
        if kind == "udp":
            address = socket.gethostbyname(address)  # CONNECT-UDP: the proxy resolves the name
        else:
            socket.inet_aton(address)                # CONNECT-IP: an IPv4 address only
    except OSError:
        answer(connection, "403 Forbidden")            # a name the proxy cannot resolve or reach
        return
    if kind == "ip" and port_or_protocol != "17":
        answer(connection, "403 Forbidden")
        return
    print(f"{upgrade} {target} {port_or_protocol}", flush=True)
    connection.sendall((f"HTTP/1.1 101 Switching Protocols\r\nConnection: Upgrade\r\n"
                        f"Upgrade: {upgrade}\r\nCapsule-Protocol: ?1\r\n\r\n").encode())

    udp = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    udp.bind(("", 0))                                  # Windows will not receive on an unbound socket
    send_lock = threading.Lock()
    client_port = [0]

    def send(data):
        with send_lock:
            connection.sendall(data)

    def from_target():
        while True:
            try:
                payload, (source, source_port) = udp.recvfrom(65535)
            except OSError:
                return
            if kind == "ip":
                payload = ipv4_udp(socket.inet_aton(source), ASSIGNED, source_port, client_port[0], payload)
            try:
                send(capsule(DATAGRAM, b"\x00" + payload))
            except OSError:
                return

    threading.Thread(target=from_target, daemon=True).start()
    try:
        while True:
            capsule_type = read_varint(stream)
            value = stream.read(read_varint(stream))
            if capsule_type == ADDRESS_REQUEST and kind == "ip":
                id_length = 1 << (value[0] >> 6)
                # Answer the request ID (a variable-length integer) with one IPv4 address, prefix 32.
                send(capsule(ADDRESS_ASSIGN, value[:id_length] + b"\x04" + ASSIGNED + b"\x20"))
            elif capsule_type == DATAGRAM and value[:1] == b"\x00":
                payload = value[1:]
                if kind == "udp":
                    udp.sendto(payload, (address, int(port_or_protocol)))
                elif len(payload) >= 28 and payload[0] >> 4 == 4 and payload[9] == 17:
                    header_length = (payload[0] & 0x0F) * 4
                    destination = socket.inet_ntoa(payload[16:20])
                    source_port, destination_port = struct.unpack("!HH", payload[header_length:header_length + 4])
                    client_port[0] = source_port
                    udp.sendto(payload[header_length + 8:], (destination, destination_port))
    except (EOFError, OSError):
        pass
    finally:
        udp.close()


def main():
    port = int(sys.argv[1])
    hosts = {}
    arguments = sys.argv[2:]
    while arguments:
        if arguments[0] == "--host" and len(arguments) > 1:
            name, _, address = arguments[1].partition("=")
            hosts[name] = address
            arguments = arguments[2:]
        else:
            sys.exit(f"masque-proxy.py: unknown argument {arguments[0]}")
    listener = socket.create_server(("127.0.0.1", port))
    print(f"MASQUE proxy on 127.0.0.1:{port}", flush=True)
    while True:
        connection, _ = listener.accept()
        threading.Thread(target=lambda c=connection: (tunnel(c, hosts), c.close()), daemon=True).start()


main()
