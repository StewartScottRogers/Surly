"""Scriptable pyftpdlib 2.2.0 server for curl reviews.

Users (published test values, passwords from env if set):
  test / secret              normal login, UNIX "ls -l" LIST
  dos  / secret              MS-DOS / IIS style LIST ("12-02-26  11:27PM       <DIR>          sub")
  acct / secret + ACCT acct1 PASS answers "332 Need account for login."; ACCT acct1 -> 230, other -> 530
  anonymous                  read-only (ANON=1, default on)

Env: PASV_ADDRESS (default 127.0.0.1), PASV_MIN/PASV_MAX (passive range, same numbers inside and outside),
     PORT (listen port, default 21), FTP_PASS (default "secret"), FTP_ACCOUNT (default "acct1"),
     LIST_STYLE_TEST (unix|msdos, default unix) to switch the "test" user too.
"""
import os
import time

from pyftpdlib.authorizers import DummyAuthorizer, AuthenticationFailed
from pyftpdlib.filesystems import AbstractedFS
from pyftpdlib.handlers import FTPHandler
from pyftpdlib.servers import FTPServer

ROOT = "/srv/ftp"
PASSWORD = os.environ.get("FTP_PASS", "secret")
ACCOUNT = os.environ.get("FTP_ACCOUNT", "acct1")
MSDOS_USERS = {"dos"}
if os.environ.get("LIST_STYLE_TEST", "unix") == "msdos":
    MSDOS_USERS.add("test")


class ReviewFS(AbstractedFS):
    def format_list(self, basedir, listing, ignore_err=True):
        if self.cmd_channel.username not in MSDOS_USERS:
            yield from super().format_list(basedir, listing, ignore_err)
            return
        for name in listing:
            path = os.path.join(basedir, name)
            try:
                st = self.lstat(path)
            except OSError:
                if ignore_err:
                    continue
                raise
            t = time.localtime(st.st_mtime)
            stamp = time.strftime("%m-%d-%y  %I:%M%p", t)
            if self.isdir(path):
                yield f"{stamp}       <DIR>          {name}\r\n".encode("utf8", self.cmd_channel.unicode_errors)
            else:
                yield f"{stamp} {st.st_size:>20} {name}\r\n".encode("utf8", self.cmd_channel.unicode_errors)


class ReviewHandler(FTPHandler):
    abstracted_fs = ReviewFS
    proto_cmds = FTPHandler.proto_cmds.copy()
    proto_cmds["ACCT"] = dict(perm=None, auth=False, arg=True, help="Syntax: ACCT <SP> account-information.")

    _pending = None  # (home, password, msg_login) while waiting for ACCT

    def ftp_PASS(self, line):
        if self.username == "acct" and not self.authenticated:
            try:
                self.authorizer.validate_authentication(self.username, line, self)
            except AuthenticationFailed as err:
                self.handle_auth_failed(str(err), line)
                return
            self._pending = (self.authorizer.get_home_dir(self.username), line,
                             self.authorizer.get_msg_login(self.username))
            self.respond("332 Need account for login.")
            return
        super().ftp_PASS(line)

    def ftp_ACCT(self, line):
        if self.authenticated:
            self.respond("202 Account not needed, already logged in.")
            return
        if not self._pending:
            self.respond("503 Login with USER and PASS first.")
            return
        pending, self._pending = self._pending, None
        if line != ACCOUNT:
            self.handle_auth_failed("Account rejected.", pending[1])
            return
        self.handle_auth_success(*pending)


def main():
    auth = DummyAuthorizer()
    for user in ("test", "dos", "acct"):
        auth.add_user(user, PASSWORD, ROOT, perm="elradfmwMT")
    if os.environ.get("ANON", "1") == "1":
        auth.add_anonymous(ROOT)
    handler = ReviewHandler
    handler.authorizer = auth
    handler.masquerade_address = os.environ.get("PASV_ADDRESS", "127.0.0.1")
    lo, hi = int(os.environ.get("PASV_MIN", "30000")), int(os.environ.get("PASV_MAX", "30009"))
    handler.passive_ports = range(lo, hi + 1)
    handler.banner = "pyftpdlib 2.2.0 review server ready."
    server = FTPServer(("0.0.0.0", int(os.environ.get("PORT", "21"))), handler)
    server.serve_forever()


if __name__ == "__main__":
    main()
