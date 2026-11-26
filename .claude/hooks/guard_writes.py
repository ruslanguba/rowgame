#!/usr/bin/env python3
"""PreToolUse guard for the Bash and PowerShell tools in this repository.

Adapted from the author's earlier Unity project. Paths are derived at runtime (repository = two
levels above this file), so the file carries no machine-specific user names.

Denies a shell command that writes, moves or deletes files outside the allowed roots: the
repository, the Claude temp folder (session scratchpads, task outputs) and this project's Claude
memory folder. It checks output redirections (>, >>, &>, 2>), tee and the usual
file commands (cp, mv, rm, touch, mkdir, sed -i, dd, curl -o, wget -O, rsync) plus their
PowerShell counterparts (Out-File, Set-Content, Add-Content, Tee-Object, New-Item, Copy-Item,
Move-Item, Remove-Item, Rename-Item, Invoke-WebRequest -OutFile, [IO.File]::Write...). Nested
`bash -c` and `powershell -Command` strings are checked too.

This is a best-effort text check, not a sandbox: a program that opens files itself
(python -c "open(...)"), a path hidden in a variable the guard cannot resolve, a command
substitution inside quotes, or a command it does not know still gets through. Any error inside
the guard lets the command run (fail open).

The hook reads the PreToolUse JSON on stdin. Run with --self-test to check the rules.
"""
import json
import ntpath
import os
import re
import shlex
import shutil
import sys


def _git_bash_root():
    """What "/" means in Git Bash: the Git for Windows install folder."""
    git = shutil.which("git")
    if git:
        parts = ntpath.normpath(git).split("\\")
        for marker in ("mingw64", "cmd", "bin"):  # mingw64 first: its bin\ is not the root
            if marker in (p.lower() for p in parts[:-1]):
                index = [p.lower() for p in parts].index(marker)
                return "\\".join(parts[:index])
    return r"C:\Program Files\Git"


HOME = os.environ.get("USERPROFILE") or os.path.expanduser("~")
TEMP = ntpath.join(os.environ.get("LOCALAPPDATA") or ntpath.join(HOME, "AppData", "Local"), "Temp")
GIT_ROOT = _git_bash_root()
REPOSITORY = ntpath.normpath(ntpath.join(ntpath.dirname(ntpath.abspath(__file__)), "..", ".."))
PROJECT_KEY = re.sub(r"[:\\/]", "-", REPOSITORY)  # Claude Code's per-project folder name, e.g. C--Belka-rowgame
ALLOWED_ROOTS = (
    REPOSITORY,
    ntpath.join(TEMP, "claude"),
    ntpath.join(HOME, ".claude", "projects", PROJECT_KEY),
)
NULL_SINKS = {"/dev/null", "/dev/stdout", "/dev/stderr", "/dev/tty", "nul", "nul:", "$null"}

PUNCTUATION = "();<>|&\n"
# Punctuation inside quotes or after an escape is data, not an operator: hide it from the lexer.
PROTECT = {c: chr(0xE000 + i) for i, c in enumerate(PUNCTUATION)}
RESTORE = {ord(v): k for k, v in PROTECT.items()}

HEREDOC = re.compile(r"<<-?[ \t]*(['\"]?)([A-Za-z_][\w.-]*)\1([^\n]*)\n(?:.*?\n)?[ \t]*\2[ \t]*(?=\n|$)", re.S)
HERE_STRING = re.compile(r"@(['\"])[ \t]*\r?\n.*?\r?\n\1@", re.S)
ASSIGNMENT = re.compile(r"^([A-Za-z_]\w*)=(.*)$", re.S)
PS_ASSIGNMENT = re.compile(r"^\$(\w+)=(.*)$", re.S)
DRIVE_PATH = re.compile(r"^/(?:cygdrive/)?([A-Za-z])(?:/(.*))?$", re.S)
DOTNET_CALL = re.compile(r"\[(?:System\.)?IO\.(?:File|Directory)\]::(\w+)\(([^)]*)\)", re.I)
QUOTED = re.compile(r"'([^']*)'|\"([^\"]*)\"")
FALLBACK_REDIRECT = re.compile(r"(?<![-=<>])(?:\d|&|\*)?>>?\|?[ \t]*(?!&)(['\"]?)([^\s;|&<>()'\"]+)\1")
FALLBACK_TEE = re.compile(r"\btee\s+(?:-a\s+)?(['\"]?)([^\s;|&<>()'\"]+)\1")

