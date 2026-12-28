"""The feature and approval inventory (Plan WS-A, task 1).

Reads the decision records (Documents/decisions/NC-*.md), their index (Documents/decisions/README.md), the Plan's
decision register (§2), the language compatibility matrix (Documents/conformance/language-compatibility-matrix.md)
and the decisions' change log (Documents/decisions/CHANGELOG.md), checks that they agree, and writes
Documents/decisions/inventory.json, the machine-readable inventory.

    python tools/DecisionInventory/decision_inventory.py           # check, then write inventory.json
    python tools/DecisionInventory/decision_inventory.py --check   # check, and that inventory.json is current

Exit code 0 when everything agrees, 1 otherwise; each problem is printed.
"""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOCS = ROOT / "Documents"
DECISIONS = DOCS / "decisions"
PLAN = DOCS / "NativeCSharp-Comprehensive-Implementation-Plan.md"
MATRIX = DOCS / "conformance" / "language-compatibility-matrix.md"
CHANGELOG = DECISIONS / "CHANGELOG.md"
INVENTORY = DECISIONS / "inventory.json"

# The status vocabulary of the Plan's opening note (Documents/decisions/README.md, Status Vocabulary), most specific
# first. Binding: Approved, Approved amended, and Agreed architectural direction (binding as a direction).
STATUS_CLASSES = [
    ("approved-amended", r"\bApproved, amended\b"),
    ("approved", r"\bApproved\b(?!, amended)"),
    ("direction", r"\bAgreed architectural direction\b"),
    ("proposed", r"\bProposed\b"),
    ("open", r"\bOpen\b"),
    ("deferred", r"\bDeferred\b"),
    ("validation-gate", r"\bValidation gate\b"),
    ("rejected", r"\bRejected/superseded\b"),
]
BINDING = {"approved-amended", "approved", "direction"}
# The values of the compatibility matrix's stage columns (its section "Columns").
STAGE_VALUE = re.compile(r"^(not started|partial|done)(\b.*)?$")

problems = []


def problem(message):
    problems.append(message)


def status_classes(text):
    """The status classes a status text names; quoted text ("It makes NC-002 "Approved, amended"") is not a status."""
    text = re.sub(r'"[^"]*"', "", text)
    return sorted({name for name, pattern in STATUS_CLASSES if re.search(pattern, text)})


def binding(classes):
    held = [c in BINDING for c in classes]
    return "yes" if held and all(held) else "no" if not any(held) else "partly"


def table_rows(lines, start):
    """The rows of the Markdown table that begins at or after line `start`, as lists of cells."""
    rows, i = [], start
    while i < len(lines) and not lines[i].startswith("|"):
        i += 1
    while i < len(lines) and lines[i].startswith("|"):
        cells = [c.strip() for c in lines[i].strip().strip("|").split("|")]
        if not set("".join(cells)) <= set("-: "):
            rows.append(cells)
        i += 1
    return rows[1:]   # without the header


def section_line(lines, heading):
    for i, line in enumerate(lines):
        if line.strip() == heading:
            return i
    problem(f"heading not found: {heading}")
    return len(lines)


def record_id(text):
    """NC-001, NC-003.1 or NC-007 from a record title or register cell; amendments keep their own ID."""
    m = re.match(r"(NC-\d{3}(?:\.1(?!\d))?)( amendment)?", text)
    return (m.group(1) + (m.group(2) or "")) if m else None


def read_records():
    records = {}
    for path in sorted(DECISIONS.glob("NC-*.md")):
        text = path.read_text(encoding="utf-8")
        title = re.search(r"^# (.+?) — (.+)$", text, re.M)
        status = re.search(r"^\*\*Status:\*\* (.+?)\s*$", text, re.M)
        if not title or not status:
            problem(f"{path.name}: no title line or no Status line")
            continue
        rid = record_id(title.group(1))
        records[rid] = {
            "id": rid,
            "title": title.group(2),
            "file": f"Documents/decisions/{path.name}",
            "recordStatus": status.group(1),
            "statusClasses": status_classes(status.group(1)),
            "amendedBy": relation(text, r"Amended by[^*]*"),
            "amends": relation(text, r"Amends"),
        }
    # Relations by record ID; an amendment and the record it amends must name each other.
    by_file = {Path(r["file"]).name: rid for rid, r in records.items()}
    for rid, r in records.items():
        for key in ("amendedBy", "amends"):
            if r[key] and r[key] not in by_file:
                problem(f"{rid}: {key} names {r[key]}, which is not a record")
            r[key] = by_file.get(r[key])
    for rid, r in records.items():
        if r["amendedBy"] and records[r["amendedBy"]]["amends"] != rid:
            problem(f"{rid}: amended by {r['amendedBy']}, which does not say it amends {rid}")
    return records


def relation(text, label):
    """The record that a header field names (its first link), or None when the field is absent or says none."""
    field = re.search(r"^\*\*" + label + r":\*\*\s*(.*)$", text, re.M)
    if not field or field.group(1).lower().startswith("none"):
        return None
    link = re.search(r"\]\((NC-[^)]+\.md)\)", field.group(1))
    return link.group(1) if link else None


