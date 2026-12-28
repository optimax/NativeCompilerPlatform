"""Compile the VCL with npas (TO-DO-PAS "Compile VCL"), from a Delphi installation, and report what npas says.

Only the installation's source\\vcl units and include files are copied into a staging folder under the output folder
(tools/VclCompile/out by default, git-ignored; the user's answer of 2026-11-12 to TO-DO-PAS "Compile VCL"), never into the
repository; every RTL and Windows unit comes from Native Pascal's own run-time library (--rtl-sources). A program that uses
the VCL's main units is built with npas, and its diagnostics are written as a report, by unit and by code.

    python tools/VclCompile/vcl.py [--delphi <folder>] [--npas <npas.exe>] [--out <folder>] [--roots Vcl.Forms,...]
                                   [--winapi tools/WinapiGenerator/out]

--winapi stages the Windows units tools\\WinapiGenerator wrote from Microsoft's metadata in place of Delphi's units of
their names (TO-DO-PAS "Compile VCL: Microsoft's Windows Metadata and the Winapi Units Generated From It").
"""
import argparse
import collections
import os
import re
import shutil
import subprocess
import sys
import time

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DEFAULT_DELPHI = r'C:\Program Files (x86)\Embarcadero\Studio\37.0'
DEFAULT_NPAS = os.path.join(REPO, 'src', 'frontends', 'pascal', 'NativePascal.Compiler', 'bin', 'Release', 'net10.0', 'npas.exe')
DEFAULT_ROOTS = ['Vcl.Forms', 'Vcl.Controls', 'Vcl.StdCtrls', 'Vcl.Graphics', 'Vcl.Dialogs', 'Vcl.ExtCtrls', 'Vcl.ComCtrls',
                 'Vcl.Menus', 'Vcl.Buttons', 'Vcl.Grids']
# Only the installation's source\vcl is staged; every RTL and Windows unit comes from Native Pascal's own run-time library
# (TO-DO-PAS "Compile VCL: Only the VCL From the Installation").
SOURCE_FOLDERS = [('vcl',)]
# Units of the installation that Native Pascal's run-time library replaces though it has no unit of the name (its System).
NOT_TAKEN = {'system', 'sysinit'}
# Units of the run-time library that the installation's replace in the VCL's build, where the run-time library's is a
# subset of Delphi's: none now. Its Winapi.Windows and Winapi.Messages are generated from Microsoft's metadata with the
# names the VCL reaches (TO-DO-PAS "Compile VCL: The Generated Winapi.Windows in the Run-Time Library" and "Compile VCL:
# Winapi.Messages for the VCL") and are taken as they are.
REPLACED = set()

DIAGNOSTIC = re.compile(r'^(?P<file>.*?)\((?:(?P<line>\d+),(?P<column>\d+)|@(?P<offset>\d+))\): '
                        r'(?P<severity>error|warning|fatal|hint) (?P<code>\w+): (?P<message>.*)$')
QUOTED = re.compile(r"'[^']*'")


def runtime_units(npas):
    """The unit names of the run-time library beside npas (lower case)."""
    rtl = os.path.join(os.path.dirname(npas), 'rtl')
    return {name[:-4].lower() for name in os.listdir(rtl) if name.lower().endswith('.pas')}


def stage(delphi, folder, ours):
    """Copy the installation's units and include files that the build takes into folder; their count."""
    if os.path.isdir(folder):
        shutil.rmtree(folder)
    os.makedirs(folder)
    taken = set()
    for parts in SOURCE_FOLDERS:
        source = os.path.join(delphi, 'source', *parts)
        for name in sorted(os.listdir(source)):
            path = os.path.join(source, name)
            lower = name.lower()
            if not os.path.isfile(path) or not lower.endswith(('.pas', '.inc')) or lower in taken:
                continue
            unit = lower[:-4]
            if lower.endswith('.pas') and (unit in NOT_TAKEN or (unit in ours and unit not in REPLACED)):
                continue
            shutil.copyfile(path, os.path.join(folder, name))
            taken.add(lower)
    return len(taken)


def stage_winapi(winapi, folder):
    """Put the units of a folder (tools\\WinapiGenerator's output) in place of the staged units of their names; their names."""
    staged = {name.lower(): name for name in os.listdir(folder)}
    units = []
    for name in sorted(os.listdir(winapi)):
        if not name.lower().endswith('.pas'):
            continue
        if name.lower() in staged:
            os.remove(os.path.join(folder, staged[name.lower()]))
        shutil.copyfile(os.path.join(winapi, name), os.path.join(folder, name))
        units.append(name[:-4])
    return units


class Located:
    """Line and column of an offset into a file, as an older npas gave a unit found on the unit path (its offset only)."""

    def __init__(self):
        self.starts = {}

    def __call__(self, path, offset):
        if path not in self.starts:
            with open(path, 'rb') as f:
                data = f.read()
            text = data.decode('utf-8-sig', errors='replace')
            starts = [0]
            for i, ch in enumerate(text):
                if ch == '\n':
                    starts.append(i + 1)
            self.starts[path] = starts
        starts = self.starts[path]
        lo, hi = 0, len(starts) - 1
        while lo < hi:
            mid = (lo + hi + 1) // 2
            if starts[mid] <= offset:
                lo = mid
            else:
                hi = mid - 1
        return lo + 1, offset - starts[lo] + 1


