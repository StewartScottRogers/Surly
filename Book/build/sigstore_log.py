#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""Sign the test bundles of the Sigstore recipes again, with a new test transparency log.

The recipes' certificate, signatures and certificate authority stay as they are; only the log that stands in
for Rekor is made anew: its key in trusted-root.json and, for every entry in a bundle, its signed entry
timestamp, inclusion proof and checkpoint. The log's private key is not kept, so run this again whenever an
entry has to change.

Usage:  python3 build/sigstore_log.py        rewrites the recipe.yml of each sigstore-* recipe
Then:   python3 build/build.py --only <key> for each, and python3 build/verify.py --no-write <key>
Needs the cryptography package.
"""
import base64, hashlib, json, re
from pathlib import Path

from cryptography.hazmat.primitives import hashes, serialization
from cryptography.hazmat.primitives.asymmetric import ec

BOOK = Path(__file__).resolve().parent.parent
LOG_NAME = "log.example.org"     # the host of the log's baseUrl in trusted-root.json
ENTRY = re.compile(
    r'"logIndex": "(?P<index>\d+)",(?P<a>\s*"logId": \{\s*"keyId": )"[^"]+"(?P<b>.*?"integratedTime": )"(?P<time>\d+)"'
    r'(?P<c>.*?"signedEntryTimestamp": )"[^"]+"(?P<d>\s*\},)(?P<proof>\s*"inclusionProof": \{.*?\n(?P<pad> *)\},)?'
    r'(?P<e>\s*)"canonicalizedBody": "(?P<body>[^"]+)"', re.S)
LOG_KEY = re.compile(r'(?P<a>"tlogs": \[.*?"rawBytes": )"[^"]+"(?P<b>.*?"keyId": )"[^"]+"', re.S)


def b64(data):
    return base64.b64encode(data).decode("ascii")


def leaf(body):
    return hashlib.sha256(b"\0" + body).digest()


def root_and_path(leaves, index):
    """The Merkle tree hash of the leaves, and the audit path of one of them (RFC 6962, section 2.1)."""
    if len(leaves) == 1:
        return leaves[0], []
    split = 1
    while split * 2 < len(leaves):
        split *= 2
    left, right = leaves[:split], leaves[split:]
    if index < split:
        left_root, path = root_and_path(left, index)
        right_root, _ = root_and_path(right, 0)
        path = path + [right_root]
    else:
        left_root, _ = root_and_path(left, 0)
        right_root, path = root_and_path(right, index - split)
        path = path + [left_root]
    return hashlib.sha256(b"\1" + left_root + right_root).digest(), path


def main():
    key = ec.generate_private_key(ec.SECP256R1())
    public = key.public_key().public_bytes(serialization.Encoding.DER, serialization.PublicFormat.SubjectPublicKeyInfo)
    log_id = hashlib.sha256(public).digest()

    def sign(data):
        return key.sign(data, ec.ECDSA(hashes.SHA256()))

    files = [p for p in sorted((BOOK / "parts").rglob("recipe.yml")) if p.parent.name.startswith("sigstore-")]
    texts = {p: p.read_text(encoding="utf-8") for p in files}
    bodies = {int(m["index"]): base64.b64decode(m["body"]) for text in texts.values() for m in ENTRY.finditer(text)}
    size = max(bodies) + 1
    leaves = [leaf(bodies.get(i, b"another entry")) for i in range(size)]
    root, _ = root_and_path(leaves, 0)
    note = f"{LOG_NAME}\n{size}\n{b64(root)}\n"
    checkpoint = f"{note}\n\N{EM DASH} {LOG_NAME} {b64(log_id[:4] + sign(note.encode('utf-8')))}\n"
    signed_timestamps = {}

    def signed_again(m):
        index, time = int(m["index"]), int(m["time"])
        if (index, time) not in signed_timestamps:
            signed_timestamps[index, time] = b64(sign(
                f'{{"body":"{m["body"]}","integratedTime":{time},"logID":"{log_id.hex()}","logIndex":{index}}}'.encode("ascii")))
        _, path = root_and_path(leaves, index)
        proof = {"inclusionProof": {"logIndex": str(index), "rootHash": b64(root), "treeSize": str(size),
                                    "hashes": [b64(h) for h in path], "checkpoint": {"envelope": checkpoint}}}
        pad = m["e"].rsplit("\n", 1)[1]
        lines = json.dumps(proof, indent=2).splitlines()[1:-1]
        block = "".join("\n" + pad + line[2:] for line in lines) + ","
        return (f'"logIndex": "{index}",{m["a"]}"{b64(log_id)}"{m["b"]}"{time}"{m["c"]}'
                f'"{signed_timestamps[index, time]}"{m["d"]}{block}{m["e"]}"canonicalizedBody": "{m["body"]}"')

    for path, text in texts.items():
        text, entries = ENTRY.subn(signed_again, text)
        text, roots = LOG_KEY.subn(lambda m: f'{m["a"]}"{b64(public)}"{m["b"]}"{b64(log_id)}"', text)
        path.write_text(text, encoding="utf-8", newline="\n")
        print(f"{path.parent.name}: {entries} log entries and {roots} trusted root signed again")


if __name__ == "__main__":
    main()
