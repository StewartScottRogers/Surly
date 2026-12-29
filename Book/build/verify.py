#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""Run every recipe's cases against the surl, curl and dotnet on PATH (or
SURLY_SURL, SURLY_CURL and SURLY_DOTNET) and write verified.yml beside each recipe.

For each recipe: make a temporary working directory, write the fixtures,
allocate a free port, start the servers and wait until each is ready, run every
case and compare exit code, stdout, stderr and files with its expectations, stop
the servers, and record the result. A recipe passes only if every case passes.

A program: case (schema 2, ADR-0008) is a C# file-based app in the recipe folder.
It is built once with `dotnet build <file>.cs`, then each case runs it with
`dotnet run --no-build <file>.cs -- <args>` in the working directory, so its
output is the program's alone. Packages come from the configured NuGet feeds;
SURLY_NUGET_SOURCE adds one folder or feed (for packages not yet published).

An mcp recipe's cases are C# programs on the official MCP SDK (ADR-0008 item 7,
amended 2026-11-19) that start surl-mcp and curl-mcp by name. verify finds the
hosts on PATH or through SURLY_SURL_MCP and SURLY_CURL_MCP, puts shims for them
first on PATH for those programs, and records the version each host reports in
the MCP handshake.

Only the tools a recipe uses are needed, and only their versions are recorded.

Usage:  python3 build/verify.py [-j N] [key ...]   (all recipes when no key is given;
        -j N or SURLY_JOBS=N runs N recipes side by side)
        python3 build/verify.py --program-tasks <Curl> <Surl> [key ...]   (runs no cases: files a
        task on the program's board for each broken recipe Factory/Faults.yml judges its fault,
        and records it in Factory/Program-Tasks.yml; see program_tasks.py, ADR-0011 and ADR-0012)
Exit:   0 when every recipe passed; 1 when any failed or the binaries are missing.
Then run build.py so the book shows the new status.
"""
import base64, collections, datetime, hashlib, os, platform, random, re, shlex, shutil, socket, subprocess, sys, tempfile, threading, time
from pathlib import Path
import yaml
from recipes import (PORT_NAMES, served_chain, recipes, substitute, book_values, dir_url_path, posix_values, windows_values, programs,
                     program_packages, mcp_hosts, MCP_HOSTS)
from mcp import Host, McpError

WINDOWS = os.name == "nt"
PLATFORM = {"Windows": "windows", "Linux": "linux", "Darwin": "macos"}.get(platform.system(), platform.system().lower())


def binary(name):
    variable = "SURLY_" + name.upper().replace("-", "_")
    path = os.environ.get(variable) or shutil.which(name)
    if not path:
        sys.exit(f"{name} not found: put it on PATH or set {variable}")
    return path


def tools(spec):
    """The programs a recipe needs: surl or curl at the head of a server or run line, dotnet for a program."""
    heads = [s["command"].split()[0] for s in (spec.get("servers") or {}).values()]
    heads += [c.split()[0] for c in (spec.get("setup") or []) + (spec.get("seed") or [])]
    heads += [c["run"].split()[0] for c in spec["cases"] if "run" in c]
    needed = {h for h in heads if h in ("surl", "curl")}
    if programs(spec):
        needed.add("dotnet")
    if mcp_hosts(spec):
        needed.add("dotnet")                     # an mcp recipe's C# programs
    return needed | set(mcp_hosts(spec))


host_shims, host_versions_seen, BINS = {}, {}, {}


def hosts_on_path(bins):
    """A folder with surl-mcp and curl-mcp shims that run the pinned hosts, so a recipe's C#
    program can start them by name, as a reader's would from PATH. Made once per run."""
    if "dir" not in host_shims:
        folder = Path(tempfile.mkdtemp(prefix="surly-mcp-hosts-"))
        for name in MCP_HOSTS.values():
            if name in bins:
                if WINDOWS:
                    (folder / f"{name}.cmd").write_text(f'@"{bins[name]}" %*' + chr(13) + chr(10), encoding="utf-8")
                else:
                    shim = folder / name
                    shim.write_text(f'#!/bin/sh{chr(10)}exec "{bins[name]}" "$@"{chr(10)}', encoding="utf-8")
                    shim.chmod(0o755)
        host_shims["dir"] = folder
    return host_shims["dir"]


