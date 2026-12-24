**Language:** [English](README.md) | **Polski**

# Importer Filmów (`VideoImporter`)

Lokalna aplikacja desktopowa dla systemu Windows do importu plików filmowych (z pominięciem zdjęć) z karty pamięci lub folderu źródłowego do uporządkowanego archiwum.

**Aktualna wersja w kodzie:** `1.10.0` (`AppInfo.Version` w `src/ThemeManager.cs`)

---

## Podgląd aplikacji

### Tryb ciemny (Dark Mode)
![VideoImporter — tryb ciemny](docs/screenshot-dark.png)

### Tryb jasny (Light Mode)
![VideoImporter — tryb jasny](docs/screenshot-light.png)

---

## 1. Główne funkcje i wymagania

- **Import wyłącznie plików wideo** — automatyczne pomijanie zdjęć (`.jpg`, `.jpeg`, `.png`, `.heic`, `.cr2`, `.cr3`, `.nef`, `.arw`, `.dng`, itp.) z licznikiem pominiętych zdjęć.
- **Szybki wybór karty SD (`SD ▾`)** — wykrywanie podpiętych nośników wymiennych bez ręcznego przeklikiwania folderów.
- **Struktura katalogów docelowych** — wskazany katalog jest korzeniem, a pliki trafiają do:
  `<korzeń>\<RRRR>\<RRRR-MM>\<RRRR-MM-DD>\<plik>` (na podstawie daty pliku).
- **Pomijanie już zaimportowanych plików**:
  - **Szybki tryb domyślny**: weryfikacja po ukrytym pliku stanu `.video_import_state.tsv` (`oryginalna nazwa | rozmiar | czas modyfikacji`) oraz istnieniu i rozmiarze pliku w katalogu docelowym.
  - **Opcjonalna weryfikacja MD5 (Etap 2 w tle)**: po szybkim wyświetleniu zawartości karty program może w tle policzyć sumy `MD5` i wykryć duplikaty nawet pod zmienioną nazwą.
  - **Ponowny import istniejącego pliku**: ręczne zaznaczenie pliku o statusie `Już zaimportowany` powoduje bezpieczne skopiowanie przez `.import_tmp`, usunięcie poprzedniego pliku w archiwum i zapisanie nowego (np. ze zmienioną nazwą).
- **Zmiana nazwy podczas importu** — opcjonalny szablon z elementami: `{rok}`, `{miesiac}`, `{dzien}`, `{urzadzenie}` (odczyt z metadanych Windows Shell / atomów `moov` MP4/MOV), `{oryginalna}`.
- **Miniaturki wideo, skalowanie i podgląd** — asynchroniczne pobieranie miniaturek z powłoki Windows, suwak `Rozmiar:` (`140–340 px`), wielokrotne zaznaczanie (`Ctrl`/`Shift`) oraz otwieranie klipu dwuklikiem.
- **Znacznik MD5 w ramce** — `MD5 ✓` (gdy suma jest wygenerowana lub odczytana ze stanu) albo `MD5: brak`.
- **Prawy panel** — podsumowanie liczby i rozmiaru plików do skopiowania z karty oraz drzewo docelowej struktury katalogów.
- **Tryb jasny i ciemny (Dark Mode)**, **język Polski / English** oraz okno konfiguracji (`⚙`) z automatycznym zapamiętywaniem ostatnich katalogów i opcji.

---

## 2. Stos technologiczny

- **Język:** C# (składnia C# 5.0 kompatybilna z `csc.exe` w .NET Framework 4)
- **Runtime:** .NET Framework 4.x (wbudowany w Windows 10/11, zero zewnętrznych zależności)
- **UI:** WPF (`PresentationFramework.dll`, `PresentationCore.dll`, `WindowsBase.dll`, `System.Xaml.dll`) + `System.Windows.Forms.FolderBrowserDialog`
- **Miniaturki i metadane urządzenia:**
  - `IShellItemImageFactory` / `SHCreateItemFromParsingName` (`shell32.dll`, `gdi32.dll`)
  - `IShellItem2` (`System.Photo.CameraModel`, `CameraManufacturer`, `System.Devices.ModelName`) + lekki parser nagłówka `moov` dla `.mp4`/`.mov`/`.m4v`/`.3gp`
- **Sumy kontrolne:** `System.Security.Cryptography.MD5` (bufor 1 MB, obsługa anulowania `CancellationToken`)
- **Kompilator:** `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`

---

## 3. Struktura plików projektu

