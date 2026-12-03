param([switch]$SelfTest, [string]$MakeAppx, [switch]$Preview)
$ErrorActionPreference = 'Stop'
$src = Join-Path $PSScriptRoot 'Source'
$out = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc)) { throw 'The .NET Framework x64 C# compiler was not found.' }
$webp = Join-Path $PSScriptRoot 'WebP'
$encoder = Join-Path $webp 'cwebp.exe'
if (!(Test-Path -LiteralPath $encoder)) { throw 'Run Prepare-WebP.ps1 first to download and verify cwebp.exe.' }
if ((Get-FileHash -LiteralPath $encoder -Algorithm SHA256).Hash -ne '6A2F5CB5DCE71366353AB1D9CAF9C636E039F25703ACFCE1C148EED346F2F72A') { throw 'Unexpected cwebp.exe SHA-256.' }
$exe = Join-Path $out 'Hamage-Shot-Studio.exe'
$runtime = Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL\System.Runtime\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Runtime.dll'
$winRuntime = Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL\System.Runtime.WindowsRuntime\v4.0_4.0.0.0__b77a5c561934e089\System.Runtime.WindowsRuntime.dll'
$winrt = @('Foundation','Globalization','Graphics','Media','Storage') | ForEach-Object { "/r:$env:WINDIR\System32\WinMetadata\Windows.$_.winmd" }
if ($Preview -and $MakeAppx) { throw 'Build Store packages without -Preview.' }
$defines = @(); if ($Preview) { $defines += '/define:SHOT_PREVIEW' }
& $csc @defines /nologo /target:winexe /platform:x64 /optimize+ /warnaserror+ /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll "/r:$runtime" "/r:$winRuntime" @winrt "/win32manifest:$src\app.manifest" "/win32icon:$src\Hamage.ico" "/resource:$src\Locales.txt,HamageShot.Locales" "/out:$exe" "$src\ShotStudio.cs" "$src\OutputTools.cs" "$src\LocalOcr.cs" "$src\WorkflowTools.cs"
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
Copy-Item -LiteralPath "$src\Hamage-Shot-Studio.exe.config" -Destination "$exe.config" -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'WebP') -Destination $out -Recurse -Force
if ($SelfTest) {
    $log = Join-Path $out 'self-test.txt'
    $p = Start-Process -FilePath $exe -ArgumentList @('--self-test', ('"'+$log+'"')) -PassThru -Wait -WindowStyle Hidden
    Get-Content -LiteralPath $log
    if ($p.ExitCode -ne 0) { throw "Self-test failed: $($p.ExitCode)" }
    $workflow = Join-Path $out 'workflow-test.txt'
    $p = Start-Process -FilePath $exe -ArgumentList @('--workflow-test', ('"'+$workflow+'"')) -PassThru -Wait -WindowStyle Hidden
    Get-Content -LiteralPath $workflow
    if ($p.ExitCode -ne 0) { throw "Workflow test failed: $($p.ExitCode)" }
}
if ($MakeAppx) {
    $make = (Resolve-Path -LiteralPath $MakeAppx).Path
    $stage = Join-Path $out 'msix-payload'
    New-Item -ItemType Directory -Path $stage -Force | Out-Null
    Copy-Item -LiteralPath @($exe, "$exe.config") -Destination $stage -Force
    Copy-Item -LiteralPath "$src\Package.appxmanifest" -Destination "$stage\AppxManifest.xml" -Force
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Assets') -Destination $stage -Recurse -Force
    Copy-Item -LiteralPath (Join-Path $out 'WebP') -Destination $stage -Recurse -Force
    $version = ([xml](Get-Content -LiteralPath "$src\Package.appxmanifest" -Raw)).Package.Identity.Version
    & $make pack /d $stage /p (Join-Path $out "Hamage-Shot-Studio-$version-x64.msix") /o
    if ($LASTEXITCODE -ne 0) { throw 'MSIX packaging failed.' }
}