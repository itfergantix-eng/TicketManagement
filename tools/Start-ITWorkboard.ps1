# Install beside the versioned IT Workboard app directories.
[CmdletBinding()]
param([string]$DataRoot)

function ConvertTo-PreviewVersion([string]$Name) {
    if ($Name -match '^(\d+)\.(\d+)\.(\d+)-preview\.(\d+)$') {
        $version = $null
        if ([version]::TryParse(($Matches[1..4] -join '.'), [ref]$version)) { return $version }
    }
}

function Get-InstalledPreview([string]$Directory, [string]$Name) {
    $version = ConvertTo-PreviewVersion $Name
    if (!$version) { return }
    foreach ($file in 'ITWorkboard.App.exe', 'ITWorkboard.App.dll', 'ITWorkboard.App.runtimeconfig.json',
        'coreclr.dll', 'PresentationFramework.dll', 'e_sqlite3.dll') {
        if (!(Test-Path -LiteralPath (Join-Path $Directory $file) -PathType Leaf)) { return }
    }
    $exe = Join-Path $Directory 'ITWorkboard.App.exe'
    $productVersion = [string][Diagnostics.FileVersionInfo]::GetVersionInfo($exe).ProductVersion
    if (($productVersion -split '\+', 2)[0] -ne $Name) { return }
    [pscustomobject]@{ Version = $version; Name = $Name; Executable = $exe; Directory = $Directory; ProductVersion = $productVersion }
}

function Get-LatestInstalledPreview([string]$InstallRoot) {
    $installed = foreach ($directory in (Get-ChildItem -LiteralPath $InstallRoot -Directory -Filter 'ITWorkboard-*-win-x64')) {
        if ($directory.Name -match '^ITWorkboard-(.+)-win-x64$') {
            Get-InstalledPreview $directory.FullName $Matches[1]
        }
    }
    $installed | Sort-Object Version -Descending | Select-Object -First 1
}

function Get-LatestGitHubPreview {
    $repo = 'itfergantix-eng/TicketManagement'
    $headers = @{ Accept = 'application/vnd.github+json'; 'X-GitHub-Api-Version' = '2022-11-28' }
    $releases = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/releases?per_page=30" -Headers $headers -TimeoutSec 10
    $available = foreach ($release in $releases) {
        if (!$release.prerelease -or $release.draft -or $release.tag_name -notmatch '^v(.+)$') { continue }
        $name = $Matches[1]
        $version = ConvertTo-PreviewVersion $name
        if (!$version) { continue }

        $archiveName = "ITWorkboard-$name-win-x64.zip"
        $base = "https://github.com/$repo/releases/download/$($release.tag_name)"
        $archive = $release.assets | Where-Object { $_.name -ceq $archiveName -and $_.state -eq 'uploaded' -and
            $_.browser_download_url -ceq "$base/$archiveName" } | Select-Object -First 1
        $checksum = $release.assets | Where-Object { $_.name -ceq "$archiveName.sha256" -and $_.state -eq 'uploaded' -and
            $_.browser_download_url -ceq "$base/$archiveName.sha256" } | Select-Object -First 1
        if (!$archive -or !$checksum) { continue }
        [pscustomobject]@{ Version = $version; Name = $name; Archive = $archive; Checksum = $checksum; Target = $release.target_commitish }
    }
    $available | Sort-Object Version -Descending | Select-Object -First 1
}

