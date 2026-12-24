$ErrorActionPreference = "Stop"

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "Nie znaleziono kompilatora C# ($csc)."
}

$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$outExe = Join-Path $PSScriptRoot "VideoImporter.exe"
$iconPath = Join-Path $PSScriptRoot "src\app.ico"

$sources = @(
    (Join-Path $PSScriptRoot "src\Localization.cs"),
    (Join-Path $PSScriptRoot "src\Models.cs"),
    (Join-Path $PSScriptRoot "src\ThemeManager.cs"),
    (Join-Path $PSScriptRoot "src\MetadataHelper.cs"),
    (Join-Path $PSScriptRoot "src\ImporterService.cs"),
    (Join-Path $PSScriptRoot "src\ThumbnailHelper.cs"),
    (Join-Path $PSScriptRoot "src\SettingsWindow.cs"),
    (Join-Path $PSScriptRoot "src\MainWindow.cs"),
    (Join-Path $PSScriptRoot "src\Program.cs")
)

& $csc `
    /nologo `
    /target:winexe `
    /optimize+ `
    /platform:anycpu `
    /win32icon:$iconPath `
    /out:$outExe `
    /r:"$wpfDir\PresentationFramework.dll" `
    /r:"$wpfDir\PresentationCore.dll" `
    /r:"$wpfDir\WindowsBase.dll" `
    /r:"System.Xaml.dll" `
    /r:"System.Drawing.dll" `
    /r:"System.Windows.Forms.dll" `
    $sources

if ($LASTEXITCODE -ne 0) {
    throw "Kompilacja zakończona błędem (kod $LASTEXITCODE)."
}

Write-Host "Zbudowano: $outExe"
