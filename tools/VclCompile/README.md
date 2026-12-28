# VclCompile

TO-DO-PAS "Compile VCL": the VCL compiled with `npas` by anyone who owns Delphi, from their own installation. Nothing of Delphi's is in this repository or distributed with it: the tool reads the installation and writes what it builds under `tools\VclCompile\out`, which git ignores.

```bash
python tools/VclCompile/vcl.py
python tools/VclCompile/vcl.py --delphi "D:\Embarcadero\Studio\37.0" --roots Vcl.Forms,Vcl.StdCtrls
```

It is not among the regular checks and not in `DevTools.slnx`: it needs a Delphi 13 installation (`C:\Program Files (x86)\Embarcadero\Studio\37.0` by default, `--delphi` otherwise) and the Release build of `npas` (`--npas` for another, the natively built one among them).

## What it does

1. **Stages the sources** in `tools\VclCompile\out\src`, emptied first: only the installation's `source\vcl` units and include files (`Compile VCL: Only the VCL From the Installation`), except any unit Native Pascal's run-time library already provides. Every RTL unit and every `Winapi.*` unit comes from Native Pascal's own run-time library (`--rtl-sources`), with nothing of Delphi's `source\rtl` staged.
2. **Builds a program** that uses the VCL's main units (`--roots`; by default `Vcl.Forms`, `Controls`, `StdCtrls`, `Graphics`, `Dialogs`, `ExtCtrls`, `ComCtrls`, `Menus`, `Buttons` and `Grids`): `npas VclAll.dpr -U tools\VclCompile\out\src -R <installation>\lib\win64\release --rtl-sources --past-unit-errors -O0`; the VCL's `{$R}` directives name the installation's compiled resource files, which are there, beside its `.dcu` files, and are not staged. `npas` finds a unit of the unit path before the run-time library's, so the run-time library's own units are built from their sources against Delphi's `Winapi.Windows` too (`--rtl-sources`; its `.nlib` files were built against its own).
3. **Writes the report**, `tools\VclCompile\out\report.md`, and `npas`'s whole output, `tools\VclCompile\out\npas.log`: the diagnostics counted by unit and by code, each code's messages by shape, the names its messages name most, and its first three. A diagnostic is given by its line and column, as `npas` gives it; one that an older `npas` gave by its character offset (a unit of the unit path's, before TO-DO-PAS "npas: Lines and Columns of Diagnostics in Units") is converted. Where dcc64 37.0, and `npas` as it, stops at the first used unit with errors, after all its diagnostics, with `F2063` "Could not compile used unit" at the uses clause that named it (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"), the tool passes `npas` its `--past-unit-errors`, which compiles on, so that the report holds every unit's errors, each unit with errors' `F2063` after them (TO-DO-PAS "Native Pascal: A Switch to Compile On Past a Used Unit's Errors").

It prints one line, `npas`'s exit code, its time, and the counts, and returns 1 until `npas` builds the program.

With `--winapi <folder>` (`tools\WinapiGenerator\out`), the Windows units the generator wrote from Microsoft's metadata are staged in place of Delphi's units of their names, and the run-time library's units are built against them; `--out tools\VclCompile\out-winapi` keeps that build's report beside the one against Delphi's (`out-*` is git-ignored too). The generator's `--roots-from` reads its `npas.log`.

## The parts of the VCL's build

TO-DO-PAS "Compile VCL" (the user's answer (c)) is done when the tool takes nothing but the installation's `source\vcl` and `npas` builds the program. Its parts, each a task of TO-DO-PAS of its own under the title given here:

1. **The Windows units** the VCL reaches (`Winapi.Windows`, `Winapi.ActiveX`, `Winapi.CommCtrl`, `Winapi.ShlObj` and the others, 31 with `--winapi`), generated from Microsoft's Windows metadata by `tools\WinapiGenerator`, and `Winapi.Messages`, which the metadata does not have, written for Native Pascal: "Compile VCL: Microsoft's Windows Metadata and the Winapi Units Generated From It", whose parts `tools\WinapiGenerator\README.md` defines ("The parts of the Windows units' task").
2. **The run-time library's units** the VCL reaches that Native Pascal's run-time library lacks, written for Native Pascal (Delphi's names, types and values only as interface), one task each: "Compile VCL: System.RTLConsts and System.SysConst" (done), "Compile VCL: System.UIConsts" (done), "Compile VCL: System.ImageList" (done), "Compile VCL: System.Actions" (done), "Compile VCL: System.HelpIntfs" (done), "Compile VCL: System.MaskUtils and System.WideStrUtils" (done) and "Compile VCL: System.Win.TaskbarCore and System.Win.Taskbar" (done). "Compile VCL: Only the VCL From the Installation" points to these and is done when they are.
3. **What `npas` and the run-time library's units it has still lack** for the VCL's own units, a task each as the report finds it ("System.Classes for the VCL" and those before it, in `DONE-PAS.md`).

## Where it stands

With only `source\vcl` staged from Delphi 13 (118 files) and all RTL and `Winapi.*` units provided by Native Pascal's own run-time library, `npas` builds and links all 10 default VCL roots (`VclAll.exe`) with 0 errors (8 warnings in 4 units).
