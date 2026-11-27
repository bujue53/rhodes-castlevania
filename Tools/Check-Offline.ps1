$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$env:DOTNET_CLI_HOME = Join-Path $projectRoot 'QA/.dotnet'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
Push-Location -LiteralPath $projectRoot
try {
    dotnet build Tools/CompileCheck.csproj --configfile Tools/NuGet.Config --nologo -v minimal
    if ($LASTEXITCODE -ne 0) { throw 'Unity source compilation failed.' }
    dotnet restore Tools/OfflineTests.csproj --configfile Tools/NuGet.Config --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Offline test restore failed.' }
    dotnet run --no-restore --project Tools/OfflineTests.csproj --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Offline acceptance failed.' }
    python Tools/check_level.py
    if ($LASTEXITCODE -ne 0) { throw 'Level layout acceptance failed.' }
} finally { Pop-Location }
