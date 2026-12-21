# IBC 716/718 Converter Utility 2.1 (.NET 10 + Avalonia)

A modernized, cross-platform **.NET 10 + Avalonia UI (C#)** rewrite of the legacy VB6 **IBC 716/718 Converter Utility** (`716V0199.exe`), running natively on **Windows, macOS, and Linux**.

## Highlights
- **Cross-Platform Desktop UI:** Built with `.NET 10` and **Avalonia UI** — zero 32-bit VB6 runtime, ActiveX/OCX, or Access/DAO dependencies.
- **SQLite Storage:** Embedded SQLite database (`ibc716.db`) storing communication settings and device profiles.
- **Modern Serial & TCP Transport:** Uses `System.IO.Ports.SerialPort` (listing only available OS serial ports) and `System.Net.Sockets.TcpClient`.
- **Advanced Terminal Mode:** Custom Skia-rendered `DiagonalHexTerminalControl` with selectable control-character modes (**Hex `0D`**, **Decimal `13`**, or **ASCII `CR`**), drag-to-highlight bit/character counter + **Copy Selected (`Ctrl+C`)**, **Save JPG** screenshot export, **`↵ New Line`** cursor button, Dark/Light theme toggle, `F10` → NULL (`0x00`), and Quick-Send Hex/ASCII bar.
- **26 Built-in Card Format Presets:** One-click Wiegand Format #1 presets (HID, Highpower, Farpointe, AWID, Indala, Guardall, Ruckus/Casi-Rusco) with 1-based bit positions.
- **Full 716/718 Hardware Protocol:** Supports Identify (`V`), Reset (`Y`), Restart (`U`, v1.96+), full Program 716 (`S1G`–`S1W6`, `I1IG`–`I1OW6`, `P`, `T`, `A`, `X1`–`X6`), Clone Upload/Download (`716clone.dat`), and Flash Firmware Download (`.bin`).

## Building & Running (Windows, macOS, Linux)
Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0):

```bash
dotnet run --project Ibc716Utility.Desktop/Ibc716Utility.Desktop.csproj
```

## Building the Windows Installer (`.exe`)
The installer bundles a **self-contained `win-x64` build** (no separate .NET 10 runtime installation required on target PCs) using [Inno Setup 6](https://jrsoftware.org/isinfo.php).

**Build locally on Windows:**
```powershell
winget install JRSoftware.InnoSetup
.\installer\build-installer.ps1
```
Output: `installer\output\Ibc716Utility-Setup-2.1.0.exe`

**Or build automatically in GitHub Actions:**
Run the **Build Cross-Platform Installers** workflow from the repository's **Actions** tab (or push a tag such as `v2.1.0`) to download Windows `.exe`, macOS `.app` (`osx-arm64` / `osx-x64`), and Linux `.tar.gz` builds.
