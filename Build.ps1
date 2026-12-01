param(
    [string]$OutputDirectory = 'C:\DN\Codex'
)

$ErrorActionPreference = 'Stop'
$compiler = Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}

New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$output = Join-Path $OutputDirectory 'AdiIRC Composer.exe'
$wpf = Join-Path (Split-Path -Parent $compiler) 'WPF'
$icon = Join-Path $PSScriptRoot 'AdiIRC.ico'
& $compiler /nologo /target:winexe /optimize+ /codepage:65001 "/out:$output" `
    "/win32icon:$icon" "/resource:$icon,AdiIRC.ico" `
    "/reference:$wpf\WindowsBase.dll" "/reference:$wpf\PresentationCore.dll" `
    "/reference:$wpf\PresentationFramework.dll" /reference:System.Xaml.dll `
    (Join-Path $PSScriptRoot 'Composer.cs') (Join-Path $PSScriptRoot 'AdiIrc.cs')
if ($LASTEXITCODE -ne 0) {
    throw "Compiler exited with code $LASTEXITCODE."
}
Get-Item -LiteralPath $output
