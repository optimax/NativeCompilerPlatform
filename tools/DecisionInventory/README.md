# Decision Inventory

The feature and approval inventory of Plan WS-A, task 1. `decision_inventory.py` reads the decision records and checks that the documents describing them agree. It then writes `Documents\decisions\inventory.json`, the machine-readable inventory.

```bash
python tools/DecisionInventory/decision_inventory.py           # check, then write inventory.json
python tools/DecisionInventory/decision_inventory.py --check   # check, and that inventory.json is current
```

Run it after changing a decision record, the index, the Plan's register, the compatibility matrix or the change log, and commit the regenerated `inventory.json` with the change. The exit code is 1 if anything disagrees, and each problem is printed.

## What It Checks

- Every record (`Documents\decisions\NC-*.md`) has a title and a status, and appears in the index (`Documents\decisions\README.md`). The index's status names the same classes as the record's: Approved, Approved amended, agreed direction, Proposed, Open, Deferred, Validation gate, Rejected. Text in quotation marks is not read as a status.
- The Plan's register (§2) has rows for every record except the amendments, which appear through the rows they amend, with the same status classes. Sub-decisions such as NC-008.1 or NC-009.1–.10 count for their record.
- An amendment and the record it amends name each other (`Amends:`, `Amended by:`).
- Every cell of the compatibility matrix (`Documents\conformance\language-compatibility-matrix.md`) uses the matrix's vocabulary: not started, partial (…), or done.
- Every record has an entry in the change log (`Documents\decisions\CHANGELOG.md`), whose dates run newest first.
- Every relative link in `Documents\` resolves.

## The Inventory

`inventory.json` has three lists:
- **decisions:** ID, title, file, status, status classes, whether it binds (yes, partly or no), Plan sections, and what it amends or is amended by;
- **features:** the matrix rows, with each stage's value;
- **changes:** the change log, by date.

It is generated; do not edit it by hand.