def host_version(name, bins):
    """The version an MCP host reports in the initialize handshake (curl-mcp has no --version)."""
    if name not in host_versions_seen:
        root = Path(tempfile.mkdtemp(prefix="surly-mcp-version-"))
        try:
            host = Host([bins[name]] + (["--root", str(root)] if name == "surl-mcp" else []), cwd=root,
                        env=None if name == "surl-mcp" else dict(os.environ, CURL_MCP_ROOT=str(root)))
            host_versions_seen[name] = host.version
            host.close()
        except McpError as e:
            host_versions_seen[name] = f"unknown ({e})"
        finally:
            shutil.rmtree(root, ignore_errors=True)
    return host_versions_seen[name]


def version(path):
    out = subprocess.run([path, "--version"], capture_output=True, text=True).stdout
    m = re.match(r"\S+\s+(\S+)", out)
    return m.group(1) if m else out.strip().split("\n")[0]


PORTS_GIVEN = collections.deque(maxlen=1000)     # the last ports handed out, so recipes side by side never share one
PORTS_LOCK = threading.Lock()


def free_port():
    """A port free for both TCP and UDP: DNS, TFTP, CoAP and QUIC listen on UDP, and Windows
    reserves UDP ranges that are free for TCP, where a UDP bind fails (surl exit 45)."""
    # The OS's own choice (port 0) comes from the ephemeral range, which Windows' UDP reservations
    # overlap heavily, so pick at random below it and check both protocols. Linux's range starts at
    # 32768: above that the kernel may give the port to any outgoing connection before the recipe uses it.
    with PORTS_LOCK:
        port = unused_port()
        PORTS_GIVEN.append(port)
        return port


def unused_port():
    for _ in range(500):
        port = random.randint(20000, 32767)
        if port in PORTS_GIVEN:
            continue
        try:
            with socket.socket() as tcp, socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as udp:
                tcp.bind(("127.0.0.1", port))
                udp.bind(("127.0.0.1", port))
            return port
        except OSError:
            continue
    raise RuntimeError("no port free for both TCP and UDP after 500 tries")


def wait_port(port, seconds=10):
    end = time.time() + seconds
    while time.time() < end:
        with socket.socket() as s:
            s.settimeout(0.2)
            if s.connect_ex(("127.0.0.1", port)) == 0:
                return True
        time.sleep(0.1)
    return False


def write_fixtures(root, fixtures):
    for rel, content in (fixtures or {}).items():
        p = root / rel
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(content, encoding="utf-8", newline="")   # exactly as written: no CRLF on Windows


def plain_sh():
    """The sh that leaves PATH alone. Git for Windows' bin/sh.exe is a wrapper that puts its own
    mingw64/bin (and that curl) first on PATH, so a recipe's script would run upstream curl, not the
    pinned one; its usr/bin/sh.exe is the plain MSYS shell. Elsewhere, sh as found."""
    found = shutil.which("sh")
    if WINDOWS and found:
        here = Path(found).resolve().parent
        raw = here.parent / "usr" / "bin" / "sh.exe"
        if here.name.lower() == "bin" and raw.exists():
            return str(raw)
    return found


def put_pinned_first(bins):
    """Every case, server, setup line and script finds the pinned surl and curl by name first, and
    on Windows the MSYS tools (cat, grep, sed) that a recipe's script uses."""
    first = [str(Path(bins[name]).parent) for name in ("surl", "curl") if name in bins]
    sh = plain_sh()
    if WINDOWS and sh:
        first.append(str(Path(sh).parent))
    if first:
        os.environ["PATH"] = os.pathsep.join(first + [os.environ.get("PATH", "")])
    if sh:
        BINS.setdefault("sh", sh)


def resolve(cmd, bins):
    """Replace a leading surl/curl with the pinned binary, and a leading sh with plain_sh()."""
    exe, _, rest = cmd.partition(" ")
    if exe in bins:
        return f'"{bins[exe]}" {rest}'
    if exe == "sh" and WINDOWS and "sh" in BINS:
        return f'"{BINS["sh"]}" {rest}'
    return cmd


