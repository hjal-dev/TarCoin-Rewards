param(
    [string]$Version = '1.0.0',
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$root = $PSScriptRoot
if (-not $env:NUGET_PACKAGES -and (Test-Path 'H:\DevTools\nuget')) {
    $env:NUGET_PACKAGES = 'H:\DevTools\nuget'
}
$outDir = Join-Path $root 'Release'
$stageRoot = Join-Path $outDir 'staging'

function Invoke-Build([string]$project) {
    Write-Output "build $project"
    dotnet build $project -c Release -v q -nologo | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "build failed: $project"
    }
}

function New-Folder([string]$path) {
    if (-not (Test-Path $path)) {
        New-Item -ItemType Directory -Path $path | Out-Null
    }
    return $path
}

function New-Zip([string]$stage, [string]$zipName) {
    $zip = Join-Path $outDir $zipName
    if (Test-Path $zip) {
        $old = Join-Path $outDir 'old'
        New-Folder $old | Out-Null
        Move-Item $zip (Join-Path $old ((Get-Date -Format 'yyyy-MM-dd_HHmmss') + '_' + $zipName)) -Force
    }
    $archive = [System.IO.Compression.ZipFile]::Open($zip, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        $start = (Get-Item $stage).FullName.TrimEnd('\').Length + 1
        foreach ($file in Get-ChildItem $stage -Recurse -File) {
            $name = $file.FullName.Substring($start).Replace('\', '/')
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $name, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    } finally {
        $archive.Dispose()
    }
    $hash = (Get-FileHash $zip -Algorithm SHA256).Hash
    $size = [math]::Round((Get-Item $zip).Length / 1MB, 1)
    Write-Output ("{0}  {1} MB  SHA256 {2}" -f $zipName, $size, $hash)
}

if (Test-Path $stageRoot) {
    $oldStage = Join-Path $outDir ('old\staging_' + (Get-Date -Format 'yyyy-MM-dd_HHmmss'))
    New-Folder (Split-Path $oldStage -Parent) | Out-Null
    Move-Item $stageRoot $oldStage
}
New-Folder $stageRoot | Out-Null

$server = Join-Path $root 'Server\TarCoinRewards'
if (-not $SkipBuild) {
    Invoke-Build (Join-Path $root 'Client\TarCoinRewards\TarCoinRewards.csproj')
    Invoke-Build (Join-Path $server 'TarCoinRewards.Server.csproj')
}
$stage = New-Folder (Join-Path $stageRoot 'TarCoinRewards')
$plugin = New-Folder (Join-Path $stage 'BepInEx\plugins\TarCoinRewards')
Copy-Item (Join-Path $root 'Client\TarCoinRewards\bin\Release\TarCoinRewards.dll') $plugin
$mod = New-Folder (Join-Path $stage 'SPT_Runtime\user\mods\TarCoinRewards')
Copy-Item (Join-Path $server 'bin\Release\TarCoinRewards.Server.dll') $mod
Copy-Item (Join-Path $server 'config.json') $mod
Copy-Item (Join-Path $server 'tasks.json') $mod
New-Zip $stage "TarCoinRewards-$Version.zip"
