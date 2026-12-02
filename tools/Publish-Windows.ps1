[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^\d+\.\d+\.\d+(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?$')]
    [string]$Version
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$portable = Join-Path $repo '.tools/dotnet/dotnet.exe'
$dotnet = if (Test-Path -LiteralPath $portable) { $portable } else { 'dotnet' }
$appProject = Join-Path $repo 'src/ITWorkboard.App/ITWorkboard.App.csproj'
$release = Join-Path $repo 'artifacts/release'
$name = "ITWorkboard-$Version-win-x64"
$zip = Join-Path $release "$name.zip"
$checksum = "$zip.sha256"
if ((Test-Path -LiteralPath $zip) -or (Test-Path -LiteralPath $checksum)) {
    throw "Versi $Version sudah memiliki artefak. Gunakan versi kandidat baru."
}

Push-Location -LiteralPath $repo
try {
    & $dotnet restore $appProject --locked-mode --runtime win-x64 -p:SelfContained=true
    if ($LASTEXITCODE -ne 0) { throw 'Restore runtime Windows gagal.' }
    $scratch = Join-Path $release ('.publish-' + [Guid]::NewGuid().ToString('N'))
    $package = Join-Path $scratch $name
    New-Item -ItemType Directory -Path $package -Force | Out-Null
    & $dotnet publish $appProject -c Release --runtime win-x64 --self-contained true --no-restore "-p:Version=$Version" --output $package
    if ($LASTEXITCODE -ne 0) { throw 'Publish Windows gagal.' }

    foreach ($required in 'ITWorkboard.App.exe', 'coreclr.dll', 'PresentationFramework.dll', 'e_sqlite3.dll') {
        if (!(Test-Path -LiteralPath (Join-Path $package $required) -PathType Leaf)) {
            throw "File paket belum lengkap $required"
        }
    }
    Copy-Item -LiteralPath (Join-Path $repo 'docs/WINDOWS_RELEASE.md') -Destination (Join-Path $package 'MULAI.md')
    $signing = (Get-AuthenticodeSignature -LiteralPath (Join-Path $package 'ITWorkboard.App.exe')).Status
    @("IT Workboard $Version (Windows x64 self-contained)", "Status Authenticode aplikasi $signing") |
        Set-Content -LiteralPath (Join-Path $package 'VERSI.txt') -Encoding utf8

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $tempZip = Join-Path $scratch "$name.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($package, $tempZip, [IO.Compression.CompressionLevel]::Optimal, $true)
    $digest = (Get-FileHash -LiteralPath $tempZip -Algorithm SHA256).Hash.ToLowerInvariant()
    $tempHash = Join-Path $scratch "$name.zip.sha256"
    "$digest  $name.zip" | Set-Content -LiteralPath $tempHash -Encoding ascii
    [IO.File]::Move($tempZip, $zip)
    [IO.File]::Move($tempHash, $checksum)

    [pscustomobject]@{
        Archive = $zip
        Checksum = $checksum
        SHA256 = $digest
        Signing = $signing
    }
}
finally {
    Pop-Location
}
