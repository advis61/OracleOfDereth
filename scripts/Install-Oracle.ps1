[CmdletBinding()]
param(
    [string]$SourceBin = (Join-Path $PSScriptRoot '..\bin\net48'),
    [string]$Destination = "C:\Games\Asheron's Call\Decal Plugins\Oracle of Dereth",
    [string]$BackupRoot = (Join-Path $PSScriptRoot '..\artifacts'),
    [switch]$Enable
)

$ErrorActionPreference = 'Stop'
$pluginKey = 'SOFTWARE\Decal\Plugins\{153809C7-5D30-12E1-8730-11111104AC1E}'
$names = @('OracleOfDereth.dll', 'OracleOfDereth.pdb', 'OracleOfDereth.Loader.dll', 'OracleOfDereth.Loader.pdb')
$sourcePath = (Resolve-Path -LiteralPath $SourceBin).Path
$destinationPath = [IO.Path]::GetFullPath($Destination)
$backupPath = Join-Path ([IO.Path]::GetFullPath($BackupRoot)) ('install-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
foreach ($name in $names) {
    if (-not (Test-Path -LiteralPath (Join-Path $sourcePath $name) -PathType Leaf)) { throw "Build output is missing: $name" }
    $target = Join-Path $destinationPath $name
    if (Test-Path -LiteralPath $target) {
        if ((Get-FileHash -LiteralPath $target).Hash -ne (Get-FileHash -LiteralPath (Join-Path $sourcePath $name)).Hash) {
            # Fail before changing anything if a client still locks an old direct-loaded DLL.
            $probe = [IO.File]::Open($target, [IO.FileMode]::Open, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
            $probe.Dispose()
        }
    }
}

function Get-SettingsSnapshot {
    $settingsPath = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Decal Plugins\Oracle of Dereth'
    if (Test-Path -LiteralPath $settingsPath) {
        @(Get-ChildItem -LiteralPath $settingsPath -File -Recurse | Sort-Object FullName | ForEach-Object {
            [pscustomobject]@{ Path = $_.FullName; SHA256 = (Get-FileHash -LiteralPath $_.FullName).Hash }
        })
    }
}

$base = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry32)
try {
    $existing = $base.OpenSubKey($pluginKey, $true)
    $keyExisted = $null -ne $existing
    $values = @()
    $enabled = 1
    if ($existing) {
        try {
            $values = @(foreach ($valueName in $existing.GetValueNames()) {
                [pscustomobject]@{ Name = $valueName; Kind = $existing.GetValueKind($valueName).ToString(); Value = $existing.GetValue($valueName, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames) }
            })
            if ($existing.GetValueNames() -contains 'Enabled') { $enabled = [int]$existing.GetValue('Enabled') }
        } finally { $existing.Dispose() }
    }
    $enabledBefore = $enabled
    if ($Enable) { $enabled = 1 }
    New-Item -ItemType Directory -Path $backupPath -Force | Out-Null
    $files = @(foreach ($name in $names) {
        $target = Join-Path $destinationPath $name
        $existed = Test-Path -LiteralPath $target -PathType Leaf
        if ($existed) { Copy-Item -LiteralPath $target -Destination (Join-Path $backupPath $name) }
        [pscustomobject]@{ Name = $name; Existed = $existed; BeforeSHA256 = $(if ($existed) { (Get-FileHash -LiteralPath $target).Hash } else { $null }); InstalledSHA256 = (Get-FileHash -LiteralPath (Join-Path $sourcePath $name)).Hash }
    })
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Rollback-Oracle.ps1') -Destination $backupPath
    $receipt = [ordered]@{
        Schema = 1; CreatedUtc = [DateTime]::UtcNow.ToString('o'); Destination = $destinationPath
        SourceBin = $sourcePath; RegistryKey = $pluginKey; RegistryKeyExisted = $keyExisted
        RegistryValues = $values; EnabledBefore = $enabledBefore; InstalledEnabled = $enabled; Files = $files
        SettingsBefore = @(Get-SettingsSnapshot); SettingsAfter = @(); SettingsUnchanged = $false
        PluginVersion = [Reflection.AssemblyName]::GetAssemblyName((Join-Path $sourcePath 'OracleOfDereth.dll')).Version.ToString()
        LoaderVersion = [Reflection.AssemblyName]::GetAssemblyName((Join-Path $sourcePath 'OracleOfDereth.Loader.dll')).Version.ToString()
        State = 'backed-up'; LiveAcceptance = $false
    }
    $receiptFile = Join-Path $backupPath 'installation.json'
    $receipt | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $receiptFile -Encoding UTF8
    try {
        New-Item -ItemType Directory -Path $destinationPath -Force | Out-Null
        foreach ($name in $names) {
            $target = Join-Path $destinationPath $name
            $source = Join-Path $sourcePath $name
            if ((Test-Path -LiteralPath $target) -and (Get-FileHash -LiteralPath $target).Hash -eq (Get-FileHash -LiteralPath $source).Hash) { continue }
            $temporary = Join-Path $destinationPath ('.oracle-install-' + [Guid]::NewGuid().ToString('N') + '.tmp')
            try {
                Copy-Item -LiteralPath $source -Destination $temporary
                if (Test-Path -LiteralPath $target) { [IO.File]::Replace($temporary, $target, $null) }
                else { [IO.File]::Move($temporary, $target) }
            } finally { if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary } }
            if ((Get-FileHash -LiteralPath $target).Hash -ne (Get-FileHash -LiteralPath $source).Hash) { throw "Installed hash mismatch: $name" }
        }
        $registration = $base.CreateSubKey($pluginKey)
        try {
            $registration.SetValue('', 'Oracle Of Dereth', [Microsoft.Win32.RegistryValueKind]::String)
            $registration.SetValue('Enabled', $enabled, [Microsoft.Win32.RegistryValueKind]::DWord)
            $registration.SetValue('Assembly', 'OracleOfDereth.Loader.dll', [Microsoft.Win32.RegistryValueKind]::String)
            $registration.SetValue('Object', 'OracleOfDereth.LoaderCore', [Microsoft.Win32.RegistryValueKind]::String)
            $registration.SetValue('Path', $destinationPath, [Microsoft.Win32.RegistryValueKind]::String)
            $registration.SetValue('Surrogate', '{71A69713-6593-47EC-0002-0000000DECA1}', [Microsoft.Win32.RegistryValueKind]::String)
        } finally { $registration.Dispose() }
        $receipt.SettingsAfter = @(Get-SettingsSnapshot)
        $receipt.SettingsUnchanged = ($receipt.SettingsBefore | ConvertTo-Json -Compress -Depth 5) -eq ($receipt.SettingsAfter | ConvertTo-Json -Compress -Depth 5)
        $receipt.State = 'installed'
        $receipt | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $receiptFile -Encoding UTF8
    } catch {
        $installError = $_
        & (Join-Path $backupPath 'Rollback-Oracle.ps1') -Receipt $receiptFile
        throw $installError
    }
    [pscustomobject]@{ Installed = $destinationPath; Version = $receipt.PluginVersion; Enabled = $enabled; SettingsUnchanged = $receipt.SettingsUnchanged; Receipt = $receiptFile; Rollback = (Join-Path $backupPath 'Rollback-Oracle.ps1') }
} finally { $base.Dispose() }