def build_program(path, root, bins):
    """Build a C# file-based app once; returns None, or why it would not build."""
    cmd = [bins["dotnet"], "build", str(path), "--nologo", "-v", "q"]
    source = os.environ.get("SURLY_NUGET_SOURCE")
    if source:
        cmd.append(f"--property:RestoreAdditionalProjectSources={source}")
    try:
        r = subprocess.run(cmd, cwd=root, capture_output=True, text=True, timeout=600)
    except subprocess.TimeoutExpired:
        return f"dotnet build {path.name} timed out"
    if r.returncode:
        tail = [l for l in (r.stdout + r.stderr).splitlines() if l.strip()][-5:]
        return f"dotnet build {path.name} failed: " + " | ".join(tail)
    return None


# The MCP client: McpBridge.cs (the official C# SDK) unless SURLY_MCP_CLIENT=python asks for
# the original standard-library client.


STUCK_MAX = 4000         # characters of where a program was waiting, in the log


def native_stacks(pid):
    """The native stacks of a program too stuck to give a dump, or "". Only macOS has `sample`, which reads
    them from outside; dotnet-dump needs the program itself to answer."""
    if not shutil.which("sample"):
        return ""
    with tempfile.TemporaryDirectory() as root:
        report = Path(root) / "sample.txt"
        try:
            subprocess.run(["sample", pid, "1", "-file", str(report)], capture_output=True, timeout=30)
            lines = report.read_text(encoding="utf-8", errors="replace").splitlines()
        except (OSError, subprocess.TimeoutExpired):
            return ""
    start = next((i for i, line in enumerate(lines) if line.startswith("Call graph:")), 0)
    return "\n".join(lines[start:start + 120])


def where_it_waits(group, root):
    """What the .NET programs of a process group are awaiting, from a dump of each, or "" when that
    cannot be read. It needs the dotnet-dump tool (CI installs it) and a process group (Linux, macOS).
    A dump holds the program's memory, so it is deleted at once and never uploaded."""
    if WINDOWS or not shutil.which("dotnet-dump"):
        return ""
    found = []
    pids = subprocess.run(["pgrep", "-g", str(group)], capture_output=True, text=True).stdout.split()
    for pid in pids:
        dump = Path(root) / f"stuck-{pid}.dmp"
        try:
            subprocess.run(["dotnet-dump", "collect", "-p", pid, "-o", str(dump)], capture_output=True, timeout=60)
            if dump.exists():
                waits = subprocess.run(["dotnet-dump", "analyze", str(dump), "-c", "dumpasync", "-c", "exit"],
                                       capture_output=True, text=True, timeout=120).stdout
                stacks = waits.find("STACK 1")          # none: `dotnet run` itself, waiting for the program
                if stacks >= 0:
                    found.append(f"process {pid} awaits:\n{waits[stacks:].strip()}")
        except (OSError, subprocess.TimeoutExpired) as failure:
            found.append(f"process {pid}: no dump ({type(failure).__name__})\n{native_stacks(pid)}".rstrip())
        finally:
            dump.unlink(missing_ok=True)
    return "\n".join(found)[:STUCK_MAX]


class StillRunning:
    """A command that outlived its timeout: what it had printed, and where it was waiting."""
    def __init__(self, out, err, waits):
        # Taking the dump makes the program itself print "[createdump] ..." lines.
        self.out, self.err = (re.sub(r"^\[createdump\].*\n?", "", text or "", flags=re.M) for text in (out, err))
        self.waits = waits

    def __str__(self):
        said = f"; it had printed {self.out[-500:]!r}, and on standard error {self.err[-500:]!r}"
        return said + (f"; {self.waits}" if self.waits else "")


def run_bounded(cmd, shell, root, timeout, env):
    """Run a case's command; StillRunning if it outlives its timeout. On a timeout the whole process tree
    is killed: killing only the shell leaves its curl holding the output pipe, and the read then
    waits for ever (Windows), which stalled whole verify runs."""
    p = subprocess.Popen(cmd, shell=shell, cwd=root, env=env, stdout=subprocess.PIPE, stderr=subprocess.PIPE,
                         text=True, start_new_session=not WINDOWS,
                         creationflags=subprocess.CREATE_NEW_PROCESS_GROUP if WINDOWS else 0)
    try:
        out, err = p.communicate(timeout=timeout)
        return subprocess.CompletedProcess(cmd, p.returncode, out, err)
    except subprocess.TimeoutExpired:
        waits = where_it_waits(p.pid, root)
        if WINDOWS:
            subprocess.run(["taskkill", "/T", "/F", "/PID", str(p.pid)], capture_output=True)
        else:
            import signal
            os.killpg(p.pid, signal.SIGKILL)
        out = err = ""
        try:
            out, err = p.communicate(timeout=10)
        except subprocess.TimeoutExpired:
            pass
        return StillRunning(out, err, waits)