function Install-WorkboardPreview([string]$InstallRoot, $Release) {
    $ProgressPreference = 'SilentlyContinue'
    $packageName = "ITWorkboard-$($Release.Name)-win-x64"
    $destination = Join-Path $InstallRoot $packageName
    if (Test-Path -LiteralPath $destination) {
        throw "Folder $packageName sudah ada, tetapi paketnya tidak dapat digunakan."
    }

    # Stage on the same volume so the final move exposes only complete installations.
    $parent = (Get-Item -LiteralPath $InstallRoot).FullName.TrimEnd('\') + '\'
    $stage = [IO.Path]::GetFullPath((Join-Path $parent ('.update-' + [Guid]::NewGuid().ToString('N'))))
    if (!$stage.StartsWith($parent + '.update-', [StringComparison]::OrdinalIgnoreCase)) {
        throw 'Lokasi staging tidak valid.'
    }
    [void][IO.Directory]::CreateDirectory($stage)
    try {
        $checksum = Join-Path $stage $Release.Checksum.name
        Invoke-WebRequest -Uri $Release.Checksum.browser_download_url -OutFile $checksum -UseBasicParsing -TimeoutSec 15
        $parts = (Get-Content -LiteralPath $checksum -Raw).Trim() -split '\s+'
        if ($parts.Count -ne 2 -or $parts[0] -notmatch '^[a-fA-F0-9]{64}$' -or $parts[1] -cne $Release.Archive.name) {
            throw 'Berkas checksum preview tidak valid.'
        }
        if ($Release.Archive.digest -and $Release.Archive.digest -ne "sha256:$($parts[0])") {
            throw 'Checksum preview berbeda dari metadata GitHub.'
        }
        $zip = Join-Path $stage $Release.Archive.name
        Invoke-WebRequest -Uri $Release.Archive.browser_download_url -OutFile $zip -UseBasicParsing -TimeoutSec 180
        if ((Get-Item -LiteralPath $zip).Length -ne $Release.Archive.size -or
            (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $parts[0]) {
            throw 'ZIP preview gagal diverifikasi.'
        }

        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $unpacked = Join-Path $stage 'unpacked'
        [IO.Compression.ZipFile]::ExtractToDirectory($zip, $unpacked)
        $package = Join-Path $unpacked $packageName
        $candidate = Get-InstalledPreview $package $Release.Name
        if (!$candidate -or ($Release.Target -match '^[a-fA-F0-9]{40}$' -and
            $candidate.ProductVersion -ne "$($Release.Name)+$($Release.Target)")) {
            throw 'Executable tidak cocok dengan preview yang dipublikasikan.'
        }
        [IO.Directory]::Move($package, $destination)
        Get-InstalledPreview $destination $Release.Name
    }
    finally {
        Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue
    }
}

function Resolve-WorkboardLaunch([string]$InstallRoot) {
    $installed = Get-LatestInstalledPreview $InstallRoot
    $status = 'Menggunakan versi lokal terbaru.'
    try {
        $release = Get-LatestGitHubPreview
        if ($release -and (!$installed -or $release.Version -gt $installed.Version)) {
            $updated = Install-WorkboardPreview $InstallRoot $release
            if (!$updated) { throw 'Preview yang baru dipasang tidak dapat digunakan.' }
            $installed = $updated
            $status = "Preview $($installed.Name) dipasang dari GitHub."
        }
    }
    catch {
        $status = "Pembaruan GitHub gagal. $($_.Exception.Message)"
    }
    $version = if ($installed) { $installed.Name } else { 'tidak tersedia' }
    $log = "{0} | Versi: {1} | {2}" -f (Get-Date -Format o), $version, $status
    Set-Content -LiteralPath (Join-Path $InstallRoot 'launcher-update.log') -Encoding UTF8 -ErrorAction SilentlyContinue -Value $log
    if (!$installed) { throw "IT Workboard tidak bisa dibuka karena tidak ada preview yang dapat digunakan. $status" }
    $installed
}

function Start-Workboard([string]$InstallRoot, [string]$Workspace) {
    $mutex = [Threading.Mutex]::new($false, 'Local\ITWorkboard-PublicPreviewUpdate')
    $acquired = $false
    try {
        try { $acquired = $mutex.WaitOne(0) }
        catch [Threading.AbandonedMutexException] { $acquired = $true }
        if (!$acquired) { return }

        $app = Resolve-WorkboardLaunch $InstallRoot
        $options = @{ FilePath = $app.Executable; WorkingDirectory = $app.Directory }
        if ($Workspace) {
            $path = [IO.Path]::GetFullPath($Workspace) -replace '(\\+)$', '$1$1'
            $options.ArgumentList = @('--data-root', ('"{0}"' -f $path))
        }
        Start-Process @options
    }
    finally {
        if ($acquired) { $mutex.ReleaseMutex() }
        $mutex.Dispose()
    }
}

if ($MyInvocation.InvocationName -ne '.') {
    $ErrorActionPreference = 'Stop'
    try {
        Start-Workboard $PSScriptRoot $DataRoot
    }
    catch {
        Add-Type -AssemblyName PresentationFramework
        [void][System.Windows.MessageBox]::Show($_.Exception.Message, 'IT Workboard', 'OK', 'Error')
        exit 1
    }
}
