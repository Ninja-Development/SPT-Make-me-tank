<#
Fails if the version is not the same in every place. Used by package.ps1 and by GitHub.
Usage: .\tools\check-version.ps1            (files only)
       .\tools\check-version.ps1 -Tag v0.0.1   (also: the git tag must be v<version>)
#>
param([string]$Tag = "")
$root = Split-Path $PSScriptRoot -Parent
$errors = @()
$props = [IO.File]::ReadAllText((Join-Path $root "Directory.Build.props"))
if ($props -notmatch '<Version>(\d+\.\d+\.\d+)</Version>') { Write-Error "Directory.Build.props has no x.y.z version"; exit 1 }
$v = $Matches[1]
foreach ($doc in "README.md", "Detail.md") {
    $t = [IO.File]::ReadAllText((Join-Path $root $doc))
    if ($t -notmatch '<!--version-->(.*?)<!--/version-->') { $errors += "$doc has no version marker" }
    elseif ($Matches[1] -ne $v) { $errors += "$doc says $($Matches[1]), expected $v" }
}
$log = [IO.File]::ReadAllText((Join-Path $root "CHANGELOG.md"))
if ($log -notmatch "(?m)^## $([regex]::Escape($v))\b") { $errors += "CHANGELOG.md has no '## $v' heading" }
if ($Tag -and $Tag -ne "v$v") { $errors += "Tag is '$Tag', expected 'v$v'" }
if ($errors) { $errors | ForEach-Object { Write-Host "VERSION MISMATCH: $_" }; exit 1 }
Write-Host "Version $v is the same everywhere."
exit 0
