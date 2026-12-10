[CmdletBinding()]
param([string]$Receipt = (Join-Path $PSScriptRoot 'installation.json'))

$ErrorActionPreference = 'Stop'
$receiptPath = (Resolve-Path -LiteralPath $Receipt).Path
$backupPath = Split-Path -Parent $receiptPath
$saved = Get-Content -LiteralPath $receiptPath -Raw | ConvertFrom-Json
$expectedKey = 'SOFTWARE\Decal\Plugins\{153809C7-5D30-12E1-8730-11111104AC1E}'
if ($saved.Schema -ne 1 -or $saved.RegistryKey -ne $expectedKey) { throw 'Unrecognized Oracle installation receipt.' }
$destination = [IO.Path]::GetFullPath([string]$saved.Destination)
$allowed = @('OracleOfDereth.dll', 'OracleOfDereth.pdb', 'OracleOfDereth.Loader.dll', 'OracleOfDereth.Loader.pdb')
foreach ($file in $saved.Files) {
    if ($file.Name -notin $allowed) { throw 'Receipt contains an unexpected file.' }
    $target = Join-Path $destination $file.Name
    if ($file.Existed) {
        $backup = Join-Path $backupPath $file.Name
        if ((Get-FileHash -LiteralPath $backup).Hash -ne $file.BeforeSHA256) { throw "Backup hash mismatch: $($file.Name)" }
    }
    if (Test-Path -LiteralPath $target) {
        $probe = [IO.File]::Open($target, [IO.FileMode]::Open, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
        $probe.Dispose()
    }
}
foreach ($file in $saved.Files) {
    $target = Join-Path $destination $file.Name
    if ($file.Existed) { Copy-Item -LiteralPath (Join-Path $backupPath $file.Name) -Destination $target -Force }
    elseif (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target }
}
$base = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry32)
try {
    if ($saved.RegistryKeyExisted) {
        $key = $base.CreateSubKey($expectedKey)
        try {
            foreach ($name in $key.GetValueNames()) { $key.DeleteValue($name, $false) }
            foreach ($entry in $saved.RegistryValues) {
                $kind = [Microsoft.Win32.RegistryValueKind][Enum]::Parse([Microsoft.Win32.RegistryValueKind], $entry.Kind)
                $value = $entry.Value
                if ($kind -eq [Microsoft.Win32.RegistryValueKind]::DWord) { $value = [int]$value }
                elseif ($kind -eq [Microsoft.Win32.RegistryValueKind]::QWord) { $value = [long]$value }
                elseif ($kind -eq [Microsoft.Win32.RegistryValueKind]::Binary) { $value = [byte[]]$value }
                elseif ($kind -eq [Microsoft.Win32.RegistryValueKind]::MultiString) { $value = [string[]]$value }
                $key.SetValue([string]$entry.Name, $value, $kind)
            }
        } finally { $key.Dispose() }
    } else { $base.DeleteSubKey($expectedKey, $false) }
} finally { $base.Dispose() }
Write-Output "Restored Oracle files and Decal registration from $receiptPath"