OBSERVED_MAX = 1500      # characters of one case's output kept in verified.yml


def observed_text(text, ports, root):
    """What a case printed, as the book shows commands (ADR-0030): the run's free ports become the
    book's 8080 upward and its temporary folder $PWD. Long output is cut, and says so."""
    shown = book_values()
    for folder in sorted({str(root), root.as_posix(), str(root.resolve()), root.resolve().as_posix(),
                          dir_url_path(root)}, key=len, reverse=True):
        text = text.replace(folder, shown["dir"])
    by_number = {str(number): shown[name] for name, number in ports.items()}
    text = re.sub(r"(?<![\w.])(?:" + "|".join(by_number) + r")(?!\w)", lambda m: by_number[m.group()], text)
    return text if len(text) <= OBSERVED_MAX else text[:OBSERVED_MAX] + "\n[cut]"


def run_case(case, recipe, root, values, bins, built, program_env=None):
    """Run one case; returns (passed, why not, its standard output or None)."""
    write_fixtures(root, case.get("fixtures"))
    if "program" in case:
        path = recipe / case["program"]
        if path not in built:
            built[path] = build_program(path, root, bins)
        if built[path]:
            return False, built[path], None
        cmd = [bins["dotnet"], "run", "--no-build", str(path), "--"] + [substitute(a, values) for a in case.get("args", [])]
        shell, timeout = False, case.get("timeout", 60)
    else:
        cmd = resolve(substitute(case["run"], values), bins)
        shell, timeout = True, case.get("timeout", 30)
    r = run_bounded(cmd, shell, root, timeout, program_env if "program" in case else None)
    if isinstance(r, StillRunning):
        return False, f"timed out after {timeout} s{r}", None
    exp = case["expect"]
    problems = []
    if r.returncode != exp.get("exit", 0):
        problems.append(f"exit {r.returncode}, expected {exp.get('exit', 0)}")
        if r.stderr.strip():
            # Why it ended so: the first lines, where .NET names the exception and curl its error.
            problems.append("stderr began: " + " | ".join(r.stderr.strip().splitlines()[:3])[:500])
    if "stdout" in exp and r.stdout != exp["stdout"]:
        problems.append(f"stdout {r.stdout!r}, expected {exp['stdout']!r}")
    if "stdout-matches" in exp and not re.search(exp["stdout-matches"], r.stdout, re.S):
        problems.append(f"stdout {r.stdout!r} does not match /{exp['stdout-matches']}/")
    if "stderr-contains" in exp and exp["stderr-contains"] not in r.stderr:
        problems.append(f"stderr {r.stderr!r} lacks {exp['stderr-contains']!r}")
    for rel, content in (exp.get("files") or {}).items():
        p = root / rel
        if not p.exists():
            problems.append(f"file {rel} missing")
        elif content is not None and p.read_text(encoding="utf-8") != content:
            problems.append(f"file {rel} is {p.read_text(encoding='utf-8')!r}, expected {content!r}")
    return (not problems), "; ".join(problems), r.stdout


def listener_count(command):
    """How many "Listening on" lines a surl command line prints: one per listen URL and per --proxy
    URL. A --control URL prints "Control endpoint listening on", and a --user-ldap URL is a directory
    surl queries; neither counts (build.py's listen_lines says the same)."""
    try:
        args = shlex.split(command)
    except ValueError:
        return 0
    count, skip = 0, False
    for i, arg in enumerate(args[1:], 1):
        if skip:
            skip = False
            continue
        name, eq, _ = arg.partition("=")
        if name in ("--control", "--proxy", "--user-ldap"):
            skip = not eq
            count += name == "--proxy"
            continue
        if re.fullmatch(r"[a-z][a-z0-9+.-]*://\S+", arg):
            count += 1
    return count