BASH_PREFIXES = {"!", "then", "do", "else", "elif", "if", "while", "until", "time", "sudo", "nohup",
                 "exec", "command", "builtin", "env", "xargs"}


class State:
    """What the walk knows so far: current directory, assigned variables, violations found."""

    def __init__(self, cwd, powershell):
        self.cwd = cwd
        self.powershell = powershell
        self.variables = {}
        self.violations = []

    def key(self, name):
        return name.lower() if self.powershell else name

    def assign(self, name, value):
        self.variables[self.key(name)] = None if value is None else expand(value, self)

    def check(self, raw, via):
        resolved = resolve(raw, self)
        if resolved is not None and not is_allowed(resolved):
            self.violations.append((raw, resolved, via))


def expand(path, state):
    """Substitutes ~ and the variables the guard can know; None when one stays unknown."""
    if path == "~" or path.startswith(("~/", "~\\")):
        path = HOME + path[1:]
    unresolved = False

    def lookup(match):
        nonlocal unresolved
        name = match.group(1) or match.group(2)
        key = state.key(name)
        if key in state.variables:
            value = state.variables[key]
        elif name.upper() == "HOME":
            value = HOME
        elif name.upper() in ("TMP", "TEMP", "TMPDIR") and not state.powershell:
            value = TEMP
        elif name.upper() == "PWD":
            value = state.cwd
        elif state.powershell:
            value = None
        else:
            value = os.environ.get(name)
        if value is None:
            unresolved = True
            return match.group(0)
        return value

    if state.powershell:
        path = re.sub(r"\$\{env:(\w+)\}|\$env:(\w+)",
                      lambda m: os.environ.get(m.group(1) or m.group(2)) or m.group(0), path, flags=re.I)
    path = re.sub(r"\$\{(\w+)\}|\$(\w+)", lookup, path)
    if unresolved or "$" in path or "`" in path:
        return None
    return path


def to_windows(path, powershell, cwd):
    """Maps a shell path to an absolute Windows path; None when it cannot be known."""
    if not powershell:
        match = DRIVE_PATH.match(path)
        if match:
            path = match.group(1).upper() + ":\\" + (match.group(2) or "")
        elif path == "/tmp" or path.startswith("/tmp/"):
            path = TEMP + "\\" + path[5:]
        elif path.startswith("/") and not path.startswith("//"):
            path = GIT_ROOT + path
    path = path.replace("/", "\\")
    if re.match(r"^[A-Za-z]:(\\|$)", path) or path.startswith("\\\\"):
        pass
    elif path.startswith("\\"):
        path = (cwd or "C:")[:2] + path
    else:
        drive = re.match(r"^(\w{2,}):\\?(.*)$", path, re.S)
        if powershell and drive:
            if drive.group(1).lower() != "temp":
                return None  # registry, Env: and other providers are not files
            path = TEMP + "\\" + drive.group(2)
        elif cwd is None:
            return None
        else:
            path = ntpath.join(cwd, path)
    return ntpath.normpath(path)


def resolve(raw, state):
    path = (raw or "").strip()
    if not path or path.lower() in NULL_SINKS:
        return None
    path = expand(path, state)
    if path is None:
        return None
    return to_windows(path, state.powershell, state.cwd)


def is_allowed(path):
    path = path.rstrip("\\").lower()
    return any(path == root.lower() or path.startswith(root.lower() + "\\") for root in ALLOWED_ROOTS)