def check_index(records):
    lines = (DECISIONS / "README.md").read_text(encoding="utf-8").splitlines()
    seen = set()
    for cells in table_rows(lines, section_line(lines, "## Records")):
        _, title, status, file_cell, sections = cells[:5]
        file = re.search(r"\]\(([^)]+)\)", file_cell)
        match = next((r for r in records.values() if file and r["file"].endswith("/" + file.group(1))), None)
        if not match:
            problem(f"README.md: the row {cells[0]} names no record file")
            continue
        seen.add(match["id"])
        match["indexTitle"], match["status"] = title, status
        match["planSections"] = [s.strip() for s in sections.split(",")]
        if status_classes(status) != match["statusClasses"]:
            problem(f"{match['id']}: the index says {status_classes(status)}, the record {match['statusClasses']}")
    for rid in records.keys() - seen:
        problem(f"{rid}: not in Documents/decisions/README.md")


def check_register(records):
    lines = PLAN.read_text(encoding="utf-8").splitlines()
    by_record = {}
    for spec, status, _ in table_rows(lines, section_line(lines, "## 2. Decision register and approval status")):
        spec = spec.strip("*")
        rid = record_id(spec)
        if not rid:
            continue   # the C11 runtime prototype: a proof of concept, not a decision
        if rid not in records:
            rid = rid.split(".")[0]   # NC-008.1, NC-009.1–.10: sub-decisions of one record (NC-003.1 is a record)
        if rid not in records:
            problem(f"Plan §2: {spec} has no decision record")
            continue
        by_record.setdefault(rid, set()).update(status_classes(status.strip("*")))
    for rid, record in records.items():
        if "amendment" in rid:
            continue   # amendments appear in the register through the rows they amend
        if rid not in by_record:
            problem(f"{rid}: not in the Plan's register (§2)")
        elif sorted(by_record[rid]) != record["statusClasses"]:
            problem(f"{rid}: the Plan's register says {sorted(by_record[rid])}, the record {record['statusClasses']}")


def read_matrix():
    lines = MATRIX.read_text(encoding="utf-8").splitlines()
    features = []
    for heading in ("## C# Feature Areas", "## Native C# Extensions"):
        for cells in table_rows(lines, section_line(lines, heading)):
            if len(cells) != 7:
                problem(f"matrix: the row {cells[0]} does not have 7 cells")
                continue
            feature, source, *stages = cells
            for column, value in zip(("parsed", "bound", "lowered", "executable", "conformant"), stages):
                if not STAGE_VALUE.match(value):
                    problem(f"matrix: {feature}, {column}: '{value}' is not 'not started', 'partial…' or 'done…'")
            features.append({"table": heading[3:], "feature": feature, "source": source,
                             **dict(zip(("parsed", "bound", "lowered", "executable", "conformant"), stages))})
    return features


def read_changelog(records):
    text = CHANGELOG.read_text(encoding="utf-8")
    changes = []
    for m in re.finditer(r"^## (\d{4}-\d{2}-\d{2})\s*$(.*?)(?=^## |\Z)", text, re.M | re.S):
        for item in re.findall(r"^- (.+?)(?=^- |\Z)", m.group(2), re.M | re.S):
            changes.append({"date": m.group(1), "change": " ".join(item.split())})
    dates = [c["date"] for c in changes]
    if dates != sorted(dates, reverse=True):
        problem("CHANGELOG.md: the dates are not newest first")
    for rid in records:
        if not any(re.search(re.escape(rid) + r"(?![\d.])", c["change"]) for c in changes):
            problem(f"{rid}: no entry in CHANGELOG.md")
    return changes


def check_links():
    for path in sorted(DOCS.rglob("*.md")):
        for target in re.findall(r"\]\(([^)#\s]+)(?:#[^)]*)?\)", path.read_text(encoding="utf-8")):
            if re.match(r"[a-z]+:", target):
                continue   # a URL
            if not (path.parent / target).exists():
                problem(f"{path.relative_to(ROOT).as_posix()}: the link {target} does not resolve")


def main():
    records = read_records()
    check_index(records)
    check_register(records)
    features = read_matrix()
    changes = read_changelog(records)
    check_links()
    decisions = [{
        "id": r["id"], "title": r.get("indexTitle", r["title"]), "file": r["file"],
        "status": r.get("status", r["recordStatus"]), "statusClasses": r["statusClasses"],
        "binding": binding(r["statusClasses"]), "planSections": r.get("planSections", []),
        "amends": r["amends"], "amendedBy": r["amendedBy"],
    } for r in sorted(records.values(), key=lambda r: r["file"])]
    inventory = json.dumps({
        "generatedBy": "tools/DecisionInventory/decision_inventory.py",
        "decisions": decisions, "features": features, "changes": changes,
    }, indent=2, ensure_ascii=False) + "\n"

    if "--check" in sys.argv[1:]:
        if not INVENTORY.exists() or INVENTORY.read_text(encoding="utf-8") != inventory:
            problem("Documents/decisions/inventory.json is not current: run the tool without --check")
    elif not problems:
        INVENTORY.write_text(inventory, encoding="utf-8", newline="\n")

    for p in problems:
        print("PROBLEM:", p)
    if problems:
        print(f"FAIL: {len(problems)} problems")
        return 1
    print(f"OK: {len(decisions)} decision records, {len(features)} features, {len(changes)} changes agree"
          + ("" if "--check" in sys.argv[1:] else "; wrote Documents/decisions/inventory.json"))
    return 0


if __name__ == "__main__":
    sys.exit(main())
