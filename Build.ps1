# SPDX-License-Identifier: GPL-3.0-only
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Game)
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$managed = Join-Path $Game 'ravenfield_Data\Managed'
$refs = @((Join-Path $Game 'BepInEx\core\BepInEx.dll'),(Join-Path $Game 'BepInEx\core\0Harmony.dll'))
foreach ($name in 'netstandard','Assembly-CSharp','UnityEngine','UnityEngine.CoreModule','UnityEngine.PhysicsModule','UnityEngine.AnimationModule','UnityEngine.AudioModule','AstarPathfindingProject') {
    $refs += Join-Path $managed ($name + '.dll')
}
foreach ($dep in @($compiler) + $refs) {
    if (!(Test-Path -LiteralPath $dep -PathType Leaf)) { throw "Missing dependency $dep" }
}
$dest = Join-Path $PSScriptRoot 'BepInEx\plugins\RavenfieldMotionFix'
[IO.Directory]::CreateDirectory($dest) | Out-Null
$flags = @('/nologo','/target:library','/optimize+','/warnaserror+','/codepage:65001') + @($refs | ForEach-Object { "/reference:$_" })
& $compiler @flags "/out:$dest\RavenfieldMotionFix.dll" (Join-Path $PSScriptRoot 'MotionFix.cs') (Join-Path $PSScriptRoot 'Infantry.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
Get-Item -LiteralPath (Join-Path $dest 'RavenfieldMotionFix.dll') | Select-Object FullName,Length