def remove_intermediates(root, chain_file):
    """Take the certificates of a served chain out of the Windows user's CA store, by thumbprint: a surl stopped by
    force leaves them there (served_chain in recipes.py)."""
    if not chain_file or not (Path(root) / chain_file).is_file():
        return
    pem = (Path(root) / chain_file).read_text(encoding="utf-8")
    for body in re.findall(r"-----BEGIN CERTIFICATE-----(.+?)-----END", pem, re.S):
        thumbprint = hashlib.sha1(base64.b64decode(body)).hexdigest()
        subprocess.run(["certutil", "-user", "-delstore", "CA", thumbprint], capture_output=True)


def start_server(name, server, root, values, ports, bins):
    """Start one server and wait until it is ready; returns (process, why it failed or None)."""
    cmd = resolve(substitute(server["command"], values), bins)
    # No shell: killing a shell leaves the server running on Windows. Output goes to a
    # temporary file, since a pipe nobody reads fills up and stalls a talkative server.
    log = tempfile.TemporaryFile()
    p = subprocess.Popen(cmd if WINDOWS else shlex.split(cmd), cwd=root, stdout=log, stderr=log)
    # ready: port waits for every port placeholder the command names (TCP only).
    waits = [ports[n] for n in PORT_NAMES if "{{" + n + "}}" in server["command"]]
    missed = [port for port in waits if not wait_port(port)] if server.get("ready", "port") == "port" else []
    if missed:
        # Say what the server printed (its last lines) and whether it is still running, so a
        # failure on a CI machine nobody can log in to says why.
        log.seek(0)
        said = log.read().decode("utf-8", "replace").strip().splitlines()[-5:]
        state = "still running" if p.poll() is None else f"exited {p.returncode}"
        printed = "; it printed: " + " | ".join(said) if said else "; it printed nothing"
        return p, f"server {name} never listened on {', '.join(map(str, missed))} ({state}{printed})"
    # A UDP listener (TFTP, DNS, CoAP, QUIC) cannot be probed from outside, and a surl run as a .NET
    # tool takes longer to start than a native one: wait for surl's own "Listening on" lines, one per
    # listen URL on its command line, before the first case (up to 10 s). A command that is not surl,
    # or prints none, falls back to the short pause.
    expected = listener_count(substitute(server["command"], values)) if server["command"].split()[0] == "surl" else 0
    end = time.time() + 10
    while expected and time.time() < end and p.poll() is None:
        log.seek(0)
        if log.read().count(b"Listening on ") >= expected:
            break
        time.sleep(0.1)
    time.sleep(0.2)
    return p, None


def run_lines(lines, what, root, values, bins):
    """Run setup: or seed: command lines in the working directory; each must exit 0."""
    for line in lines or []:
        cmd = resolve(substitute(line, values), bins)
        r = subprocess.run(cmd, shell=True, cwd=root, capture_output=True, text=True, timeout=120)
        if r.returncode:
            return f"{what} `{line}` exited {r.returncode}: {(r.stderr or r.stdout).strip()[-300:]}"
    return None


