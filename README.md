**Language:** **English** | [Polski](README.pl.md)

# VideoImporter

A lightweight, standalone Windows desktop application (WPF, .NET Framework 4.x) for importing video files from SD cards or folders into a structured date-based archive — automatically skipping photos and previously imported files.

**Current version:** `1.10.0` (`AppInfo.Version` in `src/ThemeManager.cs`)  
**Author:** Jacek Markiewicz ([www.jacekmarkiewicz.pl](https://www.jacekmarkiewicz.pl))

---

## Screenshots

### Dark Mode
![VideoImporter — Dark Mode](docs/screenshot-dark.png)

### Light Mode
![VideoImporter — Light Mode](docs/screenshot-light.png)

---

## 1. Key Features

- **Videos only (skips photos)** — automatically ignores photo formats (`.jpg`, `.jpeg`, `.png`, `.heic`, `.cr2`, `.cr3`, `.nef`, `.arw`, `.dng`, etc.) and displays the skipped photo count.
- **Quick SD Card / Removable Drive Picker (`SD ▾`)** — detects connected removable drives with volume label and capacity.
- **Structured Destination Folders** — organizes imported videos into:
  `<root>\<YYYY>\<YYYY-MM>\<YYYY-MM-DD>\<filename>` based on file date.
- **Smart Duplicate Skipping**:
  - **Fast default mode**: checks a hidden state file `.video_import_state.tsv` (`original name | size | modified ticks`) and existing files in the destination.
  - **Optional MD5 verification (Phase 2 in background)**: displays the card contents immediately, then computes `MD5` checksums in the background to detect duplicates even under different filenames.
  - **Safe re-import**: manually checking an `Already imported` file copies the new version safely via `.import_tmp`, deletes the previous file in the archive, and writes the new file (e.g., with an updated rename template).
- **Custom Filename Template** — optional renaming during import using `{rok}` (year), `{miesiac}` (month), `{dzien}` (day), `{urzadzenie}` (camera/device model read from Windows Shell properties or MP4/MOV `moov` atoms), and `{oryginalna}` (original name).
- **Thumbnails, Scaling & Playback** — asynchronous Windows Shell video thumbnails, live card size slider (`140–340 px`), `Ctrl`/`Shift` multi-select with bulk checkbox toggling, and double-click to open the clip in your default player.
- **MD5 Status Badge** — each card clearly shows `MD5 ✓` (checksum computed or loaded from state) or `MD5: none`.
- **Right Panel Preview** — shows total files/bytes to copy from the card and a live tree preview of the target folder hierarchy.
- **Light & Dark Mode** + **Polish / English UI** — switchable in Settings (`⚙`), with automatic persistence of last used folders and preferences.

---

## 2. Tech Stack

- **Language:** C# (C# 5.0 syntax compatible with .NET Framework 4 `csc.exe`)
- **Runtime:** .NET Framework 4.x (built into Windows 10/11 — zero external dependencies)
- **UI:** WPF (`PresentationFramework.dll`, `PresentationCore.dll`, `WindowsBase.dll`, `System.Xaml.dll`) + `System.Windows.Forms.FolderBrowserDialog`
- **Thumbnails & Device Metadata:**
  - `IShellItemImageFactory` / `SHCreateItemFromParsingName` (`shell32.dll`, `gdi32.dll`)
  - `IShellItem2` (`System.Photo.CameraModel`, `CameraManufacturer`, `System.Devices.ModelName`) + lightweight `moov` atom parser for `.mp4`/`.mov`/`.m4v`/`.3gp`
- **Checksums:** `System.Security.Cryptography.MD5` (1 MB buffer, cancellable via `CancellationToken`)
- **Compiler:** `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`

---

## 3. Project Structure

```text
import-video/
├── .github/workflows/ci.yml  # GitHub Actions CI (tests + EXE build)
├── build.ps1                 # Compiles VideoImporter.exe
├── LICENSE                   # Freeware License — No Resale (PL/EN)
├── README.md                 # Project documentation (English)
├── README.pl.md              # Project documentation (Polish)
├── VideoImporter.exe         # Compiled binary (built by build.ps1)
├── docs/                     # Light & Dark mode screenshots
├── tests/
│   └── Run-Tests.ps1         # Automated logic & WPF theme tests
└── src/
    ├── Program.cs            # [STAThread] entry point & assembly version attributes
    ├── app.ico               # Multi-resolution icon (16, 32, 48, 64, 256 px)
    ├── Localization.cs       # PL / EN translation dictionary
    ├── Models.cs             # VideoFileItem, FolderTreeNode, ScanResult, AppSettings
    ├── ThemeManager.cs       # AppInfo, Light/Dark palettes, custom WPF templates
    ├── MetadataHelper.cs     # Video device metadata reader
    ├── ThumbnailHelper.cs    # Native Windows Shell thumbnail extractor
    ├── ImporterService.cs    # Scanning, MD5, import state, renaming, file copy, settings.ini
    ├── SettingsWindow.cs     # Settings & About dialog (⚙)
    └── MainWindow.cs         # Main application window
```

---

## 4. Configuration & State Files

- **Application settings:** `%LocalAppData%\VideoImporter\settings.ini`
  - stores: `SourceDir`, `DestDir`, `DarkMode`, `AutoScanOnStartup`, `SkipAlreadyImported`, `VerifyByChecksum`, `SkipPhotos`, `VideoExtensions`, `EnableCustomFileName`, `FileNameTemplate`, `CardWidth`, `Language`.
- **Archive import state:** `<destination_root>\.video_import_state.tsv` (created with `Hidden` attribute)
  - tab-separated columns:
    `OriginalFileName \t FileSize \t LastWriteTicksUtc \t RelativeTargetDir \t TargetFileName \t FileHash \t ImportedAtUtc`

---

## 5. Building from Source

Close any running `VideoImporter.exe` window, then run in PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This compiles all files in `src\` into a single standalone `VideoImporter.exe` with the embedded `src\app.ico`.

---

## 6. Automated Tests

Run the automated test suite (compiles `src\` to a temporary directory, so it works even while `VideoImporter.exe` is open):

```powershell
powershell -ExecutionPolicy Bypass -File .\tests\Run-Tests.ps1
```

---

## 7. Version History

- **v1.0.0** — core video-only importer, `YYYY/YYYY-MM/YYYY-MM-DD` folder structure, thumbnails, right-panel tree.
- **v1.1.0** — Dark Mode, Settings dialog (`⚙`), persistent settings, versioning.
- **v1.2.0** — custom app icon (`app.ico`), filename rename templates with device metadata detection.
- **v1.3.0** — checksum-based duplicate detection and dark mode `Button`/`TextBox` fixes.
- **v1.4.0** — hidden `.video_import_state.tsv` in destination root, two-phase scan, dark mode `ComboBox` template.
- **v1.5.0** — switched optional checksum verification to faster `MD5`.
- **v1.6.0** — `MD5 ✓` badge on cards and safe re-import of existing files (deletes previous file, saves renamed copy).
- **v1.7.0** — `Import` button label, `MD5 ✓` / `MD5: none` indicator, thumbnail card scale slider (`Size:`).
- **v1.7.1** — dark/light `ScrollBar` and `ProgressBar` templates.
- **v1.8.0–v1.8.2** — `Ctrl`/`Shift` multi-select with bulk checkbox toggle, dark-mode topmost dialogs, in-app license viewer.
- **v1.9.0–v1.9.2** — full **Polish / English** localization, author info (`Jacek Markiewicz`, `www.jacekmarkiewicz.pl`), Freeware (No Resale) license, clickable version badge opening About dialog.
- **v1.10.0** — `SD ▾` removable drive quick picker, double-click video playback, README screenshots, GitHub Actions CI.

---

## 8. License

Released under the **Freeware License — No Resale**: anyone may download and use the software free of charge for both personal and commercial purposes, while selling, reselling, renting, or charging a fee for the software itself by third parties is prohibited. See [LICENSE](LICENSE) for full terms.
