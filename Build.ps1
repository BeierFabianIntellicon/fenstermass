param([switch]$Installer, [string]$InnoCompiler)
$ErrorActionPreference = 'Stop'
$runtime = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $runtime 'WPF'
Push-Location $PSScriptRoot
try {
    [IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot 'dist')) | Out-Null
    $sources = Get-ChildItem -LiteralPath 'src' -Filter '*.cs' | ForEach-Object FullName
    & (Join-Path $runtime 'csc.exe') /nologo /target:winexe /optimize+ /platform:x64 /codepage:65001 /out:dist\Fenstermass.exe /win32manifest:src\Fenstermass.manifest /win32icon:assets\Fenstermass.ico /resource:src\MainWindow.xaml,MainWindow.xaml /resource:assets\Fenstermass.png,AppIcon.png /r:$wpf\WindowsBase.dll /r:$wpf\PresentationFramework.dll /r:$wpf\PresentationCore.dll /r:System.Xaml.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll $sources
    if ($LASTEXITCODE) { throw "C#-Compilerfehler $LASTEXITCODE" }
    if ($Installer) {
        if (!$InnoCompiler) {
            $cmd = Get-Command ISCC.exe -ErrorAction SilentlyContinue
            $locations = @($cmd.Source, "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe")
            $InnoCompiler = $locations | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
        }
        if (!$InnoCompiler) { throw 'Inno Setup 6 installieren oder -InnoCompiler mit dem Pfad zu ISCC.exe angeben.' }
        & $InnoCompiler '/Qp' 'installer\Fenstermass.iss'
        if ($LASTEXITCODE) { throw "Inno-Setup-Fehler $LASTEXITCODE" }
    }
} finally { Pop-Location }
