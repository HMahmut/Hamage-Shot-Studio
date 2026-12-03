param([switch]$SelfTest, [string]$MakeAppx)
$ErrorActionPreference = 'Stop'
$src = Join-Path $PSScriptRoot 'Source'
$out = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc)) { throw 'The .NET Framework x64 C# compiler was not found.' }
$exe = Join-Path $out 'Hamage-Shot-Studio.exe'
& $csc /nologo /target:winexe /platform:x64 /optimize+ /warnaserror+ /r:System.Drawing.dll /r:System.Windows.Forms.dll "/win32manifest:$src\app.manifest" "/win32icon:$src\Hamage.ico" "/resource:$src\Locales.txt,HamageShot.Locales" "/out:$exe" "$src\ShotStudio.cs"
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
Copy-Item -LiteralPath "$src\Hamage-Shot-Studio.exe.config" -Destination "$exe.config" -Force
if ($SelfTest) {
    $log = Join-Path $out 'self-test.txt'
    $p = Start-Process -FilePath $exe -ArgumentList @('--self-test', ('"'+$log+'"')) -PassThru -Wait -WindowStyle Hidden
    Get-Content -LiteralPath $log
    if ($p.ExitCode -ne 0) { throw 'Self-test failed.' }
}
if ($MakeAppx) {
    $make = (Resolve-Path -LiteralPath $MakeAppx).Path
    $stage = Join-Path $out 'msix-payload'
    New-Item -ItemType Directory -Path $stage -Force | Out-Null
    Copy-Item -LiteralPath @($exe, "$exe.config") -Destination $stage -Force
    Copy-Item -LiteralPath "$src\Package.appxmanifest" -Destination "$stage\AppxManifest.xml" -Force
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Assets') -Destination $stage -Recurse -Force
    $version = ([xml](Get-Content -LiteralPath "$src\Package.appxmanifest" -Raw)).Package.Identity.Version
    & $make pack /d $stage /p (Join-Path $out "Hamage-Shot-Studio-$version-x64.msix") /o
    if ($LASTEXITCODE -ne 0) { throw 'MSIX packaging failed.' }
}