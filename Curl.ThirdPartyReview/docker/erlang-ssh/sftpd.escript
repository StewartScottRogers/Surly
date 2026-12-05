#!/usr/bin/env escript
%% Erlang/OTP ssh:daemon as an SFTP-only server (fourth SSH stack, after OpenSSH, SFTPGo and asyncssh).
%% Host keys (RSA 2048 and ECDSA P-256) are generated at every start, never stored.
%% Env: SFTP_USER (default test), SFTP_PASS (default secret), SFTP_ROOT (default /srv/sftp), PORT (default 2222),
%%      AUTH_METHODS (default "password,keyboard-interactive"; "publickey" needs /keys/authorized_keys).
%%! -noshell
main(_) ->
    ok = application:ensure_started(crypto),
    ok = application:ensure_started(asn1),
    ok = application:ensure_started(public_key),
    ok = ssh:start(),
    SysDir = "/tmp/sshd-keys",
    ok = filelib:ensure_dir(SysDir ++ "/"),
    Rsa = public_key:generate_key({rsa, 2048, 65537}),
    Ec = public_key:generate_key({namedCurve, secp256r1}),
    ok = file:write_file(SysDir ++ "/ssh_host_rsa_key",
                         public_key:pem_encode([public_key:pem_entry_encode('RSAPrivateKey', Rsa)])),
    ok = file:write_file(SysDir ++ "/ssh_host_ecdsa_key",
                         public_key:pem_encode([public_key:pem_entry_encode('ECPrivateKey', Ec)])),
    User = env("SFTP_USER", "test"),
    Pass = env("SFTP_PASS", "secret"),
    Root = env("SFTP_ROOT", "/srv/sftp"),
    ok = filelib:ensure_dir(Root ++ "/"),
    ok = filelib:ensure_dir("/keys/"),
    Port = list_to_integer(env("PORT", "2222")),
    Opts = [{system_dir, SysDir},
            {user_dir, "/keys"},
            {user_passwords, [{User, Pass}]},
            {auth_methods, env("AUTH_METHODS", "password,keyboard-interactive")},
            {shell, disabled},
            {exec, disabled},
            {subsystems, [ssh_sftpd:subsystem_spec([{root, Root}, {cwd, "/"}])]}],
    {ok, _} = ssh:daemon(Port, Opts),
    io:format("erlang ssh ~s (OTP ~s) SFTP daemon on ~p, root ~s~n",
              [vsn(ssh), erlang:system_info(otp_release), Port, Root]),
    receive stop -> ok end.

env(K, D) -> case os:getenv(K) of false -> D; "" -> D; V -> V end.

vsn(App) -> {ok, V} = application:get_key(App, vsn), V.