def scan(text, powershell, protect):
    """Drops comments and line continuations; with protect, hides quoted or escaped punctuation."""
    escape = "`" if powershell else "\\"
    out = []
    quote = None
    i = 0
    while i < len(text):
        c = text[i]
        if quote:
            if c == escape and quote == '"' and i + 1 < len(text):
                following = text[i + 1]
                out.append(c + (PROTECT.get(following, following) if protect else following))
                i += 2
                continue
            if c == quote:
                quote = None
                out.append(c)
            else:
                out.append(PROTECT.get(c, c) if protect else c)
            i += 1
            continue
        if c == escape and i + 1 < len(text):
            following = text[i + 1]
            if following == "\n":
                pass
            elif protect and following in PROTECT:
                out.append(PROTECT[following])
            else:
                out.append(c + following)
            i += 2
            continue
        if c in "'\"":
            quote = c
        elif c == "#" and (i == 0 or text[i - 1] in " \t\r\n;|&("):
            end = text.find("\n", i)
            if end < 0:
                break
            i = end
            continue
        out.append(c)
        i += 1
    return "".join(out)


def tokenize(text, powershell):
    lexer = shlex.shlex(text, posix=True, punctuation_chars=PUNCTUATION)
    lexer.whitespace = " \t\r"
    lexer.whitespace_split = True
    lexer.commenters = ""
    if powershell:
        lexer.escape = ""
    return list(lexer)


def is_operator(token):
    return bool(token) and all(c in PUNCTUATION for c in token)


def analyse(command, cwd, powershell):
    """Returns (raw path, resolved path, operator or command) for every write outside the allowed roots."""
    state = State(cwd, powershell)
    if powershell:
        command = HERE_STRING.sub("''", command)
    else:
        command = HEREDOC.sub(lambda m: "<<" + m.group(2) + m.group(3), command)
    plain = scan(command, powershell, protect=False)
    try:
        tokens = tokenize(scan(command, powershell, protect=True), powershell)
    except ValueError:  # unbalanced quotes: fall back to a plain pattern search
        for pattern in (FALLBACK_REDIRECT, FALLBACK_TEE):
            for match in pattern.finditer(plain):
                state.check(match.group(2), "redirect")
        return state.violations

    words = []
    i = 0
    while i < len(tokens):
        token = tokens[i]
        if is_operator(token):
            if ">" in token:
                if any(c in token for c in ";()\n"):
                    finish(words, state)
                    words = []
                if words and (words[-1].isdigit() or words[-1] == "*"):
                    words.pop()  # the file descriptor of 2> or *>
                if i + 1 < len(tokens) and not is_operator(tokens[i + 1]):
                    target = tokens[i + 1].translate(RESTORE)
                    if not (token.endswith("&") and (target.isdigit() or target == "-")):
                        state.check(target, token)
                    i += 2
                else:
                    i += 1
                continue
            if "<" in token:
                if "(" in token:
                    finish(words, state)
                    words = []
                    i += 1
                elif i + 1 < len(tokens) and not is_operator(tokens[i + 1]):
                    i += 2  # input file or here-doc delimiter: read, not written
                else:
                    i += 1
                continue
            finish(words, state)
            words = []
            i += 1
            continue
        word = token.translate(RESTORE)
        if word in ("{", "}"):
            finish(words, state)
            words = []
        else:
            words.append(word)
        i += 1
    finish(words, state)
    if powershell:
        check_dotnet_calls(plain, state)
    return state.violations


def finish(words, state):
    if words:
        (powershell_command if state.powershell else bash_command)(words, state)


def command_name(word):
    name = ntpath.basename(word.replace("/", "\\")).lower()
    return name[:-4] if name.endswith(".exe") else name


# ---------------------------------------------------------------- Bash

def operands(args, value_options=()):
    """Non-option arguments; options listed in value_options consume the next argument."""
    result = []
    only_operands = False
    skip = False
    for arg in args:
        if skip:
            skip = False
        elif only_operands or arg == "-" or not arg.startswith("-"):
            result.append(arg)
        elif arg == "--":
            only_operands = True
        elif arg in value_options:
            skip = True
    return result


def option_values(args, short=(), long=()):
    values = []
    for i, arg in enumerate(args):
        if arg in short or arg in long:
            if i + 1 < len(args):
                values.append(args[i + 1])
            continue
        for name in long:
            if arg.startswith(name + "="):
                values.append(arg[len(name) + 1:])
        for name in short:
            if arg.startswith(name) and len(arg) > len(name) and not arg.startswith("--"):
                values.append(arg[len(name):])
    return values


