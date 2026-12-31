#!/usr/bin/env python3
"""Tests tools/phone_verdict.py with made-up drives, and its limits against the table in docs/performance.md. A second, no phone."""
import os
import re

import phone_verdict as v

START = 1_000_000


def drive(count=20, fps=60.0, gpu=12.0, worst=33.3, step=0.9, slow_end=None, span=True):
    lines = []
    for n in range(1, count + 1):
        rate = slow_end if slow_end and n > count - 5 else fps
        at = f" | from {(START + (n - 1) * 60) * 1000} to {(START + n * 60) * 1000}" if span else ""
        lines.append(f"x DRIVECHECK meter minute {n}: 60 s, {rate} frames a second, scale 1.00 | frame ms: mean 16.7, median 16.7, 95 % 16.7, worst {worst}, "
                     f"99 % 16.7, late 0.00 % | main thread ms: mean 9.0, median 9.0, 95 % 9.9, worst 21.0" + (f" | GPU ms: mean {gpu}, median 13.4" if gpu else "") + at)
        lines.append(f"x DRIVECHECK meter minute {n}, physics: a step ms: mean {step}, median 1, 95 % 1.3, worst 5.7 | a frame ms: mean 1.57")
    return "\n".join(lines + ["x DRIVECHECK PASSED"])


def watch(minutes=20, status=0, cable=0, first=900, last=910):
    n = minutes * 12
    return "\n".join(f"h {START + i * 5} {status} 38.0 80 33.0 {cable} {first + (last - first) * i // n}" for i in range(n + 1))


def answers(log, seen="", kind="flagship"):
    return {what: good for what, _, _, good in v.judge(log, seen, kind)}


def check(name, good):
    print(f"{'pass' if good else 'FAIL'} {name}")
    return good


HEAT, GROWTH, MEMORY, FPS, LAST = "Heat, unplugged", "Memory from the 5th to the 20th minute", "Memory as Android counts it", "Frame rate in every minute", "Last five minutes against the first"
table = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "performance.md"), encoding="utf-8").read()


def row(name):
    cells = re.search(r"^\| " + re.escape(name) + r"[^|]*\|(.+)\|$", table, re.M).group(1).split("|")
    return [float(re.search(r"[0-9][0-9.,]*", c).group(0).replace(",", "")) for c in cells]


names = ["Frame rate", "Graphics chip, average", "Main thread, average", "Of it one physics step", "Worst frame while driving", "Memory as Android counts it",
         "Growth from the 5th", "Heat after 20 minutes, unplugged", "Last five minutes against the first"]
good = answers(drive(), watch())
results = [
    check("a good drive keeps every limit", all(good.values()) and len(good) == 9),
    check("the limits are those of docs/performance.md", all(list(map(float, column)) == row(name) for name, column in zip(names, zip(*v.LIMITS.values())))),
    check("59.4 frames in one kind of minute is broken, 59.6 is 60", answers(drive(fps=59.4), watch())[FPS] is False and answers(drive(fps=59.6), watch())[FPS] is True),
    check("one slow end is seen", answers(drive(slow_end=50.0), watch())[LAST] is False),
    check("a dear picture and a long frame are broken", answers(drive(gpu=13.1, worst=66.7), watch())["Graphics chip, average"] is False and answers(drive(worst=66.7), watch())["Worst frame while driving"] is False),
    check("a phone that does not tell the time of its chip is not a pass", answers(drive(gpu=None), watch())["Graphics chip, average"] is None),
    check("memory that grows by 60 MB is broken", answers(drive(), watch(last=980))[GROWTH] is False),
    check("too much memory is broken", answers(drive(), watch(first=1450, last=1450))[MEMORY] is False),
    check("status 2 is broken, also at the cable and in a short drive", answers(drive(), watch(status=2, cable=1))[HEAT] is False and answers(drive(5), watch(5, status=2))[HEAT] is False),
    check("a cool drive at the cable is not measured", answers(drive(), watch(cable=1))[HEAT] is None),
    check("a short drive says nothing about heat, growth and the end", all(answers(drive(5), watch(5))[k] is None for k in (HEAT, GROWTH, LAST))),
    check("without the watching nothing is said about heat and memory", all(answers(drive())[k] is None for k in (HEAT, GROWTH, MEMORY))),
    check("an empty log passes nothing", not any(answers("").values())),
]
print("All passed" if all(results) else "FAILED")
raise SystemExit(0 if all(results) else 1)
