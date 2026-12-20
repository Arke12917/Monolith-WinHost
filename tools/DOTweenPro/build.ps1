# Builds DOTweenPro.dll and DOTweenPro.Scripts.dll from the two .cs files next to this script.
# Usage: build.ps1 -Managed <BBWinHost_Data\Managed of an install> -Out <output dir>
# The Managed folder supplies mscorlib, UnityEngine*, DOTween*, Unity.TextMeshPro: the output only links against what
# the game already ships. Needs Visual Studio 2022's Roslyn (csc.exe); the path below is the Community default.
param(
    [Parameter(Mandatory = $true)][string]$Managed,
    [Parameter(Mandatory = $true)][string]$Out
)
$ErrorActionPreference = "Stop"
$csc = "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe"
$netstandard = "C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8\Facades\netstandard.dll"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
New-Item -ItemType Directory -Force $Out | Out-Null

$common = @("/nologo", "/noconfig", "/nostdlib+", "/target:library", "/optimize+", "/debug-", "/nowarn:1701,1702",
    "/r:$Managed\mscorlib.dll", "/r:$netstandard", "/r:$Managed\System.dll", "/r:$Managed\System.Core.dll",
    "/r:$Managed\UnityEngine.dll", "/r:$Managed\UnityEngine.CoreModule.dll", "/r:$Managed\UnityEngine.PhysicsModule.dll",
    "/r:$Managed\UnityEngine.Physics2DModule.dll", "/r:$Managed\UnityEngine.UIModule.dll", "/r:$Managed\UnityEngine.UI.dll",
    "/r:$Managed\UnityEngine.AudioModule.dll",
    "/r:$Managed\DOTween.dll", "/r:$Managed\DOTween.Modules.dll")

# 1. DOTweenPro.dll (base component, visual manager, path, spiral plugin)
& $csc @common "/out:$Out\DOTweenPro.dll" "$here\DOTweenPro.cs"
if ($LASTEXITCODE -ne 0) { throw "DOTweenPro.dll failed to compile" }

# 2. DOTweenPro.Scripts.dll (DOTweenAnimation) links against the DLL built above and TextMeshPro
& $csc @common "/r:$Out\DOTweenPro.dll" "/r:$Managed\Unity.TextMeshPro.dll" "/out:$Out\DOTweenPro.Scripts.dll" "$here\DOTweenProScripts.cs"
if ($LASTEXITCODE -ne 0) { throw "DOTweenPro.Scripts.dll failed to compile" }
Get-ChildItem $Out -Filter "DOTweenPro*.dll" | Select-Object Name, Length
