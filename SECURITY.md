# Security Policy

## Supported Versions

Native Compiler Platform is currently in `0.1` technical preview. Security fixes are applied to `main` and shipped in subsequent preview builds.

| Version | Supported |
|---|---|
| `0.1` (`main`) | Yes |

## Reporting a Vulnerability

Please **do not** report security vulnerabilities through public GitHub issues.

Use GitHub's **Private Vulnerability Reporting** ("Report a vulnerability" on the repository's **Security** tab) to report issues confidentially. Examples of security-relevant issues include:

- Memory corruption, out-of-bounds reads/writes, or unsafe deserialization in `.nlib` / HNIR readers or compiler frontends when processing untrusted inputs.
- Code generation or runtime kernel bugs that break bounds checks, null checks, or reference-counting invariants in compiled programs.
- Installer, dynamic library loading (`NativeLibrary`), or `PATH`/DLL search-order vulnerabilities.

Please include:

1. A clear description of the vulnerability and its potential impact.
2. The compiler version (`ncs --version` / `npas --version`) and target (`--platform`).
3. A minimal reproducer (source file, `.nlib`, or command line) if available.

We aim to acknowledge reports within 5 business days and coordinate a fix and disclosure timeline with the reporter before publishing details.
