$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"

if (-not (Test-Path $csc)) {
    throw "Nie znaleziono kompilatora C#: $csc"
}

$tempDir = Join-Path $env:TEMP ("VideoImporter_Tests_" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $tempDir -Force | Out-Null
$testExe = Join-Path $tempDir "VideoImporter.TestAssembly.exe"

$passed = 0
$failed = 0

function Assert-True([bool]$condition, [string]$message) {
    if (-not $condition) {
        throw "ASSERTION FAILED: $message"
    }
}

function Run-Test([string]$name, [scriptblock]$body) {
    try {
        & $body
        Write-Host ("[PASS] " + $name) -ForegroundColor Green
        $script:passed++
    } catch {
        Write-Host ("[FAIL] " + $name + " -> " + $_.Exception.Message) -ForegroundColor Red
        $script:failed++
    }
}

try {
    # Compile current src/ into temporary test assembly (works even when VideoImporter.exe is running)
    $sources = @(
        (Join-Path $repoRoot "src\Localization.cs"),
        (Join-Path $repoRoot "src\Models.cs"),
        (Join-Path $repoRoot "src\ThemeManager.cs"),
        (Join-Path $repoRoot "src\MetadataHelper.cs"),
        (Join-Path $repoRoot "src\ImporterService.cs"),
        (Join-Path $repoRoot "src\ThumbnailHelper.cs"),
        (Join-Path $repoRoot "src\SettingsWindow.cs"),
        (Join-Path $repoRoot "src\MainWindow.cs"),
        (Join-Path $repoRoot "src\Program.cs")
    )

    & $csc /nologo /target:winexe /optimize+ /platform:anycpu /out:$testExe `
        /r:"$wpfDir\PresentationFramework.dll" /r:"$wpfDir\PresentationCore.dll" `
        /r:"$wpfDir\WindowsBase.dll" /r:"System.Xaml.dll" /r:"System.Drawing.dll" `
        /r:"System.Windows.Forms.dll" $sources

    if ($LASTEXITCODE -ne 0) {
        throw "Kompilacja testowa nie powiodła się (kod $LASTEXITCODE)."
    }

    Add-Type -AssemblyName PresentationFramework
    [Reflection.Assembly]::LoadFile($testExe) | Out-Null

    Run-Test "1. Pomijanie zdjęć i rozpoznawanie filmów oraz struktury RRRR/RRRR-MM/RRRR-MM-DD" {
        $caseRoot = Join-Path $tempDir "case1"
        $src = Join-Path $caseRoot "SD\DCIM"
        $dst = Join-Path $caseRoot "Archive"
        New-Item -ItemType Directory -Path $src, $dst -Force | Out-Null

        $v1 = Join-Path $src "CLIP001.MP4"
        $v2 = Join-Path $src "CLIP002.MOV"
        $p1 = Join-Path $src "IMG_001.JPG"
        $p2 = Join-Path $src "IMG_002.CR3"
        [IO.File]::WriteAllBytes($v1, [byte[]](1..100))
        [IO.File]::WriteAllBytes($v2, [byte[]](1..200))
        [IO.File]::WriteAllBytes($p1, [byte[]](1..50))
        [IO.File]::WriteAllBytes($p2, [byte[]](1..60))
        [IO.File]::SetLastWriteTime($v1, (Get-Date -Year 2026 -Month 12 -Day 24 -Hour 10 -Minute 15 -Second 0))
        [IO.File]::SetLastWriteTime($v2, (Get-Date -Year 2026 -Month 11 -Day 5 -Hour 18 -Minute 30 -Second 0))

        $settings = New-Object VideoImporter.AppSettings
        $scan = [VideoImporter.ImporterService]::Scan($src, $dst, $settings, [System.Threading.CancellationToken]::None)
        Assert-True ($scan.Videos.Count -eq 2) "Oczekiwano 2 plików wideo"
        Assert-True ($scan.NewCount -eq 2) "Oczekiwano 2 nowych plików"
        Assert-True ($scan.SkippedPhotosCount -eq 2) "Oczekiwano 2 pominiętych zdjęć"

        $imp = [VideoImporter.ImporterService]::ImportFiles($scan.Videos, $dst, $false, $null, $null, [System.Threading.CancellationToken]::None)
        Assert-True ($imp -eq 2) "Oczekiwano 2 zaimportowanych plików"
        Assert-True (Test-Path (Join-Path $dst "2026\2026-12\2026-12-24\CLIP001.MP4")) "Brak pliku w strukturze 2026-12-24"
        Assert-True (Test-Path (Join-Path $dst "2026\2026-11\2026-11-05\CLIP002.MOV")) "Brak pliku w strukturze 2026-11-05"
    }

    Run-Test "2. Szablon zmiany nazwy z urządzeniem i bez metadanych urządzenia" {
        $s = New-Object VideoImporter.AppSettings
        $s.EnableCustomFileName = $true
        $s.FileNameTemplate = "{rok}-{miesiac}-{dzien}_{urzadzenie}_{oryginalna}"
        $dt = Get-Date -Year 2026 -Month 12 -Day 24 -Hour 10 -Minute 0 -Second 0

        $withDev = [VideoImporter.ImporterService]::BuildTargetFileName("CLIP001.MP4", $dt, "GoPro HERO12", $s)
        $noDev = [VideoImporter.ImporterService]::BuildTargetFileName("CLIP001.MP4", $dt, "", $s)
        Assert-True ($withDev -eq "2026-12-24_GoPro_HERO12_CLIP001.MP4") "Niepoprawna nazwa z urządzeniem: $withDev"
        Assert-True ($noDev -eq "2026-12-24_CLIP001.MP4") "Niepoprawna nazwa bez urządzenia: $noDev"
    }

    Run-Test "3. Ukryty plik stanu .video_import_state.tsv w katalogu docelowym i szybkie pomijanie" {
        $caseRoot = Join-Path $tempDir "case3"
        $src = Join-Path $caseRoot "SD"
        $dst = Join-Path $caseRoot "Archive"
        New-Item -ItemType Directory -Path $src, $dst -Force | Out-Null

        $v1 = Join-Path $src "A.MP4"
        [IO.File]::WriteAllBytes($v1, [byte[]](1..100))
        [IO.File]::SetLastWriteTime($v1, (Get-Date -Year 2026 -Month 12 -Day 24 -Hour 10 -Minute 0 -Second 0))

        $s = New-Object VideoImporter.AppSettings
        $s.VerifyByChecksum = $false

        $scan1 = [VideoImporter.ImporterService]::Scan($src, $dst, $s, [System.Threading.CancellationToken]::None)
        Assert-True ([string]::IsNullOrEmpty($scan1.Videos[0].FileHash)) "Etap 1 nie powinien liczyć MD5"
        [VideoImporter.ImporterService]::ImportFiles($scan1.Videos, $dst, $false, $null, $null, [System.Threading.CancellationToken]::None) | Out-Null

        $statePath = Join-Path $dst ".video_import_state.tsv"
        Assert-True (Test-Path $statePath) "Brak pliku stanu .video_import_state.tsv"
        $attrs = (Get-Item $statePath -Force).Attributes
        Assert-True (($attrs -band [IO.FileAttributes]::Hidden) -ne 0) "Plik stanu nie ma atrybutu Hidden"

        $scan2 = [VideoImporter.ImporterService]::Scan($src, $dst, $s, [System.Threading.CancellationToken]::None)
        Assert-True ($scan2.NewCount -eq 0 -and $scan2.AlreadyImportedCount -eq 1) "Ponowny skan powinien pominąć plik ze stanu"
    }

    Run-Test "4. Weryfikacja MD5 (Etap 2) wykrywa duplikat pod inną nazwą i różną zawartość pod tą samą nazwą" {
        $caseRoot = Join-Path $tempDir "case4"
        $src = Join-Path $caseRoot "SD"
        $dst = Join-Path $caseRoot "Archive"
        New-Item -ItemType Directory -Path $src, $dst -Force | Out-Null

        $dt = Get-Date -Year 2026 -Month 12 -Day 24 -Hour 10 -Minute 0 -Second 0
        $v1 = Join-Path $src "CLIP001.MP4"
        [IO.File]::WriteAllBytes($v1, [byte[]](1..100))
        [IO.File]::SetLastWriteTime($v1, $dt)

        $s = New-Object VideoImporter.AppSettings
        $s.VerifyByChecksum = $true

        $scan1 = [VideoImporter.ImporterService]::Scan($src, $dst, $s, [System.Threading.CancellationToken]::None)
        [VideoImporter.ImporterService]::ImportFiles($scan1.Videos, $dst, $true, $null, $null, [System.Threading.CancellationToken]::None) | Out-Null

        # Kopia o tej samej zawartości pod inną nazwą -> MD5 wykryje duplikat
        $vRenamed = Join-Path $src "OTHER_NAME.MP4"
        [IO.File]::WriteAllBytes($vRenamed, [byte[]](1..100))
        [IO.File]::SetLastWriteTime($vRenamed, $dt)

        # Plik o tej samej nazwie i rozmiarze, ale innej zawartości (i innym czasie) -> nie może zostać pominięty przy MD5
        [IO.File]::WriteAllBytes($v1, [byte[]](101..200))
        [IO.File]::SetLastWriteTime($v1, $dt.AddSeconds(5))

        $scan2 = [VideoImporter.ImporterService]::Scan($src, $dst, $s, [System.Threading.CancellationToken]::None)
        [VideoImporter.ImporterService]::VerifyChecksums($scan2.Videos, $dst, $s, $null, $null, [System.Threading.CancellationToken]::None)

        $otherItem = $scan2.Videos | Where-Object { $_.FileName -eq "OTHER_NAME.MP4" }
        $diffItem = $scan2.Videos | Where-Object { $_.FileName -eq "CLIP001.MP4" }
        Assert-True ($otherItem.Status -eq [VideoImporter.ImportStatus]::AlreadyImported) "Duplikat pod inną nazwą nie został wykryty przez MD5"
        Assert-True ($diffItem.Status -eq [VideoImporter.ImportStatus]::New) "Plik o innej sumie MD5 został błędnie pominięty"
        Assert-True ($otherItem.HasHash -and $otherItem.HashBadgeText -eq "MD5 ✓") "Brak znacznika MD5 ✓"
    }

    Run-Test "5. Ponowny import zaznaczonego pliku już istniejącego usuwa poprzedni i zapisuje ze zmienioną nazwą" {
        $caseRoot = Join-Path $tempDir "case5"
        $src = Join-Path $caseRoot "SD"
        $dst = Join-Path $caseRoot "Archive"
        New-Item -ItemType Directory -Path $src, $dst -Force | Out-Null

        $dt = Get-Date -Year 2026 -Month 12 -Day 24 -Hour 10 -Minute 0 -Second 0
        $v1 = Join-Path $src "CLIP001.MP4"
        [IO.File]::WriteAllBytes($v1, [byte[]](1..100))
        [IO.File]::SetLastWriteTime($v1, $dt)

        $s = New-Object VideoImporter.AppSettings
        $s.VerifyByChecksum = $true
        $s.EnableCustomFileName = $false

        $scan1 = [VideoImporter.ImporterService]::Scan($src, $dst, $s, [System.Threading.CancellationToken]::None)
        [VideoImporter.ImporterService]::ImportFiles($scan1.Videos, $dst, $true, $null, $null, [System.Threading.CancellationToken]::None) | Out-Null

        $oldPath = Join-Path $dst "2026\2026-12\2026-12-24\CLIP001.MP4"
        Assert-True (Test-Path $oldPath) "Brak pliku początkowego"

        $s.EnableCustomFileName = $true
        $s.FileNameTemplate = "{rok}-{miesiac}-{dzien}_{oryginalna}"
        $scan2 = [VideoImporter.ImporterService]::Scan($src, $dst, $s, [System.Threading.CancellationToken]::None)
        $item = $scan2.Videos[0]
        Assert-True ($item.CanSelect -and -not $item.IsSelected) "Istniejący plik powinien być odznaczony i możliwy do zaznaczenia"

        $item.IsSelected = $true
        $imp2 = [VideoImporter.ImporterService]::ImportFiles($scan2.Videos, $dst, $true, $null, $null, [System.Threading.CancellationToken]::None)
        Assert-True ($imp2 -eq 1) "Ponowny import nie zapisał pliku"

        $newPath = Join-Path $dst "2026\2026-12\2026-12-24\2026-12-24_CLIP001.MP4"
        Assert-True (-not (Test-Path $oldPath)) "Poprzedni plik nie został usunięty"
        Assert-True (Test-Path $newPath) "Nowy plik ze zmienioną nazwą nie istnieje"
    }

    Run-Test "6. Inicjalizacja stylów trybu ciemnego (Button, ComboBox, ScrollBar, ProgressBar) i skalowanie ramek" {
        $app = [System.Windows.Application]::Current
        if ($null -eq $app) {
            $app = New-Object System.Windows.Application
        }
        [VideoImporter.ThemeManager]::ApplyTheme($true)
        $mw = New-Object VideoImporter.MainWindow
        $mw.CardWidth = 280
        Assert-True ($mw.ThumbHeight -eq 151) "Niepoprawne skalowanie ThumbHeight"
        Assert-True ($app.Resources.Contains([System.Windows.Controls.Button])) "Brak stylu Button"
        Assert-True ($app.Resources.Contains([System.Windows.Controls.ComboBox])) "Brak stylu ComboBox"
        Assert-True ($app.Resources.Contains([System.Windows.Controls.ProgressBar])) "Brak stylu ProgressBar"
        Assert-True ($app.Resources.Contains([System.Windows.Controls.Primitives.ScrollBar])) "Brak stylu ScrollBar"
    }

    Write-Host ""
    Write-Host ("Podsumowanie: " + $passed + " zaliczonych, " + $failed + " niezaliczonych.") -ForegroundColor Cyan
    if ($failed -gt 0) { exit 1 }
} finally {
    if (Test-Path $tempDir) {
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
