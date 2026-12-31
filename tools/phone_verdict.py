#!/usr/bin/env python3
"""Holds a recorded drive on a phone against the limits of docs/performance.md#targets. Needs no phone and changes nothing.

    tools/phone_verdict.py <drive>.log [<drive>.watch] [--class flagship|mid|entry]

The .log holds the lines "DRIVECHECK meter minute ...", the .watch what tools/phone-watch.sh wrote beside it (heat, battery, memory).
Every limit gets one of three answers: ok, NOT, or "not measured" with the reason. Not measured is never a pass.
Ends with 0 when all was measured and kept, 1 when a limit was broken, 2 when none was broken but something was not measured.
"""
import re
import sys

# The table in docs/performance.md, in its order. When it changes there, it changes here: the test compares the two.
LIMITS = {
    #            fps  GPU  main  step  worst  Android  growth  heat  slower
    "flagship": (60, 13.0, 10.0, 1.2, 50.0, 1400, 30, 1, 10),
    "mid":      (30, 26.0, 20.0, 2.5, 66.0, 1000, 30, 1, 10),
    "entry":    (30, 26.0, 22.0, 3.0, 66.0, 800, 30, 1, 10),
}
LONG = 20  # minutes: what heat, growth and slowing down are judged after


def minutes(log):
    """What the game said about each full minute."""
    rows = {}
    for line in log.splitlines():
        head = re.search(r"DRIVECHECK meter minute (\d+)(, physics|, memory)?: ", line)
        if not head:
            continue
        row = rows.setdefault(int(head.group(1)), {})

        def take(name, pattern):
            found = re.search(pattern, line)
            if found:
                row[name] = float(found.group(1))

        if head.group(2) == ", physics":
            take("step", r"a step ms: mean ([0-9.]+)")
        elif not head.group(2):
            take("seconds", r": (\d+) s, ")
            take("fps", r"([0-9.]+) frames a second")
            take("worst", r"frame ms: .*?worst ([0-9.]+)")
            take("main", r"main thread ms: mean ([0-9.]+)")
            take("gpu", r"GPU ms: mean ([0-9.]+)")
            span = re.search(r" from (\d+) to (\d+)", line)
            if span:
                row["from"], row["to"] = int(span.group(1)) / 1000, int(span.group(2)) / 1000
    return [rows[n] for n in sorted(rows) if rows[n].get("seconds", 0) >= 55 and "fps" in rows[n]]


def looks(watch):
    """Time, thermal status, plugged in, memory in MB as Android counts it; None for what the phone did not say."""
    rows = []
    for line in watch.splitlines():
        part = line.split()
        if len(part) == 8 and part[0] == "h":
            number = [None if p == "-" else float(p) for p in part[1:]]
            rows.append((number[0], number[1], number[5], number[6]))
    return rows


def mean(values):
    return sum(values) / len(values)


def judge(log, watch, kind):
    """Rows of (what, limit, found, answer), answer True, False or None."""
    fps, gpu, main, step, worst, android, growth, heat, slower = LIMITS[kind]
    drive, seen = minutes(log), looks(watch)
    rows = []

    def add(what, limit, found, good):
        rows.append((what, limit, found, good))

    def average(what, key, limit):
        values = [m[key] for m in drive if key in m]
        if not drive or len(values) < len(drive):
            add(what, f"{limit:g} ms", "the phone or the build did not say", None)
        else:
            add(what, f"{limit:g} ms", f"{mean(values):.2f}, by the minute up to {max(values):.2f}", mean(values) <= limit)

    if drive:
        low = min(m["fps"] for m in drive)
        add("Frame rate in every minute", f"{fps}", f"lowest {low:.1f}, {sum(round(m['fps']) < fps for m in drive)} of {len(drive)} minutes below", round(low) >= fps)
    else:
        add("Frame rate in every minute", f"{fps}", "no full minute in the log", None)
    average("Graphics chip, average", "gpu", gpu)
    average("Main thread, average", "main", main)
    average("One physics step, average", "step", step)
    values = [m["worst"] for m in drive if "worst" in m]
    add("Worst frame while driving", f"{worst:g} ms", f"{max(values):.1f}" if values else "not in the log", max(values) <= worst if values else None)

    if drive and "from" in drive[0] and "to" in drive[-1]:
        seen = [s for s in seen if drive[0]["from"] <= s[0] <= drive[-1]["to"]]
    memory = [(s[0], s[3]) for s in seen if s[3] is not None]
    add("Memory as Android counts it", f"{android} MB", f"at most {max(m for _, m in memory):.0f}" if memory else "nothing was watched", max(m for _, m in memory) <= android if memory else None)

    whole = len(drive) >= LONG and len(seen) > 1 and seen[-1][0] - seen[0][0] >= (LONG - 1) * 60
    short = f"needs {LONG} minutes that were watched, this has {len(drive)}"
    begin = seen[0][0] if seen else 0
    early = [m for t, m in memory if 4 * 60 <= t - begin < 6 * 60]
    late = [m for t, m in memory if (LONG - 2) * 60 <= t - begin <= LONG * 60]
    if whole and early and late:
        add("Memory from the 5th to the 20th minute", f"{growth} MB more", f"{mean(late) - mean(early):+.0f}", mean(late) - mean(early) <= growth)
    else:
        add("Memory from the 5th to the 20th minute", f"{growth} MB more", short, None)
    status = [s[1] for s in seen if s[1] is not None]
    cable = [s[2] for s in seen if s[2] is not None]
    if status and max(status) > heat:
        add("Heat, unplugged", f"status {heat}", f"status {max(status):.0f}", False)
    elif not whole or not status:
        add("Heat, unplugged", f"status {heat}", short, None)
    elif not cable or mean(cable) > 0.3:
        add("Heat, unplugged", f"status {heat}", "it was at the cable", None)
    else:
        add("Heat, unplugged", f"status {heat}", f"status {max(status):.0f}", True)
    if len(drive) >= LONG:
        lost = 100 * (1 - mean([m["fps"] for m in drive[-5:]]) / mean([m["fps"] for m in drive[:5]]))
        add("Last five minutes against the first", f"{slower} % slower", f"{lost:.1f} %", lost <= slower)
    else:
        add("Last five minutes against the first", f"{slower} % slower", f"needs {LONG} minutes, this has {len(drive)}", None)
    return rows


def main(words):
    kind = "flagship"
    if "--class" in words:
        at = words.index("--class")
        kind = words[at + 1] if at + 1 < len(words) else ""
        words = words[:at] + words[at + 2:]
    if kind not in LIMITS or not 1 <= len(words) <= 2:
        print(__doc__)
        return 3
    texts = [open(w, encoding="utf-8", errors="replace").read() for w in words]
    rows = judge(texts[0], texts[1] if len(texts) > 1 else "", kind)
    if re.search(r"DRIVECHECK FAIL|THE PHONE IS GONE", texts[0]):
        rows.append(("The drive itself", "no fault", "the log says that something failed", False))
    elif "DRIVECHECK PASSED" not in texts[0]:
        rows.append(("The drive itself", "to its end", "the log does not say that it ended", None))
    print(f"Limits for: {kind}")
    for what, limit, found, good in rows:
        print(f"  {'ok ' if good else 'NOT' if good is False else ' - '}  {what:40} at the limit {limit:14} {found}")
    broken, open_ = sum(r[3] is False for r in rows), sum(r[3] is None for r in rows)
    print(f"{len(rows) - broken - open_} kept, {broken} broken, {open_} not measured")
    return 1 if broken else 2 if open_ else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