def bash_cd(args, state):
    targets = operands(args)
    if not targets:
        state.cwd = HOME
    elif targets[0] == "-":
        state.cwd = None
    else:
        state.cwd = resolve(targets[0], state)


def bash_popd(args, state):
    state.cwd = None


def check_operands(via, value_options=()):
    def handler(args, state):
        for target in operands(args, value_options):
            state.check(target, via)
    return handler


def copy_like(via, check_sources=False):
    value_options = ("-t", "-S", "-m", "-o", "-g", "-e", "--suffix", "--target-directory", "--mode",
                     "--owner", "--group")

    def handler(args, state):
        names = operands(args, value_options)
        targets = option_values(args, ("-t",), ("--target-directory",))
        if not targets and len(names) >= 2:
            targets = [names[-1]]
        for target in targets + (names if check_sources else []):
            state.check(target, via)
    return handler


def bash_dd(args, state):
    for arg in args:
        if arg.startswith("of="):
            state.check(arg[3:], "dd")


def bash_sed(args, state):
    if not any(a.startswith("--in-place") or re.match(r"^-[A-Za-z]*i", a) for a in args):
        return
    script_options = ("-e", "-f", "--expression", "--file")
    has_script = any(a in script_options or a.startswith(("--expression=", "--file=")) for a in args)
    files = operands(args, script_options + ("-l", "--line-length"))
    for target in files if has_script else files[1:]:
        state.check(target, "sed -i")


def downloader(short, long, via):
    def handler(args, state):
        for target in option_values(args, short, long):
            state.check(target, via)
    return handler


def nested(powershell, flags, rest_of_line):
    def handler(args, state):
        for i, arg in enumerate(args):
            if arg.lower() in flags and i + 1 < len(args):
                inner = " ".join(args[i + 1:]) if rest_of_line else args[i + 1]
                state.violations += analyse(inner, state.cwd, powershell)
                return
    return handler


BASH_HANDLERS = {
    "cd": bash_cd, "pushd": bash_cd, "popd": bash_popd,
    "tee": check_operands("tee"),
    "rm": check_operands("rm"), "rmdir": check_operands("rmdir"),
    "unlink": check_operands("unlink"), "shred": check_operands("shred"),
    "touch": check_operands("touch", ("-d", "-t", "-r", "--date", "--reference")),
    "mkdir": check_operands("mkdir", ("-m", "--mode")),
    "truncate": check_operands("truncate", ("-s", "-r", "--size", "--reference")),
    "cp": copy_like("cp"), "install": copy_like("install"), "ln": copy_like("ln"), "rsync": copy_like("rsync"),
    "mv": copy_like("mv", check_sources=True),
    "dd": bash_dd, "sed": bash_sed,
    "curl": downloader(("-o",), ("--output", "--output-dir"), "curl"),
    "wget": downloader(("-O", "-P"), ("--output-document", "--directory-prefix"), "wget"),
    "bash": nested(False, ("-c",), False), "sh": nested(False, ("-c",), False),
    "powershell": nested(True, ("-command", "-c"), True), "pwsh": nested(True, ("-command", "-c"), True),
}


def bash_command(words, state):
    i = 0
    while i < len(words):
        match = ASSIGNMENT.match(words[i])
        if match:
            state.assign(match.group(1), match.group(2))
        elif words[i] not in BASH_PREFIXES:
            break
        i += 1
    if i < len(words):
        handler = BASH_HANDLERS.get(command_name(words[i]))
        if handler:
            handler(words[i + 1:], state)


# ---------------------------------------------------------------- PowerShell

