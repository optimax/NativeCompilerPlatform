# Self-Hosted Analytics (IIS W3C Logs + GoAccess)

Privacy-friendly, zero-JavaScript, zero-cookie visit and download analytics for `nativecompiler.org` (IIS Site ID 37, `C:\inetpub\logs\LogFiles\W3SVC37`) and `forum.nativecompiler.org` (IIS Site ID 38, `C:\inetpub\logs\LogFiles\W3SVC38`) using IIS's built-in W3C access logs and [GoAccess](https://goaccess.io/).

## Verified Web1 IIS Log Status (2026-12-28)

Both IIS sites already log W3C format with all required fields enabled — **no IIS configuration changes are needed**:

```text
date time s-ip cs-method cs-uri-stem cs-uri-query s-port cs-username c-ip
cs(User-Agent) cs(Referer) sc-status sc-substatus sc-win32-status
sc-bytes cs-bytes time-taken CF-Connecting-IP
```

`run-goaccess.ps1` reads both standard `u_ex*.log` (17 columns) and extended `u_ex*_x.log` (18 columns with `CF-Connecting-IP`), prefers `CF-Connecting-IP` over `c-ip` when set, decodes IIS `+` spaces in `User-Agent`, excludes `127.0.0.1` / `::1` loopback probes by default, filters crawlers (`--ignore-crawlers`), and writes standalone HTML dashboards to `G:\WWW\_analytics\` (viewable from ATLAS via `O:\WWW\_analytics\`).

## Option A — Run Scheduled on Web1 (Recommended)

1. Install GoAccess on Web1 via Cygwin (no Hyper-V/WSL required):

```powershell
# Download setup-x86_64.exe from https://www.cygwin.com/ then run:
.\setup-x86_64.exe -q -P goaccess
```

   This installs `C:\cygwin64\bin\goaccess.exe`, which `run-goaccess.ps1` detects automatically.

2. Register the 30-minute scheduled task (`NCP-Analytics-GoAccess`) and generate the first reports (elevated PowerShell on Web1):

```powershell
cd G:\WWW\_analytics
.\setup-goaccess.ps1
```

## Option B — Generate Reports From ATLAS (Using Mapped Drives `P:` and `O:`)

If you prefer not to install Cygwin on Web1, install GoAccess once inside ATLAS's WSL2 (`wsl sudo apt update && wsl sudo apt install -y goaccess`) and run:

```powershell
.\website\analytics\run-goaccess.ps1 -OutputDir O:\WWW\_analytics -LogDirs @{
  'nativecompiler.org'       = 'P:\inetpub\logs\LogFiles\W3SVC37'
  'forum.nativecompiler.org' = 'P:\inetpub\logs\LogFiles\W3SVC38'
}
```

Open `O:\WWW\_analytics\nativecompiler.org-report.html` and `O:\WWW\_analytics\forum.nativecompiler.org-report.html` in any browser.
