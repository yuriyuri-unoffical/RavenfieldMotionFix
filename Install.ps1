# SPDX-License-Identifier: GPL-3.0-only
[CmdletBinding(SupportsShouldProcess=$true)]
param([Parameter(Mandatory=$true)][string]$BepInExRoot)
$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'BepInEx\plugins\RavenfieldMotionFix\RavenfieldMotionFix.dll'
if (!(Test-Path -LiteralPath $source -PathType Leaf)) { throw 'Extract the complete ZIP or run Build.ps1 first.' }
$root = (Resolve-Path -LiteralPath $BepInExRoot -ErrorAction Stop).ProviderPath
foreach ($dependency in 'core\BepInEx.dll','core\0Harmony.dll') {
    if (!(Test-Path -LiteralPath (Join-Path $root $dependency) -PathType Leaf)) { throw "Missing $dependency. Specify the BepInEx 5 root." }
}
$plugins = Join-Path $root 'plugins'
$dir = Join-Path $plugins 'RavenfieldMotionFix'
$file = Join-Path $dir 'RavenfieldMotionFix.dll'
if (Test-Path -LiteralPath $plugins) {
    $others = @(Get-ChildItem -LiteralPath $plugins -Filter 'RavenfieldMotionFix.dll' -File -Recurse |
        Where-Object { $_.FullName -ne $file })
    if ($others.Length -gt 0) { throw "A different installation already exists at $($others[0].FullName)" }
}
$hash = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
if (Test-Path -LiteralPath $file) {
    if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -eq $hash) { Write-Output "Already installed at $file"; return }
    throw "The existing file was left unchanged. Back it up before replacing it: $file"
}
if ($PSCmdlet.ShouldProcess($file, 'Install Ravenfield Motion Fix')) {
    [IO.Directory]::CreateDirectory($dir) | Out-Null
    [IO.File]::Copy($source,$file,$false)
    if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $hash) { throw 'Copy verification failed.' }
    Write-Output "Installed and verified $file"
}
