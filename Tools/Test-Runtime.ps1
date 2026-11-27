param([switch]$Visual,[switch]$ArtOnly,[switch]$TraversalOnly)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$executable = Join-Path $projectRoot 'Builds/Windows/RhodesCastlevania.exe'
if (-not (Test-Path -LiteralPath $executable)) { throw 'Build the Windows player first with Tools/Build-Windows.ps1.' }
New-Item -ItemType Directory -Force -Path (Join-Path $projectRoot 'QA') | Out-Null
$logName = if ($ArtOnly) { 'QA/art-review.log' } elseif ($TraversalOnly) { 'QA/traversal.log' } else { 'QA/runtime.log' }
$runtimeArgs = @('-screen-width', '1600', '-screen-height', '900', '-logFile', ('"' + (Join-Path $projectRoot $logName) + '"'), '--smoke-test')
if ($ArtOnly) { $runtimeArgs += '--art-review' }
if ($TraversalOnly) { $runtimeArgs += '--traversal-only' }
if (-not $Visual) { $runtimeArgs += '--skip-capture' }
$testProcess = Start-Process -FilePath $executable -ArgumentList $runtimeArgs -WindowStyle $(if ($Visual) { 'Normal' } else { 'Hidden' }) -PassThru -Wait
Get-Content -LiteralPath (Join-Path $projectRoot $(if ($ArtOnly) { 'QA/art-review-result.txt' } elseif ($TraversalOnly) { 'QA/traversal-result.txt' } else { 'QA/runtime-result.txt' })) -ErrorAction SilentlyContinue
if ($testProcess.ExitCode -ne 0) { throw ('Runtime acceptance failed: ' + $testProcess.ExitCode + '. Inspect QA/runtime.log.') }
