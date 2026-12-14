<#
Builds the plugin and writes dist\MakeMeTank-<version>.zip.
Usage:  .\package.ps1 -SptPath "C:\path\to\SPT"     (real release build, needs the game)
        .\package.ps1                               (no game: skeleton only, for trying this script)
The zip extracts straight into the SPT folder: BepInEx/plugins/MakeMeTank/MakeMeTank.dll
#>
param([string]$SptPath = "")
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$proj = Join-Path $root "src\MakeMeTank.Plugin\MakeMeTank.Plugin.csproj"

[xml]$xml = Get-Content (Join-Path $root "Directory.Build.props")
$version = $xml.Project.PropertyGroup.Version
if (-not $version) { throw "No <Version> in Directory.Build.props" }
& (Join-Path $root "tools\check-version.ps1")
if ($LASTEXITCODE -ne 0) { throw "Version check failed" }

$buildArgs = @("build", $proj, "-c", "Release", "--nologo")
if ($SptPath) { $buildArgs += "-p:SptPath=$SptPath" }
& dotnet @buildArgs
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
if (-not $SptPath) { Write-Warning "Built WITHOUT the game. This zip is a test only. Do not release it." }

$out = Join-Path $root "src\MakeMeTank.Plugin\bin\Release\netstandard2.1"
$files = @("MakeMeTank.dll", "MakeMeTank.Core.dll")   # only our own DLLs
$dist = Join-Path $root "dist"
New-Item -ItemType Directory -Force $dist | Out-Null
$zip = Join-Path $dist "MakeMeTank-$version.zip"
if (Test-Path $zip) { Remove-Item $zip }

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::Open($zip, "Create")
try {
    foreach ($f in $files) {
        $src = Join-Path $out $f
        if (-not (Test-Path $src)) { throw "Missing $src" }
        $entry = "BepInEx/plugins/MakeMeTank/$f"      # forward slashes on purpose
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $src, $entry)
    }
} finally { $archive.Dispose() }
Write-Host "Wrote $zip"