```text
import-video/
├── .github/workflows/ci.yml  # GitHub Actions CI (testy + budowanie EXE)
├── build.ps1                 # Skrypt budujący VideoImporter.exe
├── LICENSE                   # Licencja Freeware z zakazem odsprzedaży (PL/EN)
├── README.md                 # Dokumentacja projektu (English)
├── README.pl.md              # Dokumentacja projektu (Polski)
├── VideoImporter.exe         # Skompilowana aplikacja (po uruchomieniu build.ps1)
├── docs/                     # Zrzuty ekranu (tryb jasny i ciemny)
├── tests/
│   └── Run-Tests.ps1         # Testy automatyczne logiki i stylów WPF
└── src/
    ├── Program.cs            # Punkt wejścia [STAThread] i atrybuty wersji EXE
    ├── app.ico               # Wielorozdzielcza ikona (16, 32, 48, 64, 256 px)
    ├── Localization.cs       # Słownik tłumaczeń PL / EN
    ├── Models.cs             # Modele: VideoFileItem, FolderTreeNode, ScanResult, AppSettings
    ├── ThemeManager.cs       # AppInfo.Version, palety Light/Dark, szablony WPF
    ├── MetadataHelper.cs     # Odczyt modelu urządzenia z metadanych wideo
    ├── ThumbnailHelper.cs    # Natywne pobieranie miniaturek z Windows Shell
    ├── ImporterService.cs    # Skanowanie, MD5, stan importu, szablony nazw, kopiowanie i settings.ini
    ├── SettingsWindow.cs     # Okno konfiguracji (⚙)
    └── MainWindow.cs         # Główne okno aplikacji
```

---

## 4. Pliki konfiguracyjne i stanu

- **Ustawienia aplikacji:** `%LocalAppData%\VideoImporter\settings.ini`
  - przechowuje: `SourceDir`, `DestDir`, `DarkMode`, `AutoScanOnStartup`, `SkipAlreadyImported`, `VerifyByChecksum`, `SkipPhotos`, `VideoExtensions`, `EnableCustomFileName`, `FileNameTemplate`, `CardWidth`, `Language`.
- **Stan importu w katalogu docelowym:** `<katalog_docelowy>\.video_import_state.tsv` (plik z atrybutem `Hidden`)
  - format kolumn (rozdzielanych tabulatorem):
    `OriginalFileName \t FileSize \t LastWriteTicksUtc \t RelativeTargetDir \t TargetFileName \t FileHash \t ImportedAtUtc`

---

## 5. Jak zbudować projekt

Zamknij działające okno `VideoImporter.exe` (jeśli jest otwarte), a następnie uruchom w PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Skrypt skompiluje wszystkie pliki z `src\` do pojedynczego pliku `VideoImporter.exe` z osadzoną ikoną `src\app.ico`.

---

## 6. Testy automatyczne

Aby uruchomić zestaw testów automatycznych (kompiluje aktualny kod z `src\` do katalogu tymczasowego, działa nawet przy otwartym `VideoImporter.exe`):

```powershell
powershell -ExecutionPolicy Bypass -File .\tests\Run-Tests.ps1
```

---

## 7. Historia wersji

- **v1.0.0** — podstawowy importer wideo (bez zdjęć), struktura `RRRR/RRRR-MM/RRRR-MM-DD`, miniaturki, drzewo w prawym panelu.
- **v1.1.0** — tryb ciemny, okno konfiguracji (`⚙`), zapamiętywanie ustawień i wersjonowanie.
- **v1.2.0** — własna ikona aplikacji (`app.ico`), zmiana nazw wg szablonu z odczytem urządzenia z metadanych.
- **v1.3.0** — weryfikacja duplikatów po sumie kontrolnej oraz poprawki kontrolek trybu ciemnego (`Button`, `TextBox`).
- **v1.4.0** — ukryty plik stanu `.video_import_state.tsv` w katalogu docelowym, dwuetapowe skanowanie, poprawiony `ComboBox` w trybie ciemnym.
- **v1.5.0** — przełączenie opcjonalnej weryfikacji sum kontrolnych na szybsze `MD5`.
- **v1.6.0** — znacznik `MD5 ✓` w ramce oraz możliwość zaznaczenia już istniejącego pliku do ponownego importu z usunięciem poprzedniego.
- **v1.7.0** — zmiana przycisku na `Importuj`, widoczny status `MD5 ✓` / `MD5: brak`, suwak skalowania ramek (`Rozmiar:`).
- **v1.7.1** — poprawione style `ScrollBar` i `ProgressBar` w trybie ciemnym.
- **v1.8.0–v1.8.2** — wielokrotne zaznaczanie kafelków (`Ctrl`/`Shift`), okno podsumowania zawsze na wierzchu w trybie ciemnym, informacja o licencji.
- **v1.9.0–v1.9.2** — pełna lokalizacja **Polski / English**, informacja o autorze (`Jacek Markiewicz`, `www.jacekmarkiewicz.pl`), licencja Freeware z zakazem odsprzedaży, okno „O programie” po kliknięciu wersji.
- **v1.10.0** — szybki wybór karty SD / dysku wymiennego (`SD ▾`), otwieranie klipu po dwukliku na miniaturce, zrzuty ekranu w `README.md` oraz GitHub Actions CI (`.github/workflows/ci.yml`).

---

## 8. Licencja

Projekt jest udostępniony na **Licencji Freeware z zakazem odsprzedaży** — każdy może używać programu za darmo zarówno do celów prywatnych, jak i komercyjnych, natomiast sprzedaż i odpłatne udostępnianie samego oprogramowania przez osoby trzecie są zabronione. Szczegóły w pliku [LICENSE](LICENSE).
