"""Fetches the Windows metadata the generator reads: NuGet's Microsoft.Windows.SDK.Win32Metadata, the version the generator
pins, from nuget.org into tools\\WinapiGenerator\\packages (git-ignored), its SHA-256 checked, and extracts from it
Windows.Win32.winmd, its .nuspec and its license, sdk_license.txt, into packages\\<version>.

The package is under the Microsoft Software License Terms of the Windows SDK (sdk_license.txt), not under the MIT
license of the repository microsoft/win32metadata: read them before running this; fetching the package is accepting them.
Nothing it fetches or the generator writes from it goes into the repository.

Usage: python -I tools/WinapiGenerator/fetch.py [--nupkg <a .nupkg already downloaded>]
"""
import argparse
import hashlib
import os
import sys
import urllib.request
import zipfile

VERSION = '71.0.45-preview'
SHA256 = 'c26f8ac7190dcd5599d074b534c5e2c1860cca84e107a63090ac22aceb7ad556'
URL = 'https://www.nuget.org/api/v2/package/Microsoft.Windows.SDK.Win32Metadata/' + VERSION
TOOL = os.path.dirname(os.path.abspath(__file__))
PACKAGES = os.path.join(TOOL, 'packages')
WANTED = ('Windows.Win32.winmd', 'Microsoft.Windows.SDK.Win32Metadata.nuspec', 'sdk_license.txt')


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--nupkg', help='a .nupkg already downloaded, checked and extracted instead of fetching one')
    args = parser.parse_args()
    os.makedirs(PACKAGES, exist_ok=True)
    nupkg = args.nupkg or os.path.join(PACKAGES, f'microsoft.windows.sdk.win32metadata.{VERSION}.nupkg')
    if args.nupkg is None and not os.path.exists(nupkg):
        print(f'fetching {URL}')
        with urllib.request.urlopen(URL) as response, open(nupkg + '.part', 'wb') as f:
            f.write(response.read())
        os.replace(nupkg + '.part', nupkg)
    with open(nupkg, 'rb') as f:
        digest = hashlib.sha256(f.read()).hexdigest()
    if digest != SHA256:
        sys.exit(f'{nupkg}: SHA-256 {digest}, not {SHA256} of version {VERSION}')
    target = os.path.join(PACKAGES, VERSION)
    os.makedirs(target, exist_ok=True)
    with zipfile.ZipFile(nupkg) as package:
        names = {os.path.basename(n): n for n in package.namelist()}
        for wanted in WANTED:
            if wanted not in names:
                sys.exit(f'{nupkg}: no {wanted}')
            with package.open(names[wanted]) as source, open(os.path.join(target, wanted), 'wb') as f:
                f.write(source.read())
    print(f'{nupkg}: SHA-256 checked; {", ".join(WANTED)} in {target}; the license terms in {os.path.join(target, "sdk_license.txt")}')


if __name__ == '__main__':
    main()
