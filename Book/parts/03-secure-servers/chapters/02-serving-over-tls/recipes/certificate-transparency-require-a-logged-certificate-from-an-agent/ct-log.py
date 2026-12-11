# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Plays a Certificate Transparency log of your own (RFC 6962), with openssl doing the signing.
#   python3 ct-log.py list LOG.key OUT.json
#       writes a log list, in the version 3 JSON format, naming the log whose key is LOG.key
#   python3 ct-log.py embed LEAF.pem ISSUER.pem ISSUER.key LOG.key OUT.pem
#       has the log sign LEAF.pem, then writes it again, signed by ISSUER.key, with the SCT inside
import base64, hashlib, json, subprocess, sys, time

SCT_LIST_OID = bytes.fromhex("060a2b06010401d679020402")  # 1.3.6.1.4.1.11129.2.4.2


def openssl(*arguments, data=None):
    return subprocess.run(["openssl", *arguments], input=data, capture_output=True, check=True).stdout


def certificate_der(path):
    body = open(path).read().split("-----")[2]
    return base64.b64decode("".join(body.split()))


def log_public_key(log_key):
    return openssl("pkey", "-in", log_key, "-pubout", "-outform", "DER")


def issuer_public_key(issuer):
    public_key_pem = openssl("x509", "-in", issuer, "-noout", "-pubkey")
    return openssl("pkey", "-pubin", "-outform", "DER", data=public_key_pem)


def der(tag, content):
    size = len(content)
    if size < 0x80:
        return bytes([tag, size]) + content
    octets = size.to_bytes((size.bit_length() + 7) // 8, "big")
    return bytes([tag, 0x80 | len(octets)]) + octets + content


def elements(content):
    """Splits DER content into its elements, each as (tag, whole element, its content)."""
    at, found = 0, []
    while at < len(content):
        tag, size, header = content[at], content[at + 1], 2
        if size & 0x80:
            count = size & 0x7F
            size = int.from_bytes(content[at + 2:at + 2 + count], "big")
            header += count
        found.append((tag, content[at:at + header + size], content[at + header:at + header + size]))
        at += header + size
    return found


def write_list(log_key, out):
    key = log_public_key(log_key)
    log = {
        "description": "A log of your own",
        "log_id": base64.b64encode(hashlib.sha256(key).digest()).decode(),
        "key": base64.b64encode(key).decode(),
        "url": "https://log.example.test/",
        "mmd": 86400,
    }
    listing = {"version": "1.0", "operators": [{"name": "You", "email": [], "logs": [log]}]}
    open(out, "w").write(json.dumps(listing, indent=2) + "\n")


def embed(leaf, issuer, issuer_key, log_key, out):
    to_be_signed, signature_algorithm, _ = elements(elements(certificate_der(leaf))[0][2])
    issuer_key_hash = hashlib.sha256(issuer_public_key(issuer)).digest()
    timestamp = (int(time.time()) - 60) * 1000  # a minute ago, in milliseconds

    # What the log signs (RFC 6962, section 3.2): version 1, certificate_timestamp, the time,
    # precert_entry, the issuer's key hash, the TBSCertificate, and no extensions.
    tbs_certificate = to_be_signed[1]
    signed = (b"\x00\x00" + timestamp.to_bytes(8, "big") + b"\x00\x01" + issuer_key_hash
              + len(tbs_certificate).to_bytes(3, "big") + tbs_certificate + b"\x00\x00")
    log_signature = openssl("dgst", "-sha256", "-sign", log_key, data=signed)

    # The SCT: version 1, the log's ID, the time, no extensions, SHA-256 with ECDSA, the signature.
    log_id = hashlib.sha256(log_public_key(log_key)).digest()
    sct = (b"\x00" + log_id + timestamp.to_bytes(8, "big") + b"\x00\x00"
           + b"\x04\x03" + len(log_signature).to_bytes(2, "big") + log_signature)
    sct_list = (len(sct) + 2).to_bytes(2, "big") + len(sct).to_bytes(2, "big") + sct
    extension = der(0x30, SCT_LIST_OID + der(0x04, der(0x04, sct_list)))

    # The same TBSCertificate with the SCT list added after its other extensions, signed again.
    fields = []
    for tag, whole, content in elements(to_be_signed[2]):
        if tag == 0xA3:
            whole = der(0xA3, der(0x30, elements(content)[0][2] + extension))
        fields.append(whole)
    new_tbs_certificate = der(0x30, b"".join(fields))
    issuer_signature = openssl("dgst", "-sha256", "-sign", issuer_key, data=new_tbs_certificate)
    certificate = der(0x30, new_tbs_certificate + signature_algorithm[1] + der(0x03, b"\x00" + issuer_signature))
    openssl("x509", "-inform", "DER", "-out", out, data=certificate)


if __name__ == "__main__":
    command, *arguments = sys.argv[1:]
    {"list": write_list, "embed": embed}[command](*arguments)
