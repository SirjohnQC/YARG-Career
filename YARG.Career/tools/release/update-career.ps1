# YARG Career updater, run by "Play Career.bat". Never touches career-data (saves, profiles, settings).
#   -Check       prints the newer version's number if GitHub has one, else nothing. Quiet when offline.
#   -Apply -To X downloads version X (the small patch when this copy is exactly one release behind,
#                else the full zip) and copies it over the game folder.
param(
    [switch]$Check,
    [switch]$Apply,
    [string]$To,
    [string]$Zip   # testing: install from this local package instead of downloading
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'   # Windows PowerShell's progress bar makes downloads crawl
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$Repo = 'SirjohnQC/YARG-Career'
$Game = $PSScriptRoot
$Api = "https://api.github.com/repos/$Repo/releases"

function Get-LocalVersion {
    $file = Join-Path $Game 'version.txt'
    if (Test-Path -LiteralPath $file) { return (Get-Content -LiteralPath $file -TotalCount 1).Trim() }
    return '0.0.0'
}

function Get-TagVersion($tag) {
    if ($tag -match '^career-v(\d+\.\d+\.\d+)$') { return $Matches[1] }
    return $null
}

if ($Check) {
    try {
        $latest = Invoke-RestMethod -Uri "$Api/latest" -TimeoutSec 5 -Headers @{ 'User-Agent' = 'YARG-Career-updater' }
        $remote = Get-TagVersion $latest.tag_name
        if ($remote -and ([version]$remote -gt [version](Get-LocalVersion))) { Write-Output $remote }
    } catch { }   # offline or GitHub unreachable: just play
    exit 0
}

if (-not $Apply -or -not $To) { Write-Output 'usage: -Check | -Apply -To <version>'; exit 2 }

$work = Join-Path $env:TEMP 'yarg-career-update'
try {
    $local = Get-LocalVersion
    if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force }
    New-Item -ItemType Directory -Path $work | Out-Null
    if ($Zip) {
        $zipPath = $Zip
    } else {
    $release = Invoke-RestMethod -Uri "$Api/tags/career-v$To" -TimeoutSec 15 -Headers @{ 'User-Agent' = 'YARG-Career-updater' }
    $patch = $release.assets | Where-Object { $_.name -eq "YARG-Career-patch-$local-to-$To.zip" } | Select-Object -First 1
    $full = $release.assets | Where-Object { $_.name -eq "YARG-Career-v$To.zip" } | Select-Object -First 1
    $asset = if ($patch) { $patch } else { $full }
    if (-not $asset) { throw "release career-v$To has no download for this copy" }

    $zipPath = Join-Path $work $asset.name
    $kind = if ($patch) { 'update' } else { 'full game' }
    Write-Output ("Downloading the {0} ({1:N0} MB)..." -f $kind, ($asset.size / 1MB))
    Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zipPath -UseBasicParsing -TimeoutSec 1800
    }

    Write-Output 'Unpacking...'
    $out = Join-Path $work 'out'
    Expand-Archive -LiteralPath $zipPath -DestinationPath $out
    $src = Join-Path $out 'YARG-Career'
    if (-not (Test-Path -LiteralPath (Join-Path $src 'version.txt'))) { throw 'the download is not a YARG Career package' }

    # Files the new version no longer has: listed in a patch, or old-manifest minus new-manifest for a full zip.
    $removed = @()
    $removedFile = Join-Path $src 'removed.txt'
    if (Test-Path -LiteralPath $removedFile) {
        $removed = @(Get-Content -LiteralPath $removedFile | Where-Object { $_.Trim() })
        Remove-Item -LiteralPath $removedFile
    } elseif (Test-Path -LiteralPath (Join-Path $Game 'manifest.json')) {
        $old = (Get-Content -Raw -LiteralPath (Join-Path $Game 'manifest.json') | ConvertFrom-Json).files.PSObject.Properties.Name
        $new = (Get-Content -Raw -LiteralPath (Join-Path $src 'manifest.json') | ConvertFrom-Json).files.PSObject.Properties.Name
        $removed = @($old | Where-Object { $new -notcontains $_ })
    }

    Write-Output 'Installing...'
    # version.txt goes last, so an interrupted update is retried on the next launch.
    $versionNew = Join-Path $src 'version.txt'
    $versionTmp = Join-Path $work 'version.txt'
    Move-Item -LiteralPath $versionNew -Destination $versionTmp
    & robocopy $src $Game /e /r:2 /w:1 /njh /njs /nfl /ndl /np | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "copying the new files failed (robocopy $LASTEXITCODE). Is the game still running?" }

    $gameFull = [IO.Path]::GetFullPath($Game).TrimEnd('\') + '\'
    foreach ($rel in $removed) {
        $path = [IO.Path]::GetFullPath((Join-Path $Game $rel))
        if ($path.StartsWith($gameFull, [StringComparison]::OrdinalIgnoreCase) -and
            -not $path.StartsWith($gameFull + 'career-data\', [StringComparison]::OrdinalIgnoreCase) -and
            (Test-Path -LiteralPath $path -PathType Leaf)) {
            Remove-Item -LiteralPath $path -Force
        }
    }
    Copy-Item -LiteralPath $versionTmp -Destination (Join-Path $Game 'version.txt') -Force
    Write-Output "Updated to YARG Career v$To."
} catch {
    Write-Output "Update failed: $($_.Exception.Message)"
    Write-Output 'Starting the game anyway. It will offer the update again next time.'
    Start-Sleep -Seconds 5
} finally {
    if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
}
exit 0
