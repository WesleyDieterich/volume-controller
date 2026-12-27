$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

$root = $PSScriptRoot
$releaseDir = Join-Path $root "Release"
$appOutDir = Join-Path $releaseDir "app"
$appExe = Join-Path $appOutDir "VolumeController.exe"
$installerSrc = Join-Path $root "Installer\SetupProgram.cs"
$installerExe = Join-Path $releaseDir "Instalar-VolumeController.exe"
$zipPath = Join-Path $releaseDir "VolumeController-1.0.0-Windows.zip"
$cscPath = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path $cscPath)) {
    throw "Compilador C# (.NET Framework) nao encontrado em $cscPath"
}

if (Test-Path $appOutDir) {
    Remove-Item -Recurse -Force $appOutDir
}
New-Item -ItemType Directory -Force -Path $appOutDir | Out-Null

Write-Host "1/3 Compilando VolumeController.exe (Release nativa .NET Framework 4.x)..."
& $cscPath `
    /nologo `
    /optimize+ `
    /target:winexe `
    /out:$appExe `
    /reference:System.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    /reference:System.Runtime.Serialization.dll `
    (Join-Path $root "AssemblyInfo.cs") `
    (Join-Path $root "AppSettings.cs") `
    (Join-Path $root "CoreAudioVolumeService.cs") `
    (Join-Path $root "WindowsStartupManager.cs") `
    (Join-Path $root "PasswordPromptForm.cs") `
    (Join-Path $root "MainForm.cs") `
    (Join-Path $root "Program.cs")

if ($LASTEXITCODE -ne 0) {
    throw "Falha ao compilar VolumeController.exe."
}

Write-Host "2/3 Compilando Instalar-VolumeController.exe..."
& $cscPath `
    /nologo `
    /optimize+ `
    /target:winexe `
    /out:$installerExe `
    /reference:System.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    $installerSrc

if ($LASTEXITCODE -ne 0) {
    throw "Falha ao compilar o instalador."
}

Write-Host "3/3 Gerando pacote ZIP portatil..."
if (Test-Path $zipPath) {
    Remove-Item -Force $zipPath
}
Compress-Archive -Path $installerExe, $appOutDir -DestinationPath $zipPath -CompressionLevel Optimal

Write-Host "Release final pronta em: $releaseDir"
