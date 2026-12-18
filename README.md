# IBC 716/718 Converter Utility (.NET 10 WinForms)

A modernized **.NET 10 WinForms (C#)** rewrite of the legacy VB6 **IBC 716/718 Converter Utility (V1.99)** (`716V0199.exe`), reverse-engineered directly from the original executable and Access database.

## Highlights
- **Target Framework:** `.NET 10` (`net10.0-windows`, WinForms, C#) — zero 32-bit VB6 runtime or ActiveX/OCX dependencies.
- **SQLite Storage:** Replaces DAO 3.6 / Jet 4.0 (`716v199.mdb`) with an embedded SQLite database (`%LocalAppData%\IBC\716Utility\ibc716.db`) storing communication settings and device profiles.
- **Modern Serial & TCP Transport:** Replaces `MSCOMM32.OCX` and `MSWINSCK.OCX` with `System.IO.Ports.SerialPort` and `System.Net.Sockets.TcpClient`.
- **Diagonal Two-Character Hex Terminal Mode:** Custom double-buffered `DiagonalHexTerminalControl` preserving the original over-and-under diagonal hex rendering for control/non-printable bytes (`0x00`–`0x1F`, `0x7E`–`0xFF`), TX/RX color coding, `F10` → NULL (`0x00`), Dark/Light theme toggle, TX/RX counters, and Quick-Send Hex/ASCII bar.
- **Full 716/718 Hardware Protocol:** Supports Identify (`V`), Reset (`Y`), Restart (`U`, v1.96+), full Program 716 (`S1G`–`S1W6`, `I1IG`–`I1OW6`, `P`, `T`, `A`, `X1`–`X6`), Clone Upload/Download (`716clone.dat`), and Flash Firmware Download (`.bin`).
- **Improved UI:** Clean card-based layouts, dark slate navigation sidebar, top quick-action bar with 1-click profile switching, live connection badge, and prominent **Program 716** button.

## Building & Running (Windows, macOS, Linux)
Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0):

**Cross-Platform Avalonia Desktop App (Windows, macOS, Linux):**
```bash
dotnet run --project Ibc716Utility.Desktop/Ibc716Utility.Desktop.csproj
```

**Windows-only WinForms App:**
```bash
dotnet run --project Ibc716Utility/Ibc716Utility.csproj
```

## Building the Windows Installer (`.exe`)
The installer bundles a **self-contained `win-x64` build** (no separate .NET 10 runtime installation required on target PCs) using [Inno Setup 6](https://jrsoftware.org/isinfo.php).

**Build locally on Windows:**
```powershell
winget install JRSoftware.InnoSetup
.\installer\build-installer.ps1
```
Output: `installer\output\Ibc716Utility-Setup-2.0.0.exe`

**Or build automatically in GitHub Actions:**
Run the **Build Windows Installer** workflow from the repository's **Actions** tab (or push a tag such as `v2.0.0`) to download `Ibc716Utility-Setup-2.0.0.exe` directly as an artifact / GitHub Release.
