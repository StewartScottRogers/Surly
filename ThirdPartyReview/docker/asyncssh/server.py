"""asyncssh SFTP + SCP test server for curl reviews (curlreview/asyncssh:1).

Users (all share the root /srv/sftp; paths are relative to it, like a chroot):
  test   / test        password (also accepts public keys listed in /keys/authorized_keys)
  kbd1   / test        keyboard-interactive, one round with ONE prompt ("Password: ")
  kbd2   / test, 1234  keyboard-interactive, one round with TWO prompts ("Password: ", "PIN: ")
  key                  public key only (/keys/authorized_keys)
Env: HOSTKEY=ed25519|ecdsa|rsa (default ed25519), SIGALGS and KEXALGS (comma lists), PORT (default 22),
     BANNER (optional auth banner).
The host key is generated at start; its SHA256 fingerprint and base64 SHA256 are printed to the log.
"""
import asyncio, base64, hashlib, os, sys
import asyncssh

ROOT = '/srv/sftp'
ALGS = {'ed25519': 'ssh-ed25519', 'ecdsa': 'ecdsa-sha2-nistp256', 'rsa': 'ssh-rsa'}
AUTH_KEYS = '/keys/authorized_keys'


class Server(asyncssh.SSHServer):
    def connection_made(self, conn):
        self._conn = conn
        banner = os.environ.get('BANNER')
        if banner:
            conn.send_auth_banner(banner + '\r\n')

    def begin_auth(self, username):
        if username in ('key', 'test') and os.path.exists(AUTH_KEYS):
            self._conn.set_authorized_keys(AUTH_KEYS)
        return True

    def password_auth_supported(self):
        return True

    def validate_password(self, username, password):
        ok = username == 'test' and password == 'test'
        print(f'password auth user={username} ok={ok}', flush=True)
        return ok

    def public_key_auth_supported(self):
        return True

    def kbdint_auth_supported(self):
        return True

    def get_kbdint_challenge(self, username, lang, submethods):
        if username == 'kbd1':
            return '', '', '', [('Password: ', False)]
        if username == 'kbd2':
            return '', '', '', [('Password: ', False), ('PIN: ', False)]
        return False

    def validate_kbdint_response(self, username, responses):
        want = {'kbd1': ['test'], 'kbd2': ['test', '1234']}.get(username)
        ok = want is not None and list(responses) == want
        print(f'kbdint auth user={username} responses={len(responses)} ok={ok}', flush=True)
        return ok


class ChrootSFTP(asyncssh.SFTPServer):
    def __init__(self, chan):
        super().__init__(chan, chroot=ROOT)


async def main():
    kind = os.environ.get('HOSTKEY', 'ed25519')
    key = asyncssh.generate_private_key(ALGS[kind], **({'key_size': 3072} if kind == 'rsa' else {}))
    blob = key.export_public_key('openssh').split()[1]
    raw = base64.b64decode(blob)
    print(f'host key {ALGS[kind]}', flush=True)
    print('hostpubsha256=' + base64.b64encode(hashlib.sha256(raw).digest()).decode().rstrip('='), flush=True)
    print('hostpubmd5=' + hashlib.md5(raw).hexdigest(), flush=True)
    extra = {}
    for env, opt in (('SIGALGS', 'signature_algs'), ('KEXALGS', 'kex_algs')):
        if os.environ.get(env):
            extra[opt] = os.environ[env].split(',')
    await asyncssh.create_server(Server, '', int(os.environ.get('PORT', '22')), server_host_keys=[key],
                                 sftp_factory=ChrootSFTP, allow_scp=True, **extra)
    print('listening', flush=True)
    await asyncio.Future()

asyncio.run(main())
