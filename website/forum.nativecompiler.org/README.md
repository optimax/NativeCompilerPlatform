# Native Compiler Platform Forum

`forum.nativecompiler.org` is built on WebLingo Forum (WASP), matching the deployment pattern of `forum.navsim.org`. This folder holds the Native Compiler Platform theme, plugins, texts, IIS/WASP configuration, and database setup scripts; `..\publish-website.ps1` copies WebLingo Forum Base from `D:\PROJECTS\WebLingo\Examples.wasp\WebLingoForum.Base` into `base\` and stages the forum in `Software\DevTools\forum.nativecompiler.org` on the publishing drive (Web1's `G:`, the drive that `OPTIMAX_PUBLISH_DRIVE` names on other machines). With `-Live` it then copies the staged forum to the live one (`G:\WWW\forum.nativecompiler.org`) without touching `data\` or `secrets\`.

## Layout on Web1 (`G:\WWW\forum.nativecompiler.org`)

```text
forum.nativecompiler.org\
  README.md         this file
  base\             WebLingo Forum Base (from WebLingo\Examples.wasp\WebLingoForum.Base)
  site\             IIS website root served by wasp.exe
    wasp.config     base, SQL Server database, uploads, logs, Brevo SMTP
    web.config      IIS ASP.NET Core Module -> C:\Program Files\WebLingo\wasp.exe
    css\custom.css  nativecompiler.org light/dark palette and header/footer
    includes\header.wasp  website-style masthead and forum navigation
    includes\footer.wasp
    js\ncp.js       markdown-editor dark/light theme sync
    plugins\        index.wlg, ncp.wlg (links back to nativecompiler.org + GitHub)
    texts\custom.wlg
    images\ncp-wordmark.svg, ncp-wordmark-dark.svg, ncp.svg
    favicon.ico     approved NCP icon (from Graphics\NCP.ico)
  setup\            database.wlg, ncp.wlg, mail.wlg, weblingo.config
  data\             uploads and logs (preserved across deploys)
  secrets\          forum-database.txt and smtp.txt (preserved across deploys)
```

## First-Time Server Setup on Web1

1. Run the database and forum setup scripts on Web1 as a SQL Server administrator:

```powershell
cd G:\WWW\forum.nativecompiler.org\setup
weblingo run database.wlg
weblingo run ..\base\setup\setup.wlg
weblingo run ncp.wlg address=https://forum.nativecompiler.org `
  mailFrom="Native Compiler Platform Forum <forum@nativecompiler.org>"
wasp sessions create --root ..\site
```

2. Configure Brevo SMTP: set the Brevo SMTP login in `site\wasp.config` (`"user"`), then store the SMTP key in `secrets\smtp.txt`:

```powershell
cd G:\WWW\forum.nativecompiler.org\setup
weblingo run mail.wlg
```

3. In IIS on Web1:
   - Create site `nativecompiler.org` pointing to `G:\WWW\nativecompiler.org` (binding `nativecompiler.org` and `www.nativecompiler.org`).
   - Create site `forum.nativecompiler.org` pointing to `G:\WWW\forum.nativecompiler.org\site`, in its own Application Pool `forum.nativecompiler.org` with .NET CLR version set to **No Managed Code**.
   - Grant `IIS AppPool\forum.nativecompiler.org` write access to `G:\WWW\forum.nativecompiler.org\data` and read access to `G:\WWW\forum.nativecompiler.org\secrets`.
   - Issue Let's Encrypt HTTPS certificates with win-acme for `nativecompiler.org` and `forum.nativecompiler.org`.
