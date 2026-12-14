<#
Builds the zip and publishes a GitHub Release. Run it on the PC that has SPT.

Step 1 (build and check, publishes nothing):
    .\tools\release.ps1 -SptPath "C:\path\to\SPT"
  Builds dist\MakeMeTank-<version>.zip and prints its SHA256. Test it in game, scan it with
  Defender, and upload it to https://www.virustotal.com/ .

Step 2 (publish):
    .\tools\release.ps1 -SptPath "C:\path\to\SPT" -VirusTotalUrl "https://www.virustotal.com/gui/file/..."
  Asks you to type the version to confirm, then creates the release tagged v<version> with the zip attached.

Add -DryRun to run every check and print what would happen, without creating anything.
Needs the GitHub CLI (gh), logged in.
#>
param(
    [Parameter(Mandatory)][string]$SptPath,
    [string]$VirusTotalUrl = "",
    [switch]$DryRun
)
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
function Stop-With($msg) { Write-Host "STOP: $msg" -ForegroundColor Red; exit 1 }
function Run($label, [scriptblock]$cmd) { & $cmd; if ($LASTEXITCODE -ne 0) { Stop-With "$label failed" } }

if (-not (Test-Path (Join-Path $SptPath "EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll"))) {
    Stop-With "SptPath does not look like an SPT folder (no EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll)."
}
if ($VirusTotalUrl -and $VirusTotalUrl -notmatch '^https://www\.virustotal\.com/') { Stop-With "VirusTotalUrl must start with https://www.virustotal.com/" }

# 1. tools
if (-not (Get-Command gh -ErrorAction SilentlyContinue)) { Stop-With "GitHub CLI (gh) is not installed." }
& gh auth status *> $null
if ($LASTEXITCODE -ne 0) { Stop-With "gh is not logged in. Run: gh auth login" }

# 2. version and repo state
Run "Version check" { & (Join-Path $PSScriptRoot "check-version.ps1"); if (-not $?) { $global:LASTEXITCODE = 1 } else { $global:LASTEXITCODE = 0 } }
[xml]$props = Get-Content (Join-Path $root "Directory.Build.props")
$version = $props.Project.PropertyGroup.Version
$tag = "v$version"
if (git status --porcelain) { Stop-With "There are uncommitted changes. Commit them first." }
$branch = (git rev-parse --abbrev-ref HEAD).Trim()
if ($branch -ne "main") { Stop-With "You are on '$branch'. Release from main." }
Run "git fetch" { git fetch origin --tags --quiet }
if ((git rev-parse HEAD).Trim() -ne (git rev-parse origin/main).Trim()) { Stop-With "main is not the same as origin/main. Push (or pull) first." }
if (git tag --list $tag) { Stop-With "Tag $tag already exists locally." }
if (git ls-remote --tags origin "refs/tags/$tag") { Stop-With "Tag $tag already exists on GitHub. Bump the version." }

# 3. tests and build
Run "Tests" { dotnet test tests\MakeMeTank.Core.Tests --nologo }
Run "Package" { & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root "package.ps1") -SptPath $SptPath }
$zip = Join-Path $root "dist\MakeMeTank-$version.zip"
if (-not (Test-Path $zip)) { Stop-With "Zip not found: $zip" }
$hash = (Get-FileHash $zip -Algorithm SHA256).Hash
Write-Host ""
Write-Host "Zip:    $zip"
Write-Host "SHA256: $hash"

if (-not $VirusTotalUrl) {
    Write-Host ""
    Write-Host "Nothing was published. Next: test the zip in game, scan it, upload it to VirusTotal,"
    Write-Host "then run this script again with -VirusTotalUrl <the report link>."
    exit 0
}

# 4. release notes from CHANGELOG
$log = [IO.File]::ReadAllText((Join-Path $root "CHANGELOG.md"))
$m = [regex]::Match($log, "(?ms)^## $([regex]::Escape($version))\b[^\r\n]*\r?\n(.*?)(?=^## |\z)")
$changes = if ($m.Success) { $m.Groups[1].Value.Trim() } else { "" }
if (-not $changes) { Stop-With "CHANGELOG.md has no notes under '## $version'." }
$notes = @"
$changes

VirusTotal: $VirusTotalUrl
SHA256: $hash
Install: extract the zip into your SPT folder.
"@
$notesFile = Join-Path ([IO.Path]::GetTempPath()) "mmt-notes-$version.md"
[IO.File]::WriteAllText($notesFile, $notes, (New-Object Text.UTF8Encoding($false)))

Write-Host ""
Write-Host "About to publish release $tag with $([IO.Path]::GetFileName($zip)) to GitHub:" -ForegroundColor Yellow
Write-Host $notes
if ($DryRun) { Write-Host "`nDry run: nothing created." ; exit 0 }
$answer = Read-Host "`nThis is public. Type the version ($version) to confirm"
if ($answer -ne $version) { Stop-With "Not confirmed. Nothing created." }

Run "Release" { gh release create $tag $zip --title "Make Me Tank $version" --notes-file $notesFile --target (git rev-parse HEAD).Trim() }
Remove-Item $notesFile -ErrorAction SilentlyContinue
Write-Host "Done. Release $tag is live." -ForegroundColor Green
Write-Host "Only now point any download page at .../releases/download/$tag/MakeMeTank-$version.zip"
