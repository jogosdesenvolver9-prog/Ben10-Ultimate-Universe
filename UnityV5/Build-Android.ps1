[CmdletBinding()]
param(
    [string]$UnityEditor = $env:UNITY_EDITOR_PATH
)

$ErrorActionPreference = "Stop"
$ProjectPath = (Resolve-Path $PSScriptRoot).Path
$BuildDirectory = Join-Path $ProjectPath "Build/Android"
$ApkPath = Join-Path $BuildDirectory "BEN10_ULTIMATE_OMNITRIX_V5.0.apk"
$LogPath = Join-Path $BuildDirectory "v5-android-build.log"

if ([string]::IsNullOrWhiteSpace($UnityEditor)) {
    throw "Set UNITY_EDITOR_PATH to the full path of Unity.exe (Unity 6.3 LTS)."
}
if (-not (Test-Path -LiteralPath $UnityEditor -PathType Leaf)) {
    throw "Unity Editor executable not found: $UnityEditor"
}

New-Item -ItemType Directory -Force -Path $BuildDirectory | Out-Null
if (Test-Path -LiteralPath $ApkPath) {
    Remove-Item -LiteralPath $ApkPath -Force
}

Write-Host "Project: $ProjectPath"
Write-Host "Editor:  $UnityEditor"
Write-Host "Output:  $ApkPath"
Write-Host "Ensure Android Build Support, SDK, NDK, OpenJDK and a valid Unity license are installed."

& $UnityEditor -batchmode -nographics -quit -projectPath $ProjectPath -buildTarget Android -executeMethod OmnitrixV5.Editor.AndroidBuild.BuildApk -logFile $LogPath
$UnityExitCode = $LASTEXITCODE
if ($UnityExitCode -ne 0) {
    Write-Error "Unity batch build failed with exit code $UnityExitCode. See $LogPath"
    exit $UnityExitCode
}
if (-not (Test-Path -LiteralPath $ApkPath -PathType Leaf)) {
    throw "Unity returned without producing the expected APK. See $LogPath"
}
$Apk = Get-Item -LiteralPath $ApkPath
if ($Apk.Length -lt 1MB) {
    throw "The APK is unexpectedly small ($($Apk.Length) bytes). See $LogPath"
}
Write-Host "APK created: $ApkPath"
Write-Host ("Size: {0:N2} MB" -f ($Apk.Length / 1MB))
