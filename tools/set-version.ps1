<#
Changes the version everywhere. Usage: .\tools\set-version.ps1 0.0.2
Updates: Directory.Build.props (the source), README.md, Detail.md, CHANGELOG.md.
The plugin gets its version from Directory.Build.props at build time (BuildInfo.Version).
SemVer: new feature = minor, fix = patch. Does not commit or tag.
#>
param([Parameter(Mandatory)][string]$Version)
$ErrorActionPreference = "Stop"
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Use x.y.z, for example 0.0.2" }
$root = Split-Path $PSScriptRoot -Parent
function Edit($rel, [scriptblock]$fn) {
    $p = Join-Path $root $rel; $t = [IO.File]::ReadAllText($p)
    [IO.File]::WriteAllText($p, (& $fn $t), (New-Object Text.UTF8Encoding($false)))
}
Edit "Directory.Build.props" { param($t) [regex]::Replace($t, '<Version>[^<]*</Version>', "<Version>$Version</Version>") }
foreach ($doc in "README.md", "Detail.md") {
    Edit $doc { param($t) [regex]::Replace($t, '<!--version-->.*?<!--/version-->', "<!--version-->$Version<!--/version-->") }
}
Edit "CHANGELOG.md" { param($t)
    if ($t -match "(?m)^## $([regex]::Escape($Version))\b") { throw "CHANGELOG already has $Version" }
    $t -replace '(?m)^## Unreleased\r?$', ("## Unreleased`r`n`r`n## $Version - " + (Get-Date -Format 'yyyy-MM-dd')) }
& (Join-Path $PSScriptRoot "check-version.ps1")
