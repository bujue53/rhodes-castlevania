param([string]$Compiler = (Join-Path $PSScriptRoot '../QA/.release-tools/InnoSetup/ISCC.exe'))
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path -Parent $PSScriptRoot
if (-not (Test-Path -LiteralPath $Compiler)) { throw 'Pass -Compiler pointing to an official Inno Setup 6.5+ ISCC.exe.' }
if (-not (Test-Path -LiteralPath (Join-Path $taskRoot 'Builds/Windows/PLAYING.txt'))) { throw 'Copy docs/PLAYING.md into Builds/Windows/PLAYING.txt before packaging.' }
& $Compiler (Join-Path $PSScriptRoot 'Installer.iss')
if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed.' }
