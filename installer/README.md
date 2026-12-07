# Build the Windows installer

Setup wraps the same self-contained x64 app, OCR models, runtime, and notices as the portable release. Extract a verified release ZIP into a clean folder before compiling. The installer reads the app version from the executable.

From the repository root, use PowerShell with [Inno Setup 6.7](https://jrsoftware.org/isdl.php) and `ISCC.exe` on your PATH.

```powershell
$payload = (Resolve-Path .\portable).Path
$output = (New-Item -ItemType Directory -Force .\installer\Output).FullName
ISCC.exe "/DPayloadDir=$payload" "/O$output" .\installer\SnippingToolPlus.iss
```

Keep the AppId stable between versions. Before publishing, install over the previous version with the tray app running, check that settings and saved regions survive, then uninstall and check the Start menu and sign-in entries.