def verify_recipe(recipe, spec, bins):
    root = Path(tempfile.mkdtemp(prefix=f"surly-{spec['key']}-"))
    ports = {name: free_port() for name in PORT_NAMES}
    values = windows_values(ports, root) if WINDOWS else posix_values(ports, root)
    write_fixtures(root, spec.get("fixtures"))
    servers = spec.get("servers") or {}
    procs, results, failures, built, observed = {}, {}, [], {}, {}
    # An mcp recipe's programs find surl-mcp and curl-mcp on PATH, as a reader's would.
    program_env = None
    if mcp_hosts(spec):
        program_env = dict(os.environ, PATH=str(hosts_on_path(bins)) + os.pathsep + os.environ.get("PATH", ""))
    try:
        # setup: preparation (certificates, keys) before any server starts; none is a claim.
        why = run_lines(spec.get("setup"), "setup", root, values, bins)
        if why:
            failures.append(why)
        for name, server in ([] if failures else servers.items()):
            # platforms: a server that can start on some platforms only (a Hyper-V socket) is left out elsewhere.
            if server.get("platforms") and PLATFORM not in server["platforms"]:
                continue
            procs[name], why = start_server(name, server, root, values, ports, bins)
            if why:
                failures.append(why)
                break
        # A server that has already exited failed to start (45: its port was taken). Say so,
        # rather than let its clients fail later with a refused connection.
        for name, p in procs.items():
            if p.poll() is not None:
                failures.append(f"server {name} exited at start with {p.returncode}")
        # seed: puts things into the running servers (mail, files, messages) before the first
        # case, the Solution included; none is a claim.
        if not failures:
            why = run_lines(spec.get("seed"), "seed", root, values, bins)
            if why:
                failures.append(why)
        if not failures:
            for case in spec["cases"]:
                # restart: stops the named server and starts it again, same command and ports,
                # before this case: what a server keeps across a restart becomes a claim.
                for name in case.get("restart") or []:
                    procs[name].kill()
                    procs[name].wait()
                    procs[name], why = start_server(name, servers[name], root, values, ports, bins)
                    if why or procs[name].poll() is not None:
                        failures.append(f"case {case['id']}: restarting {name}: {why or 'it exited'}")
                        break
                else:
                    # platforms: a claim true on some platforms only (WinLDAP, SSPI) is skipped elsewhere.
                    if case.get("platforms") and PLATFORM not in case["platforms"]:
                        results[case["id"]] = "skipped"
                        continue
                    ok, why, printed = run_case(case, recipe, root, values, bins, built, program_env)
                    results[case["id"]] = "pass" if ok else "fail"
                    # An exact stdout is its own record; only a pattern leaves the output unknown.
                    if ok and "stdout-matches" in case["expect"]:
                        observed[case["id"]] = observed_text(printed, ports, root)
                    if not ok:
                        failures.append(f"case {case['id']}: {why}")
                    continue
                results[case["id"]] = "fail"
                break
    finally:
        for p in procs.values():
            p.kill()
            p.wait()
        if WINDOWS:
            for server in servers.values():
                remove_intermediates(root, served_chain(spec, server["command"]))
        shutil.rmtree(root, ignore_errors=True)
    return results, failures, observed


def recipe_versions(recipe, spec, tool_versions):
    """Every version this recipe ran against: its tools and MCP hosts, then each package its programs name."""
    found = {t: tool_versions[t] for t in ("surl", "curl", "dotnet") if t in tools(spec)}
    found.update({name: host_version(name, BINS) for name in mcp_hosts(spec)})
    for program in programs(spec):
        for name, ver in program_packages(recipe / program).items():
            found[name] = ver
    return found


WRITE = [True]
RETRY = [0]          # --retry-broken: more runs for a broken recipe (CI)
VERIFIED = []        # keys that passed this run, so their program tasks close (ADR-0012)


def show(lines, failed, quiet):
    """Print a recipe's result; quiet prints only a broken one, each failure cut short."""
    if quiet and not failed and not any(": flaky: " in l for l in lines):
        return
    if quiet:
        lines = [l if len(l) <= 300 else l[:297] + "..." for l in "\n".join(lines).split("\n")]
    print("\n".join(lines), flush=True)


def check_one(recipe, spec, bins, tool_versions, today):
    """Verify one recipe and write its verified.yml; returns the lines to print and whether it failed."""
    lines = []
    results, failures, observed = verify_recipe(recipe, spec, bins)
    if any(f.endswith("exited at start with 45") for f in failures):
        # Another program took a free port between allocation and bind: not the recipe's
        # fault. Try once more on fresh ports, and say so.
        lines.append(f"{spec['key']}: a server's port was taken; retrying once on fresh ports")
        results, failures, observed = verify_recipe(recipe, spec, bins)
    first_failures = list(failures)
    for attempt in range(RETRY[0]):
        if not failures:
            break
        # --retry-broken (CI): a loaded runner can lose a race a recipe has not yet been made
        # proof against. Run it again; if it passes, it counts, and the first failure is
        # printed as "flaky" so the recipe is still fixed.
        results, failures, observed = verify_recipe(recipe, spec, bins)
        if not failures:
            lines.append(f"{spec['key']}: flaky: failed, then passed on retry {attempt + 1}; first failure:\n  "
                         + "\n  ".join(first_failures))
    status = "verified" if not failures else "broken"
    if not failures:
        VERIFIED.append(spec["key"])
    versions = recipe_versions(recipe, spec, tool_versions)
    previous = spec["verified"]
    platforms = sorted(set(previous.get("platforms", []) if previous.get("status") == "verified"
                           and previous.get("versions") == versions else []) | {PLATFORM}) if status == "verified" else [PLATFORM]
    record = {"status": status, "versions": versions, "date": today,
              "platforms": platforms, "cases": results}
    if observed:
        record["observed"] = observed      # what each pattern case printed (ADR-0030)
    if failures:
        record["failures"] = failures
    if WRITE[0]:
        (recipe / "verified.yml").write_text(
            "# Written by build/verify.py. Do not edit; re-run verify.py instead.\n"
            + yaml.safe_dump(record, sort_keys=False), encoding="utf-8")
    lines.append(f"{spec['key']}: {status}" + ("" if not failures else "\n  " + "\n  ".join(failures)))
    return lines, bool(failures)