PS_VALUE_PARAMETERS = (
    "path", "literalpath", "filepath", "destination", "destinationpath", "outfile",
    "redirectstandardoutput", "redirectstandarderror", "redirectstandardinput", "encoding", "value",
    "inputobject", "filter", "include", "exclude", "itemtype", "name", "newname", "width", "stream",
    "delimiter", "credential", "uri", "method", "body", "headers", "contenttype", "argumentlist",
    "workingdirectory", "erroraction", "warningaction", "informationaction", "errorvariable",
    "warningvariable", "informationvariable", "outvariable", "outbuffer", "pipelinevariable",
    "compressionlevel",
)
PS_PARAMETER_ALIASES = {
    "lp": "literalpath", "pspath": "literalpath", "type": "itemtype", "ea": "erroraction",
    "ev": "errorvariable", "wa": "warningaction", "wv": "warningvariable", "infa": "informationaction",
    "iv": "informationvariable", "ov": "outvariable", "ob": "outbuffer", "pv": "pipelinevariable",
}
PS_TARGETS = {}  # command -> (target parameters, target positions or None for every positional)
for _name in ("out-file", "set-content", "sc", "add-content", "ac", "tee-object", "tee", "new-item", "ni",
              "mkdir", "md", "clear-content", "clc", "export-csv", "epcsv", "export-clixml",
              "rename-item", "ren", "rni"):
    PS_TARGETS[_name] = (("path", "literalpath", "filepath"), (0,))
for _name in ("remove-item", "ri", "rm", "del", "erase", "rd", "rmdir"):
    PS_TARGETS[_name] = (("path", "literalpath"), None)
for _name in ("copy-item", "copy", "cp", "cpi"):
    PS_TARGETS[_name] = (("destination",), (1,))
for _name in ("move-item", "move", "mv", "mi"):
    PS_TARGETS[_name] = (("destination", "path", "literalpath"), (0, 1))
for _name in ("expand-archive", "compress-archive"):
    PS_TARGETS[_name] = (("destinationpath",), (1,))
for _name in ("invoke-webrequest", "iwr", "invoke-restmethod", "irm", "curl", "wget"):
    PS_TARGETS[_name] = (("outfile",), ())
PS_TARGETS["start-process"] = (("redirectstandardoutput", "redirectstandarderror"), ())
PS_LOCATION = {"set-location", "sl", "cd", "chdir", "push-location", "pushd"}


def ps_parameter(name, targets):
    name = PS_PARAMETER_ALIASES.get(name, name)
    if name in PS_VALUE_PARAMETERS:
        return name
    candidates = [p for p in PS_VALUE_PARAMETERS if p.startswith(name)]
    preferred = [p for p in candidates if p in targets]
    return (preferred or candidates or [None])[0]


def ps_arguments(args, targets):
    named, positional = {}, []
    i = 0
    while i < len(args):
        arg = args[i]
        if arg.startswith("-") and len(arg) > 1 and not arg[1].isdigit():
            name, colon, value = arg[1:].partition(":")
            parameter = ps_parameter(name.lower(), targets)
            if colon:
                if parameter:
                    named.setdefault(parameter, []).append(value)
            elif parameter:  # a switch takes no value
                if i + 1 < len(args):
                    named.setdefault(parameter, []).append(args[i + 1])
                i += 1
            i += 1
            continue
        positional.append(arg)
        i += 1
    return named, positional


def powershell_command(words, state):
    match = PS_ASSIGNMENT.match(words[0])
    if len(words) >= 2 and words[0].startswith("$") and words[1] in ("=", "+="):
        name, rest = words[0][1:], words[2:]
    elif match:
        name, rest = match.group(1), [match.group(2)] + words[1:]
    else:
        name, rest = None, None
    if name is not None:
        if len(rest) == 1 and words[1:2] != ["+="]:
            state.assign(name, rest[0])
        else:
            state.assign(name, None)
            if rest:
                powershell_command(rest, state)
        return

    command = command_name(words[0])
    args = words[1:]
    if command in PS_LOCATION:
        named, positional = ps_arguments(args, ("path", "literalpath"))
        target = (named.get("path") or named.get("literalpath") or positional or [None])[0]
        if target is not None:
            state.cwd = resolve(target, state)
        return
    if command in ("pop-location", "popd"):
        state.cwd = None
        return
    if command in ("bash", "sh"):
        nested(False, ("-c",), False)(args, state)
        return
    if command in ("powershell", "pwsh"):
        nested(True, ("-command", "-c"), True)(args, state)
        return
    spec = PS_TARGETS.get(command)
    if not spec:
        return
    parameters, positions = spec
    named, positional = ps_arguments(args, parameters)
    targets = [value for parameter in parameters for value in named.get(parameter, [])]
    targets += positional if positions is None else [positional[i] for i in positions if i < len(positional)]
    for target in targets:
        state.check(target, words[0])


