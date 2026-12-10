[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release',
    [string]$MakeNsisPath,
    [string]$DotnetPath = 'dotnet',
    [switch]$NoRestore,
    [switch]$SkipTests,
    [switch]$SkipInstaller
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$solutionPath = Join-Path $repoRoot 'OracleOfDereth.sln'
$binaryPath = Join-Path $repoRoot 'bin\net48'

# The .NET Framework build does not use SDK workloads or ASP.NET development
# certificates. Suppress unrelated SDK initialization, restoring the caller's
# environment even if build, tests, or packaging fails.
$environmentNames = @('MSBuildEnableWorkloadResolver', 'DOTNET_GENERATE_ASPNET_CERTIFICATE',
    'DOTNET_SKIP_FIRST_TIME_EXPERIENCE', 'DOTNET_CLI_TELEMETRY_OPTOUT')
$savedEnvironment = @{}
foreach ($name in $environmentNames) {
    $savedEnvironment[$name] = [Environment]::GetEnvironmentVariable($name, 'Process')
}
try {
    $env:MSBuildEnableWorkloadResolver = 'false'
    $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
    $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'

$buildArguments = @('build', $solutionPath, '--configuration', $Configuration,
    '--nologo', '-p:Deterministic=true')
if ($NoRestore) { $buildArguments += '--no-restore' }
& $DotnetPath @buildArguments
if ($LASTEXITCODE -ne 0) { throw "Oracle solution build failed (exit $LASTEXITCODE)." }

foreach ($fileName in 'OracleOfDereth.dll', 'OracleOfDereth.pdb',
        'OracleOfDereth.Loader.dll', 'OracleOfDereth.Loader.pdb') {
    if (-not (Test-Path -LiteralPath (Join-Path $binaryPath $fileName))) {
        throw "Build output missing: $fileName"
    }
}

if (-not $SkipTests) {
    $testsPath = Join-Path $repoRoot "OracleOfDereth.Tests\bin\$Configuration\net48\OracleOfDereth.Tests.exe"
    & $testsPath
    if ($LASTEXITCODE -ne 0) { throw "Oracle tests failed (exit $LASTEXITCODE)." }
    $loaderTestsPath = Join-Path $repoRoot "OracleOfDereth.Loader.Tests\bin\$Configuration\net48\OracleOfDereth.Loader.Tests.exe"
    & $loaderTestsPath
    if ($LASTEXITCODE -ne 0) { throw "Oracle hot reload tests failed (exit $LASTEXITCODE)." }
}

if (-not $SkipInstaller) {
    if (-not $MakeNsisPath) {
        $nsisCommand = Get-Command makensis.exe -ErrorAction SilentlyContinue
        if ($nsisCommand) { $MakeNsisPath = $nsisCommand.Source }
    }
    if (-not $MakeNsisPath) {
        $nsisCandidates = @(Join-Path $repoRoot '.build\nsis\tools\makensis.exe')
        foreach ($programRoot in @(${env:ProgramFiles(x86)}, $env:ProgramFiles)) {
            if ($programRoot) { $nsisCandidates += Join-Path $programRoot 'NSIS\makensis.exe' }
        }
        $nugetRoot = $env:NUGET_PACKAGES
        if (-not $nugetRoot) { $nugetRoot = Join-Path $env:USERPROFILE '.nuget\packages' }
        $nsisPackageRoot = Join-Path $nugetRoot 'nsis-tool'
        if (Test-Path -LiteralPath $nsisPackageRoot) {
            $nsisCandidates += Get-ChildItem -LiteralPath $nsisPackageRoot -Directory |
                Sort-Object Name -Descending | ForEach-Object { Join-Path $_.FullName 'tools\makensis.exe' }
        }
        $MakeNsisPath = $nsisCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    }
    if (-not $MakeNsisPath -or -not (Test-Path -LiteralPath $MakeNsisPath)) {
        throw 'NSIS was not found. Install NSIS or pass -MakeNsisPath; binaries and tests are already built.'
    }
    $installerPath = Join-Path $repoRoot 'OracleOfDereth\installer.nsi'
    & $MakeNsisPath "/DBUILDPATH=$binaryPath" $installerPath
    if ($LASTEXITCODE -ne 0) { throw "Oracle installer build failed (exit $LASTEXITCODE)." }
}

Get-ChildItem -LiteralPath $binaryPath -File |
    Where-Object Name -match '^OracleOfDereth(\.Loader)?\.(dll|pdb)$' |
    Select-Object Name, Length, FullName
}
finally {
    foreach ($name in $environmentNames) {
        [Environment]::SetEnvironmentVariable($name, $savedEnvironment[$name], 'Process')
    }
}
