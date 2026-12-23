param(
    [Parameter(Mandatory = $true)]
    [string] $Version,

    [Parameter(Mandatory = $true)]
    [ValidateSet('win-x64', 'win-arm64')]
    [string] $Rid,

    [Parameter(Mandatory = $true)]
    [ValidateSet('x64', 'arm64')]
    [string] $Arch,

    [Parameter(Mandatory = $true)]
    [string] $PublishDir,

    [Parameter(Mandatory = $true)]
    [string] $OutputDir,

    [string] $IconPath = (Join-Path $PSScriptRoot '..\..\XISOStudio\icon\icon.ico')
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path $PublishDir)) {
    throw "Publish directory not found: $PublishDir"
}

$wixSource = Join-Path $PSScriptRoot 'XISOStudio.wxs'
if (-not (Test-Path $wixSource)) {
    throw "WiX source not found: $wixSource"
}

if (-not (Test-Path $IconPath)) {
    throw "Application icon not found: $IconPath"
}

$wix = Get-Command wix -ErrorAction SilentlyContinue
if ($null -eq $wix) {
    throw 'WiX is not installed. Run: dotnet tool install --global wix --version 5.0.2'
}

$sevenZipFile = if ($Arch -eq 'arm64') { '7za_arm64.exe' } else { '7za.exe' }
$chdManFile = if ($Arch -eq 'arm64') { 'chdman_arm64.exe' } else { 'chdman.exe' }
$requiredFiles = @(
    'XISOStudio.exe',
    $sevenZipFile,
    $chdManFile,
    '7-Zip-License.txt',
    'ReadMe.md',
    'WhatsNew.md',
    'LICENSE.txt'
)

foreach ($file in $requiredFiles) {
    if (-not (Test-Path (Join-Path $PublishDir $file))) {
        throw "Required publish file not found: $file"
    }
}

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

$stage = Join-Path ([System.IO.Path]::GetTempPath()) "xisostudio-package-$Rid-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Force -Path $stage | Out-Null

try {
    foreach ($file in $requiredFiles) {
        Copy-Item (Join-Path $PublishDir $file) (Join-Path $stage $file) -Force
    }

    $zipPath = Join-Path $OutputDir "XISOStudio-$Version-$Rid.zip"
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zipPath -CompressionLevel Optimal
    Write-Host "Created $zipPath"

    $msiPath = Join-Path $OutputDir "XISOStudio-$Version-$Rid.msi"
    if (Test-Path $msiPath) { Remove-Item $msiPath -Force }

    $iconFullPath = (Resolve-Path $IconPath).Path
    & $wix.Source build `
        -arch $Arch `
        -d Version=$Version `
        -d SourceDir=$stage `
        -d SevenZipFile=$sevenZipFile `
        -d ChdManFile=$chdManFile `
        -d IconPath=$iconFullPath `
        -pdbtype none `
        -o $msiPath `
        $wixSource

    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $msiPath)) {
        throw "WiX failed to create $msiPath (exit code $LASTEXITCODE)."
    }

    Write-Host "Created $msiPath"
}
finally {
    if (Test-Path $stage) {
        Remove-Item $stage -Recurse -Force
    }
}
