param([string]$ArchivePath)
$ErrorActionPreference = 'Stop'
$version = '1.6.0'
$archiveHash = '48886F506B21F62E4661F0F4CBFCA19800897C385128E8902542D29A950C93F1'
$binaryHash = '6A2F5CB5DCE71366353AB1D9CAF9C636E039F25703ACFCE1C148EED346F2F72A'
$name = "libwebp-$version-windows-x64.zip"

if ($ArchivePath) {
    $zip = (Resolve-Path -LiteralPath $ArchivePath).Path
} else {
    $cache = Join-Path $PSScriptRoot 'dist\dependencies'
    New-Item -ItemType Directory -Path $cache -Force | Out-Null
    $zip = Join-Path $cache $name
    if (!(Test-Path -LiteralPath $zip)) {
        $download = "$zip.$([Guid]::NewGuid().ToString('N')).partial"
        try {
            Invoke-WebRequest -UseBasicParsing -Uri "https://storage.googleapis.com/downloads.webmproject.org/releases/webp/$name" -OutFile $download
            if ((Get-FileHash -LiteralPath $download -Algorithm SHA256).Hash -ne $archiveHash) { throw 'Unexpected WebP archive SHA-256.' }
            Move-Item -LiteralPath $download -Destination $zip
        } finally {
            if (Test-Path -LiteralPath $download) { Remove-Item -LiteralPath $download -Force }
        }
    }
}
if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $archiveHash) { throw 'Unexpected WebP archive SHA-256.' }
$folder = Join-Path $PSScriptRoot 'WebP'
$binary = Join-Path $folder 'cwebp.exe'
$part = "$binary.$([Guid]::NewGuid().ToString('N')).partial"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$package = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    $entry = $package.GetEntry("libwebp-$version-windows-x64/bin/cwebp.exe")
    if (!$entry) { throw 'Pinned cwebp.exe is missing from the archive.' }
    [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $part)
    if ((Get-FileHash -LiteralPath $part -Algorithm SHA256).Hash -ne $binaryHash) { throw 'Unexpected cwebp.exe SHA-256.' }
    if (Test-Path -LiteralPath $binary) {
        if ((Get-FileHash -LiteralPath $binary -Algorithm SHA256).Hash -ne $binaryHash) {
            $backup = "$part.backup"
            [IO.File]::Replace($part, $binary, $backup)
            Remove-Item -LiteralPath $backup -Force
        }
    }
    else { Move-Item -LiteralPath $part -Destination $binary }
} finally {
    $package.Dispose()
    if (Test-Path -LiteralPath $part) { Remove-Item -LiteralPath $part -Force }
}
Write-Output "Verified libwebp $version x64: $binary"