def main():
    import argparse
    parser = argparse.ArgumentParser(description="Run every case of the named recipes (all when none is named).")
    parser.add_argument("keys", nargs="*", help="recipe keys")
    parser.add_argument("-j", "--jobs", type=int, default=int(os.environ.get("SURLY_JOBS", "1")),
                        help="recipes to run side by side")
    parser.add_argument("-q", "--quiet", action="store_true",
                        help="print only broken recipes (each failure cut to 300 characters) and a one-line total")
    parser.add_argument("--no-write", action="store_true",
                        help="write no verified.yml (a check against a local, unreleased build)")
    parser.add_argument("--retry-broken", type=int, default=0, metavar="N",
                        help="run a broken recipe up to N more times; one that then passes counts, and is "
                             "printed as flaky with its first failure (for CI, whose loaded runners lose races)")
    parser.add_argument("--shard", metavar="I/N",
                        help="run only every Nth recipe starting at the Ith (1-based), so N machines share the book")
    parser.add_argument("--program-tasks", nargs=2, metavar=("CURL", "SURL"),
                        help="run no cases: for each broken recipe judged the program's fault in Factory/Faults.yml, "
                             "write a task on the Curl or Surl board (paths to those repositories) and record it "
                             "in Factory/Program-Tasks.yml (ADR-0011, ADR-0012)")
    opts = parser.parse_args()
    if opts.program_tasks:
        from program_tasks import board_script, file_tasks
        selected = [(recipe, spec) for _, _, recipe, spec in recipes(set(opts.keys) or None)]
        repos = dict(zip(("curl", "surl"), opts.program_tasks))
        for repo in repos.values():
            board_script(repo)
        lines = file_tasks(selected, repos, datetime.date.today().isoformat())
        print("\n".join(lines) if lines else "No broken recipe is judged a program's fault without a task.")
        return
    jobs, wanted = opts.jobs, set(opts.keys)
    WRITE[0] = not opts.no_write
    RETRY[0] = max(0, opts.retry_broken)
    selected = [(recipe, spec) for _, _, recipe, spec in recipes(wanted or None)]
    if opts.shard:
        i, n = (int(x) for x in opts.shard.split("/"))
        if not 1 <= i <= n:
            sys.exit(f"--shard {opts.shard}: I must be between 1 and N")
        selected = selected[i - 1::n]
    bins = {t: binary(t) for t in sorted(set().union(*(tools(spec) for _, spec in selected)))}
    BINS.update(bins)
    put_pinned_first(bins)
    tool_versions = {k: version(v) for k, v in bins.items() if k not in MCP_HOSTS.values()}
    today = datetime.date.today().isoformat()
    any_failed, counts = False, {False: 0, True: 0}
    if jobs <= 1:
        for recipe, spec in selected:
            lines, failed = check_one(recipe, spec, bins, tool_versions, today)
            any_failed |= failed
            counts[failed] += 1
            show(lines, failed, opts.quiet)
    else:
        # Recipes are independent (own temporary folder, own free ports, own servers), so
        # they can run side by side; results print in book order as each one finishes.
        from concurrent.futures import ThreadPoolExecutor
        with ThreadPoolExecutor(max_workers=jobs) as pool:
            futures = [pool.submit(check_one, recipe, spec, bins, tool_versions, today) for recipe, spec in selected]
            for future in futures:
                lines, failed = future.result()
                any_failed |= failed
                counts[failed] += 1
                show(lines, failed, opts.quiet)
    if WRITE[0]:
        # A recipe with a filed program task that passes again closes the loop (ADR-0012).
        from program_tasks import drop_closed
        for line in drop_closed(VERIFIED):
            print(line, flush=True)
    if opts.quiet:
        print(f"{counts[False]} of {counts[False] + counts[True]} verified", flush=True)
    sys.exit(1 if any_failed else 0)


if __name__ == "__main__":
    main()