def parse(output):
    """npas's diagnostics: (unit, line, column, severity, code, message), and the lines that are none."""
    locate = Located()
    found, other = [], []
    for line in output.splitlines():
        match = DIAGNOSTIC.match(line)
        if not match:
            if line.strip():
                other.append(line)
            continue
        path = match['file']
        if match['offset'] is not None and os.path.isfile(path):
            row, column = locate(path, int(match['offset']))
        else:
            row, column = int(match['line'] or 0), int(match['column'] or 0)
        unit = os.path.splitext(os.path.basename(path))[0]
        found.append((unit, row, column, match['severity'], match['code'], match['message']))
    return found, other


def report(found, other, seconds, staged, roots):
    """The report as Markdown lines."""
    lines = [f'# The VCL Built by npas', '', f'Roots: {", ".join(roots)}. {staged} files staged from the installation. '
             f'npas ran {seconds:.1f} s and gave {len(found)} diagnostics.', '']
    by_unit = collections.Counter(d[0] for d in found)
    lines += ['## By unit', '', '| Unit | Diagnostics |', '|---|---|']
    lines += [f'| {unit} | {count} |' for unit, count in by_unit.most_common()]
    by_code = collections.defaultdict(list)
    for d in found:
        by_code[d[4]].append(d)
    lines += ['', '## By code', '']
    for code, items in sorted(by_code.items(), key=lambda kv: -len(kv[1])):
        lines += [f'### {code}: {len(items)}', '']
        shapes = collections.Counter(QUOTED.sub("'...'", d[5]) for d in items)
        names = collections.Counter(n for d in items for n in QUOTED.findall(d[5]))
        lines += [f'- {count} x {shape}' for shape, count in shapes.most_common(5)]
        if names:
            lines += ['- the names most met: ' + ', '.join(f'{n} ({c})' for n, c in names.most_common(15))]
        lines += [f'- first: {d[0]}({d[1]},{d[2]}): {d[5]}' for d in items[:3]]
        lines += ['']
    if other:
        lines += ['## Other output', ''] + [f'    {line}' for line in other[:40]]
    return lines


def main():
    parser = argparse.ArgumentParser(description='Compile the VCL with npas and report what npas says.')
    parser.add_argument('--delphi', default=DEFAULT_DELPHI, help='the Delphi installation (its source folder is read)')
    parser.add_argument('--npas', default=DEFAULT_NPAS, help='the npas to build with')
    parser.add_argument('--out', default=os.path.join(REPO, 'tools', 'VclCompile', 'out'), help='the output folder (staging, build, report)')
    parser.add_argument('--roots', default=','.join(DEFAULT_ROOTS), help='the units the program uses, separated by commas')
    parser.add_argument('--winapi', help="a folder of Windows units (tools\\WinapiGenerator's output) staged in place of Delphi's")
    args = parser.parse_args()
    roots = [r.strip() for r in args.roots.split(',') if r.strip()]
    if not os.path.isdir(os.path.join(args.delphi, 'source', 'vcl')):
        sys.exit(f'vcl: no VCL source in {args.delphi} (give --delphi)')
    src = os.path.join(args.out, 'src')
    staged = stage(args.delphi, src, runtime_units(args.npas))
    if args.winapi:
        print(f'vcl: {", ".join(stage_winapi(args.winapi, src))} from {args.winapi} in place of Delphi\'s')
    program = os.path.join(src, 'VclAll.dpr')
    with open(program, 'w', encoding='utf-8', newline='\r\n') as f:
        f.write('program VclAll;\n{ Written by tools\\VclCompile: the VCL\'s units built by npas. }\n\nuses\n  ')
        f.write(',\n  '.join(roots) + ';\n\nbegin\nend.\n')
    # The {$R} directives' .res files are the installation's compiled ones, beside its .dcu files (-R, as dcc64's).
    resources = os.path.join(args.delphi, 'lib', 'win64', 'release')
    # --past-unit-errors: every unit's errors, each unit with errors' F2063 after them, where npas, as dcc64, would stop at the
    # first (TO-DO-PAS "Native Pascal: A Switch to Compile On Past a Used Unit's Errors").
    command = [args.npas, program, '-U', src, '-R', resources, '--rtl-sources', '--past-unit-errors', '-O0', '-E', os.path.join(args.out, 'bin')]
    start = time.monotonic()
    run = subprocess.run(command, capture_output=True, text=True, encoding='utf-8', errors='replace')
    seconds = time.monotonic() - start
    output = run.stdout + run.stderr
    with open(os.path.join(args.out, 'npas.log'), 'w', encoding='utf-8') as f:
        f.write(output)
    found, other = parse(output)
    lines = report(found, other, seconds, staged, roots)
    with open(os.path.join(args.out, 'report.md'), 'w', encoding='utf-8') as f:
        f.write('\n'.join(lines) + '\n')
    errors = sum(1 for d in found if d[3] in ('error', 'fatal'))
    print(f'vcl: npas exit {run.returncode} in {seconds:.1f} s, {len(found)} diagnostics ({errors} errors) '
          f'in {len({d[0] for d in found})} units; report in {os.path.join(args.out, "report.md")}')
    return 0 if run.returncode == 0 else 1


if __name__ == '__main__':
    sys.exit(main())