def check_dotnet_calls(text, state):
    for call in DOTNET_CALL.finditer(text):
        method = call.group(1).lower()
        if method.startswith(("write", "append", "create", "delete")):
            count = 1
        elif method.startswith(("move", "copy", "replace")):
            count = 2
        else:
            continue
        for literal in list(QUOTED.finditer(call.group(2)))[:count]:
            path = literal.group(1) if literal.group(1) is not None else literal.group(2)
            state.check(path, "[IO." + method + "]")


# ---------------------------------------------------------------- hook entry point

def reason(violations):
    lines = []
    for raw, resolved, via in violations:
        line = f"  `{raw}` ({via}) -> {resolved}"
        if line not in lines:
            lines.append(line)
    return ("Filesystem guard (.claude/hooks/guard_writes.py) blocked this command: it writes, "
            "moves or deletes outside the repository and the session scratchpad.\n" + "\n".join(lines[:5]) +
            f"\nIn Git Bash `/` is {GIT_ROOT} and `/tmp` is the user Temp folder. Use a full path inside "
            f"{REPOSITORY} or your scratchpad. Do not route around this guard; if the "
            "user really wants that location, report it and let them run the command.")


def main():
    if "--self-test" in sys.argv:
        return self_test()
    try:
        data = json.loads(sys.stdin.buffer.read().decode("utf-8-sig") or "{}")  # -sig: PowerShell pipes add a BOM
        tool = data.get("tool_name")
        command = (data.get("tool_input") or {}).get("command") or ""
        if tool not in ("Bash", "PowerShell") or not command.strip():
            return 0
        cwd = to_windows(data["cwd"], False, None) if data.get("cwd") else None
        violations = analyse(command, cwd, tool == "PowerShell")
    except Exception as error:  # fail open: a bug in the guard must not stop the shell
        print(f"guard_writes: skipped after {error!r}", file=sys.stderr)
        return 0
    if violations:
        print(json.dumps({"hookSpecificOutput": {
            "hookEventName": "PreToolUse",
            "permissionDecision": "deny",
            "permissionDecisionReason": reason(violations),
        }}))
    return 0


def _posix(path):
    return "/" + path[0].lower() + path[2:].replace("\\", "/")


