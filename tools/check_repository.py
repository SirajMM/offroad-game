#!/usr/bin/env python3
"""Checks the repository without Unity: .meta files, links in documents, and files that must not be here.

Run from anywhere:  python3 tools/check_repository.py
"""
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FORBIDDEN = re.compile(
    r"(\.(keystore|jks|p12|pem|apk|aab|unitypackage)|(^|/)(keystore\.properties|\.env|settings\.local\.json))$"
    r"|^(Library|Temp|Logs|UserSettings|Build)/", re.I)
SECRET = re.compile(r"-----BEGIN [A-Z ]*PRIVATE KEY-----|\bgh[pousr]_[A-Za-z0-9]{30,}|\bAIza[0-9A-Za-z_-]{35}|\bAKIA[0-9A-Z]{16}\b")
MAX_MB = 10
problems = []


def report(path, text):
    problems.append(f"{path}: {text}")


def tracked():
    out = subprocess.run(["git", "ls-files", "-co", "--exclude-standard", "-z"], cwd=ROOT, check=True, capture_output=True).stdout
    return [f for f in out.decode().split("\0") if f and os.path.lexists(os.path.join(ROOT, f))]


def read(path):
    with open(os.path.join(ROOT, path), encoding="utf-8", errors="replace") as f:
        return f.read()


def check_files(files):
    for f in files:
        if FORBIDDEN.search(f):
            report(f, "must not be in the repository")
        if os.path.islink(os.path.join(ROOT, f)):
            report(f, "links are not allowed")
        elif os.path.getsize(os.path.join(ROOT, f)) > MAX_MB * 1024 * 1024:
            report(f, f"larger than {MAX_MB} MB; agree on Git LFS first")
        elif SECRET.search(read(f)):
            report(f, "looks like it holds a key or token")


def check_meta(files):
    assets = {f for f in files if f.startswith("Assets/")}
    wanted = {f for f in assets if not f.endswith(".meta")}
    for f in list(wanted):
        folder = os.path.dirname(f)
        while folder != "Assets":
            wanted.add(folder)
            folder = os.path.dirname(folder)
    for f in sorted(wanted):
        if f + ".meta" not in assets:
            report(f, "has no .meta file; add it from Unity")
    ids = {}
    for f in sorted(assets):
        if not f.endswith(".meta"):
            continue
        if f[:-5] not in wanted:
            report(f, "belongs to nothing")
        found = re.search(r"^guid: ([0-9a-f]{32})$", read(f), re.M)
        if not found:
            report(f, "has no id")
        elif found[1] in ids:
            report(f, f"has the same id as {ids[found[1]]}")
        else:
            ids[found[1]] = f


def anchors(path):
    text = re.sub(r"```.*?```", "", read(path), flags=re.S)
    return {re.sub(r"[^\w -]", "", h.lower()).replace(" ", "-") for h in re.findall(r"^#+ (.+?)\s*$", text, re.M)}


def check_links(files):
    for f in files:
        if not f.endswith(".md"):
            continue
        for link in re.findall(r"\]\(([^)\s]+)\)", re.sub(r"```.*?```", "", read(f), flags=re.S)):
            if re.match(r"[a-z]+:", link):
                continue
            path, _, anchor = link.partition("#")
            target = os.path.normpath(os.path.join(os.path.dirname(f), path)) if path else f
            if not os.path.exists(os.path.join(ROOT, target)):
                report(f, f"broken link {link}")
            elif anchor and target.endswith(".md") and anchor not in anchors(target):
                report(f, f"no such heading {link}")


def main():
    files = tracked()
    check_files(files)
    check_meta(files)
    check_links(files)
    for p in problems:
        print("FAIL ", p)
    print(f"{len(files)} files checked, {len(problems)} problems")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
