# Compatibility entry point for older local build commands. Packaging now happens
# after both plugin and loader have been built by the solution.
[CmdletBinding()]
param([string]$NuGetPackageRoot, [string]$SolutionDir, [string]$ProjectDir)

$buildScript = Join-Path $PSScriptRoot '..\..\scripts\Build-Oracle.ps1'
$arguments = @{}
if ($NuGetPackageRoot) {
    $candidate = Join-Path $NuGetPackageRoot 'nsis-tool\3.0.8\tools\makensis.exe'
    if (Test-Path -LiteralPath $candidate) { $arguments.MakeNsisPath = $candidate }
}
& $buildScript @arguments
