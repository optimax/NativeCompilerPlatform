# snapshot-diff.py OLD NEW TITLE OUT - what changed between two harnesses' snapshots (a list of { file, ... } per corpus file),
# as Markdown: the files whose entries differ, field by field, with the first differences of each list. For a rehearsal of another
# Roslyn (TO-DO "Self-Hosting: A Roslyn Upgrade Rehearsal (M14)"; run-parser-audit.sh): 5.9.0's snapshots, then this revision's.
import json
import sys

NL = chr(10)


def load(path):
    with open(path, encoding="utf-8") as f:
        return {entry["file"]: entry for entry in json.load(f)}


def shown(value):
    text = json.dumps(value, ensure_ascii=True)
    return text if len(text) <= 160 else text[:157] + "..."


def differences(old, new):
    """The first differences of two values: lists element by element, anything else whole."""
    if isinstance(old, list) and isinstance(new, list):
        found = []
        for i in range(max(len(old), len(new))):
            a = old[i] if i < len(old) else None
            b = new[i] if i < len(new) else None
            if a != b:
                found.append((i, a, b))
            if len(found) == 3:
                break
        return found
    return [(None, old, new)]


def main():
    old_path, new_path, title, out = sys.argv[1:5]
    old, new = load(old_path), load(new_path)
    files = sorted(set(old) | set(new))
    changed = [f for f in files if old.get(f) != new.get(f)]
    lines = ["# What changed: " + title, "",
             f"{len(files)} corpus files; {len(files) - len(changed)} identical, {len(changed)} changed.", ""]
    for f in changed:
        a, b = old.get(f), new.get(f)
        lines.append(f"## {f}")
        lines.append("")
        if a is None or b is None:
            lines.append("- only in " + ("the new snapshot" if a is None else "the old snapshot"))
            lines.append("")
            continue
        for key in sorted(set(a) | set(b)):
            if key == "file" or a.get(key) == b.get(key):
                continue
            va, vb = a.get(key), b.get(key)
            sizes = f" ({len(va)} then {len(vb)})" if isinstance(va, list) and isinstance(vb, list) else ""
            lines.append(f"- `{key}` differs{sizes}:")
            for index, x, y in differences(va, vb):
                where = f"[{index}] " if index is not None else ""
                lines.append(f"  - {where}{shown(x)} -> {shown(y)}")
        lines.append("")
    with open(out, "w", encoding="utf-8", newline="") as f:
        f.write(NL.join(lines) + NL)
    print(f"{title}: {len(files) - len(changed)} of {len(files)} identical, {len(changed)} changed -> {out}")


main()
