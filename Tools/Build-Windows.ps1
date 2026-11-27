param([string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3c1\Editor\Unity.exe')
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not (Test-Path -LiteralPath $UnityEditor)) { throw 'Unity Editor not found. Pass its path using -UnityEditor.' }
New-Item -ItemType Directory -Force -Path (Join-Path $projectRoot 'Logs') | Out-Null
$unityArgs = @('-batchmode', '-nographics', '-projectPath', ('"' + $projectRoot + '"'), '-executeMethod', 'Rhodes.Editor.ProjectBuilder.Build', '-logFile', ('"' + (Join-Path $projectRoot 'Logs/build.log') + '"'))
$buildProcess = Start-Process -FilePath $UnityEditor -ArgumentList $unityArgs -WindowStyle Hidden -PassThru -Wait
if ($buildProcess.ExitCode -ne 0) { Get-Content -LiteralPath (Join-Path $projectRoot 'Logs/build.log') -Tail 45; throw ('Unity build failed: ' + $buildProcess.ExitCode) }
$executable = Join-Path $projectRoot 'Builds/Windows/RhodesCastlevania.exe'
if (-not (Test-Path -LiteralPath $executable)) { throw 'Unity did not produce an executable. Check Logs/build.log.' }
Write-Output ('Build ready: ' + $executable)