def self_test():
    scratch = ntpath.join(TEMP, "claude", "0123abcd", "session", "scratchpad")
    scratch_posix = _posix(scratch)
    repo = _posix(REPOSITORY)
    home = _posix(HOME)
    out = "/c/OutsideRoot"            # any folder outside the allowed roots
    out_win = "C:\\OutsideRoot"
    cases = [  # (tool, cwd, command, blocked)
        ("Bash", scratch, "cat part1.md part2.md > /tmp_concat.md 2>/dev/null", True),
        ("Bash", REPOSITORY, "ls 2>/dev/null | head", False),
        ("Bash", REPOSITORY, "echo x > /tmp/x.txt", True),
        ("Bash", REPOSITORY, "echo x > ~/x.txt", True),
        ("Bash", REPOSITORY, f'python s.py > "{scratch_posix}/out.txt" 2>&1', False),
        ("Bash", REPOSITORY, "git log --oneline > ai/tmp/notes.txt", False),
        ("Bash", REPOSITORY, "echo x > ../outside.txt", True),
        ("Bash", REPOSITORY, f"cd {out} && echo x > y.txt", True),
        ("Bash", REPOSITORY, f"cp a.txt {home}/Desktop/", True),
        ("Bash", REPOSITORY, f"cp {home}/AppData/LocalLow/x/TestResults.xml ai/tmp/r.xml", False),
        ("Bash", REPOSITORY, f"rm -rf {home}/Documents/x", True),
        ("Bash", REPOSITORY, f'grep -n ">" {home}/AppData/LocalLow/x/TestResults.xml', False),
        ("Bash", REPOSITORY, f"S={out}; echo x > $S/y", True),
        ("Bash", REPOSITORY, f'S={repo}/ai/tmp; echo x > "$S/y"', False),
        ("Bash", REPOSITORY, "python - <<'EOF'\nprint(1 > 0)\nopen('/x', 'w')\nEOF", False),
        ("Bash", REPOSITORY, f"python - <<'EOF' > {out}/out.txt\nprint(1)\nEOF", True),
        ("Bash", REPOSITORY, f"cat a | tee {out}/log.txt", True),
        ("Bash", REPOSITORY, f"sed -i 's/a/b/' {out}/profile", True),
        ("Bash", REPOSITORY, f"sed -n '1,5p' {out}/profile", False),
        ("Bash", REPOSITORY, "echo hi # > /c/x.txt\nls", False),
        ("Bash", REPOSITORY, f"echo hi # comment\nrm {out}/x", True),
        ("Bash", REPOSITORY, f'powershell -Command "Set-Content -Path {out_win}\\x.txt -Value 1"', True),
        ("Bash", REPOSITORY, 'find . -name "*.meta" -exec rm {} \\;', False),
        ("Bash", REPOSITORY, "echo x >> /dev/stderr", False),
        ("Bash", REPOSITORY, "git commit -m \"$(cat <<'EOF'\nfeat: a > /c/b\nEOF\n)\"", False),
        ("Bash", REPOSITORY, f"echo \"it's\" > {out}/x", True),
        ("Bash", REPOSITORY, f"echo don't > {out}/x", True),
        ("Bash", REPOSITORY, f"mkdir -p {repo}/sortgame/Assets/_Project", False),
        ("Bash", REPOSITORY, f"mv {home}/Downloads/a.txt ./a.txt", True),
        ("Bash", REPOSITORY, f"echo x > {home}/.claude/projects/{PROJECT_KEY}/memory/x.md", False),
        ("Bash", REPOSITORY, f"echo x > {home}/.claude/projects/C--SomeOtherProject/memory/x.md", True),
        ("Bash", REPOSITORY, f"cd {scratch_posix}; cat a b > c.md", False),
        ("Bash", REPOSITORY, "echo x > $UNKNOWN_VARIABLE/y", False),
        ("PowerShell", REPOSITORY, "Get-Process Unity -ErrorAction SilentlyContinue", False),
        ("PowerShell", REPOSITORY, f'"x" | Out-File {out_win}\\x.txt', True),
        ("PowerShell", REPOSITORY, 'Set-Content -Path "$env:LOCALAPPDATA\\Temp\\x.txt" -Value 1 -Encoding utf8', True),
        ("PowerShell", REPOSITORY, "Set-Content -Path ai\\tmp\\x.txt -Value 1", False),
        ("PowerShell", REPOSITORY, "git commit -m @'\nmsg > /c/x\n'@", False),
        ("PowerShell", REPOSITORY, f"Remove-Item -Recurse -Force {HOME}\\Desktop\\x", True),
        ("PowerShell", REPOSITORY, f"Copy-Item a.txt -Destination {HOME}\\Downloads", True),
        ("PowerShell", REPOSITORY, f"[IO.File]::WriteAllText('{out_win}\\x.txt', 'a')", True),
        ("PowerShell", REPOSITORY, f"New-Item -Type Directory {out_win}\\x", True),
        ("PowerShell", REPOSITORY, f"$p = '{out_win}\\x.txt'; Set-Content $p 1", True),
        ("PowerShell", REPOSITORY, "Get-ChildItem 2>$null | Out-Null", False),
    ]
    failures = 0
    for tool, cwd, command, blocked in cases:
        violations = analyse(command, cwd, tool == "PowerShell")
        if bool(violations) != blocked:
            failures += 1
            print(f"FAIL [{tool}] expected {'block' if blocked else 'allow'}: {command!r} -> {violations}")
    print(f"{len(cases) - failures}/{len(cases)} cases pass")
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
