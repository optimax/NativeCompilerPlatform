"""The generator's check: tests\\PascalExecution's programs that use the Windows units, built by npas against the generated
units (found on the unit path before the run-time library's, which is built from its sources against them) and run, each
writing what its "(* Output:" block says: a change tried before it goes into the run-time library. Run the generator with
--out tools/WinapiGenerator/out first (without --out it writes into the run-time library, which the Pascal checks test).

Usage: python tools/WinapiGenerator/check.py [--npas <npas.exe>] [--out <the generator's output folder>] [program ...]
"""
import argparse
import os
import re
import subprocess
import sys
import tempfile

TOOL = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(TOOL))
PROGRAMS = os.path.join(REPO, 'tests', 'PascalExecution', 'programs')
# The programs whose uses clauses name Windows units and which need nothing else built first.
DEFAULT = ['WindowsApi', 'WindowsPointers', 'Registry', 'GuidConstants', 'ComInterfaces', 'ComObjects', 'ComOutUnknowns',
           'ComActiveX', 'ImportsByIndex']


def expected_output(source):
    with open(source, encoding='utf-8-sig') as f:
        text = f.read()
    match = re.search(r'\(\* Output:\r?\n(.*?)\*\)', text, re.S)
    return None if match is None else match.group(1).replace('\r\n', '\n')


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--npas', default=os.path.join(REPO, 'src', 'frontends', 'pascal', 'NativePascal.Compiler', 'bin', 'Release',
                                                       'net10.0', 'npas.exe'))
    parser.add_argument('--out', default=os.path.join(TOOL, 'out'))
    parser.add_argument('programs', nargs='*')
    args = parser.parse_args()
    failed = 0
    names = args.programs or DEFAULT
    with tempfile.TemporaryDirectory() as work:
        for name in names:
            source = os.path.join(PROGRAMS, name + '.dpr')
            expected = expected_output(source)
            exe = os.path.join(work, name + '.exe')
            build = subprocess.run([args.npas, source, '-U', args.out, '--rtl-sources', '-O0', '-o', exe],
                                   capture_output=True, text=True, encoding='utf-8', errors='replace', cwd=work)
            if build.returncode != 0 or not os.path.isfile(exe):
                failed += 1
                print(f'FAILED {name}: npas exit {build.returncode}')
                print('\n'.join((build.stdout + build.stderr).strip().splitlines()[:12]))
                continue
            run = subprocess.run([exe], capture_output=True, text=True, encoding='utf-8', errors='replace', cwd=work, timeout=120)
            actual = run.stdout.replace('\r\n', '\n')
            if expected is not None and actual != expected:
                failed += 1
                print(f'FAILED {name}: its output differs')
                for want, got in zip(expected.splitlines() + [''] * 50, actual.splitlines() + [''] * 50):
                    if want != got:
                        print(f'  expected: {want!r}\n  actual:   {got!r}')
                        break
                continue
            print(f'  ok: {name}')
    print(f'winapi check: {len(names)} programs, {failed} failed')
    return 1 if failed else 0


if __name__ == '__main__':
    sys.exit(main())
