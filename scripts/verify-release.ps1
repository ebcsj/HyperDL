# Purpose: Fail fast when release version metadata is inconsistent.
# Usage: powershell -File scripts\verify-release.ps1 [-Tag v1.4.1]
param(
    [string]$Tag = ""
)

$ErrorActionPreference = "Stop"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$project = Join-Path $root "HyperDL.csproj"
$manifestPath = Join-Path $root "extension\manifest.json"
$installerPath = Join-Path $root "installer\HyperDL.iss"

[xml]$projectXml = Get-Content -LiteralPath $project -Raw -Encoding UTF8
$projectVersion = [string]($projectXml.Project.PropertyGroup.Version | Select-Object -First 1)
$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
$manifestVersion = [string]$manifest.version
$installerText = Get-Content -LiteralPath $installerPath -Raw -Encoding UTF8
$installerMatch = [regex]::Match($installerText, '#define\s+AppVersion\s+"([^"]+)"')
if (-not $installerMatch.Success) {
    throw "Could not find AppVersion in installer\HyperDL.iss."
}
$installerVersion = $installerMatch.Groups[1].Value

if ([string]::IsNullOrWhiteSpace($projectVersion)) {
    throw "HyperDL.csproj has no Version property."
}
if ($projectVersion -ne $manifestVersion) {
    throw "Version mismatch: csproj=$projectVersion manifest=$manifestVersion"
}
if ($projectVersion -ne ($installerVersion -replace '\.0$', '')) {
    throw "Version mismatch: csproj=$projectVersion installer=$installerVersion"
}

if (-not [string]::IsNullOrWhiteSpace($Tag)) {
    $tagVersion = $Tag.Trim().TrimStart('v', 'V')
    if ($tagVersion -ne $projectVersion) {
        throw "Release tag $Tag does not match project version $projectVersion."
    }
}

Write-Output "Version check passed: $projectVersion"
