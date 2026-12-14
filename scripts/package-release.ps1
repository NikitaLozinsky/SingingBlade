<#
.SYNOPSIS
    Builds SingingBlade in Release configuration and packages dist/SingingBlade.zip
    with the exact layout expected by Unity Mod Manager.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File scripts/package-release.ps1
#>
[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [string]$OutputDir = "dist"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$projectDir = Join-Path $repoRoot "SingingBlade"
$solutionPath = Join-Path $repoRoot "SingingBlade.sln"
$infoPath = Join-Path $projectDir "Info.json"
$repoJsonPath = Join-Path $repoRoot "Repository.json"
$localizationPath = Join-Path $projectDir "Localization.json"
$modIconsPath = Join-Path $projectDir "ModIcons.cs"
$assetsDir = Join-Path $projectDir "Assets"

# 1. Read and validate versions + required metadata
$info = Get-Content -Path $infoPath -Raw -Encoding UTF8 | ConvertFrom-Json
$repository = Get-Content -Path $repoJsonPath -Raw -Encoding UTF8 | ConvertFrom-Json
$releaseEntry = $repository.Releases | Where-Object { $_.Id -eq $info.Id } | Select-Object -First 1

if (-not $releaseEntry) {
    throw "No matching entry with Id '$($info.Id)' found in Repository.json."
}

if ($info.Version -ne $releaseEntry.Version) {
    throw "Version mismatch: Info.json has '$($info.Version)', Repository.json has '$($releaseEntry.Version)'."
}

Write-Host "Packaging $($info.Id) v$($info.Version) ($Configuration)..."

# 2. Validate Localization.json is valid JSON
$null = Get-Content -Path $localizationPath -Raw -Encoding UTF8 | ConvertFrom-Json

# 3. Build Release
& dotnet build $solutionPath -c $Configuration
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed with exit code $LASTEXITCODE."
}

$dllPath = Join-Path $projectDir "bin\$Configuration\SingingBlade.dll"
if (-not (Test-Path $dllPath)) {
    throw "Built assembly not found at: $dllPath"
}

# 4. Determine used icon files from ModIcons.cs
$iconFiles = @()
if (Test-Path $modIconsPath) {
    $modIconsText = Get-Content -Path $modIconsPath -Raw -Encoding UTF8
    $matches = [regex]::Matches($modIconsText, 'public\s+const\s+string\s+\w+\s*=\s*"([^"]+\.png)"\s*;')
    foreach ($m in $matches) {
        $name = $m.Groups[1].Value
        if ($iconFiles -notcontains $name) {
            $iconFiles += $name
        }
    }
}

# 5. Stage exact runtime files inside SingingBlade/
$outFullPath = if ([System.IO.Path]::IsPathRooted($OutputDir)) { $OutputDir } else { Join-Path $repoRoot $OutputDir }
$stagingRoot = Join-Path $outFullPath "_staging"
$modStagingDir = Join-Path $stagingRoot "SingingBlade"
$zipPath = Join-Path $outFullPath "SingingBlade.zip"

if (Test-Path $stagingRoot) {
    Remove-Item -Path $stagingRoot -Recurse -Force
}
if (Test-Path $zipPath) {
    Remove-Item -Path $zipPath -Force
}

New-Item -ItemType Directory -Path $modStagingDir -Force | Out-Null
Copy-Item -Path $dllPath -Destination $modStagingDir -Force
Copy-Item -Path $infoPath -Destination $modStagingDir -Force
Copy-Item -Path $localizationPath -Destination $modStagingDir -Force

if ($iconFiles.Count -gt 0) {
    $stagingAssetsDir = Join-Path $modStagingDir "Assets"
    New-Item -ItemType Directory -Path $stagingAssetsDir -Force | Out-Null
    foreach ($iconName in $iconFiles) {
        $src = Join-Path $assetsDir $iconName
        if (-not (Test-Path $src)) {
            throw "Referenced icon not found: $src"
        }
        Copy-Item -Path $src -Destination $stagingAssetsDir -Force
    }
}

$modelsDir = Join-Path $assetsDir "Models"
if (Test-Path $modelsDir) {
    $modelFiles = Get-ChildItem -Path $modelsDir -File
    if ($modelFiles.Count -gt 0) {
        $stagingModelsDir = Join-Path (Join-Path $modStagingDir "Assets") "Models"
        New-Item -ItemType Directory -Path $stagingModelsDir -Force | Out-Null
        foreach ($mf in $modelFiles) {
            Copy-Item -Path $mf.FullName -Destination $stagingModelsDir -Force
        }
    }
}

# 6. Create SingingBlade.zip with SingingBlade/ as the root folder
Compress-Archive -Path $modStagingDir -DestinationPath $zipPath -Force
Remove-Item -Path $stagingRoot -Recurse -Force

$zipSizeKB = [math]::Round((Get-Item $zipPath).Length / 1KB, 1)
Write-Host "Created: $zipPath ($zipSizeKB KB)"
Write-Host ""
Write-Host "Next steps to publish a release:"
Write-Host "  1. Commit and tag: git tag v$($info.Version) && git push origin v$($info.Version)"
Write-Host "  2. Upload $zipPath to GitHub Release v$($info.Version) (e.g. gh release create v$($info.Version) `"$zipPath`")"
