<#
.SYNOPSIS
    Sets a new PandaPad version in both apps and builds the release files.

.DESCRIPTION
    Before anything: checks that the Android release key is set up (PandaPad_mobile\android\
    key.properties and the keystore it names), and stops if not, so no APK is ever signed with
    the debug key.
    1. Shows the current version of the Windows app (<Version> in PandaPad.csproj) and of the
       phone app (version: in pubspec.yaml).
    2. Asks for the new version, e.g. 1.0.1 (or takes it as a parameter).
    3. Writes it into both. The phone's build number (after the +) goes up by one, as Android
       needs it to install the update.
    4. Cleans the previous release builds, then builds the official PC app twice (Intel/AMD
       PCs: Release-win-x64 profile; Windows on ARM: Release-win-arm64 profile) and the phone
       app twice: the APK (flutter build apk --release) for GitHub and the App Bundle
       (flutter build appbundle --release) for Google Play, both signed with the release key.
    5. Copies them into release\<version>\ as PandaPad.exe (x64), PandaPad-arm64.exe,
       PandaPad-Signed-PlayStore.apk and PandaPad-Signed-PlayStore.aab. The first three are for
       the GitHub release; the .aab is uploaded to Google Play (phones can't install it
       directly). The names carry no version (it's in the release's tag), so shortcuts and pins
       keep working after an update.
    6. Writes an .md5 file next to each GitHub file ("<hash>  <name>"), for people who want to
       check their download.

.EXAMPLE
    .\release.ps1
.EXAMPLE
    .\release.ps1 1.0.1
#>
param(
    # The new version, like 1.0.1. Asked for when left out.
    [string] $Version
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$csproj = Join-Path $root 'PandaPad_windows\src\PandaPad\PandaPad.csproj'
$pubspec = Join-Path $root 'PandaPad_mobile\pubspec.yaml'

# Reads a text file, remembering whether it starts with a UTF-8 BOM, so it's written back the same way.
function Read-TextFile([string] $path) {
    $bytes = [IO.File]::ReadAllBytes($path)
    $hasBom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
    $text = [Text.Encoding]::UTF8.GetString($bytes)
    if ($hasBom) { $text = $text.Substring(1) }
    return @{ Text = $text; Bom = $hasBom }
}

function Write-TextFile([string] $path, $file) {
    [IO.File]::WriteAllText($path, $file.Text, (New-Object Text.UTF8Encoding($file.Bom)))
}

function Stop-Release([string] $message) {
    Write-Host $message -ForegroundColor Red
    exit 1
}

# ---- Android release key ----

# The APK must be signed with the release key, never the debug key: Android only installs an
# update over an app signed with the same key. Checked before anything is changed.
$keyProperties = Join-Path $root 'PandaPad_mobile\android\key.properties'
if (-not (Test-Path $keyProperties)) {
    Stop-Release "No Android release key set up: $keyProperties is missing. Copy key.properties.example next to it and fill it in (see CONTRIBUTING.md). Nothing was changed."
}
$storeLine = Get-Content $keyProperties | Where-Object { $_ -match '^\s*storeFile\s*=' } | Select-Object -First 1
$storeFile = if ($storeLine) { ($storeLine -replace '^\s*storeFile\s*=\s*', '').Trim() } else { '' }
if (-not $storeFile) { Stop-Release "key.properties has no storeFile line. Nothing was changed." }
# Relative paths in key.properties are relative to android\app\, like Gradle reads them.
$storePath = if ([IO.Path]::IsPathRooted($storeFile)) { $storeFile } else { Join-Path $root "PandaPad_mobile\android\app\$storeFile" }
if (-not (Test-Path $storePath)) { Stop-Release "The keystore in key.properties wasn't found: $storePath. Nothing was changed." }

# ---- Current versions ----

$csprojFile = Read-TextFile $csproj
$pubspecFile = Read-TextFile $pubspec

$csprojMatch = [regex]::Match($csprojFile.Text, '<Version>([^<]+)</Version>')
if (-not $csprojMatch.Success) { Stop-Release "No <Version> found in $csproj" }
# "version: 1.0.0+3", or just "version: 1.0.0" (then Flutter uses build number 1).
$pubspecMatch = [regex]::Match($pubspecFile.Text, '(?m)^version:[ \t]*(\d+\.\d+\.\d+)(?:\+(\d+))?[ \t]*(?=\r?$)')
if (-not $pubspecMatch.Success) { Stop-Release "No 'version: x.y.z' line found in $pubspec" }

$windowsVersion = $csprojMatch.Groups[1].Value
$mobileVersion = $pubspecMatch.Groups[1].Value
$mobileBuild = if ($pubspecMatch.Groups[2].Success) { [int] $pubspecMatch.Groups[2].Value } else { 1 }

Write-Host ''
Write-Host 'Current versions' -ForegroundColor Cyan
Write-Host "  Windows app:  $windowsVersion"
Write-Host "  Phone app:    $mobileVersion (build $mobileBuild)"
Write-Host ''

# ---- New version ----

if (-not $Version) { $Version = Read-Host 'New version (e.g. 1.0.1), or Enter to cancel' }
$Version = $Version.Trim().TrimStart('v', 'V')
if (-not $Version) { Write-Host 'Cancelled. Nothing was changed.'; exit 0 }
if ($Version -notmatch '^\d+\.\d+\.\d+$') { Stop-Release "'$Version' isn't a version like 1.0.1. Nothing was changed." }

$newBuild = $mobileBuild + 1
foreach ($old in @($windowsVersion, $mobileVersion)) {
    if ([version] $Version -le [version] $old) {
        Write-Host "Note: $Version isn't newer than $old." -ForegroundColor Yellow
    }
}

# ---- Write it into both apps ----

$csprojFile.Text = $csprojFile.Text.Substring(0, $csprojMatch.Groups[1].Index) + $Version +
    $csprojFile.Text.Substring($csprojMatch.Groups[1].Index + $csprojMatch.Groups[1].Length)
$pubspecFile.Text = $pubspecFile.Text.Substring(0, $pubspecMatch.Index) +
    "version: $Version+$newBuild" +
    $pubspecFile.Text.Substring($pubspecMatch.Index + $pubspecMatch.Length)
Write-TextFile $csproj $csprojFile
Write-TextFile $pubspec $pubspecFile

Write-Host "Version set to $Version" -ForegroundColor Green
Write-Host "  Windows app:  PandaPad.csproj  <Version>$Version</Version>"
Write-Host "  Phone app:    pubspec.yaml     version: $Version+$newBuild"
Write-Host ''

# ---- Build ----

$out = Join-Path $root "release\$Version"
New-Item -ItemType Directory -Force $out | Out-Null

# The PC app for each kind of processor: (runtime, file name in the release). The updater picks
# the file matching the PC (PandaPad.Engine/Updates/Updater.cs), so keep the names in step.
$windowsBuilds = @(
    @{ Runtime = 'win-x64'; File = 'PandaPad.exe' },
    @{ Runtime = 'win-arm64'; File = 'PandaPad-arm64.exe' }
)

Push-Location (Join-Path $root 'PandaPad_windows')
try {
    # From scratch: nothing left over from earlier builds may end up in a release. Only the
    # Release output is cleaned; a Debug copy running from Visual Studio isn't touched.
    dotnet clean PandaPad.sln -c Release -nologo -v q
    if ($LASTEXITCODE -ne 0) { Stop-Release 'Cleaning the Windows build failed (see above).' }
    # Each processor has its own Release files (bin\Release\...\win-arm64 and so on), which the
    # clean above doesn't reach. Remove all Release output, so each build starts from nothing.
    Get-ChildItem src -Directory | ForEach-Object {
        foreach ($dir in @('bin\Release', 'obj\Release')) {
            $path = Join-Path $_.FullName $dir
            if (Test-Path $path) { Remove-Item -Recurse -Force $path }
        }
    }

    foreach ($build in $windowsBuilds) {
        Write-Host ''
        Write-Host "Building the Windows app for $($build.Runtime) (official build)..." -ForegroundColor Cyan
        $publishDir = Join-Path (Get-Location) "publish\$($build.Runtime)"
        if (Test-Path $publishDir) { Remove-Item -Recurse -Force $publishDir }

        dotnet publish src/PandaPad/PandaPad.csproj "-p:PublishProfile=Release-$($build.Runtime)" -nologo
        if ($LASTEXITCODE -ne 0) { Stop-Release 'The Windows build failed (see above). The new version is already written; run the script again after fixing it.' }
        Copy-Item (Join-Path $publishDir 'PandaPad.exe') (Join-Path $out $build.File) -Force
    }
}
finally { Pop-Location }

Write-Host ''
Write-Host 'Building the phone app (APK and App Bundle)...' -ForegroundColor Cyan
Push-Location (Join-Path $root 'PandaPad_mobile')
try {
    # From scratch as well. The build fetches the packages again by itself.
    flutter clean
    if ($LASTEXITCODE -ne 0) { Stop-Release 'Cleaning the phone build failed (see above).' }

    # The APK, for the GitHub release (people install it directly).
    flutter build apk --release
    if ($LASTEXITCODE -ne 0) { Stop-Release 'The APK build failed (see above). The new version is already written; run the script again after fixing it.' }

    # The App Bundle, for Google Play (Play makes the APKs for each phone from it).
    flutter build appbundle --release
    if ($LASTEXITCODE -ne 0) { Stop-Release 'The App Bundle build failed (see above). The new version is already written; run the script again after fixing it.' }
}
finally { Pop-Location }
Copy-Item (Join-Path $root 'PandaPad_mobile\build\app\outputs\flutter-apk\app-release.apk') (Join-Path $out 'PandaPad-Signed-PlayStore.apk') -Force
Copy-Item (Join-Path $root 'PandaPad_mobile\build\app\outputs\bundle\release\app-release.aab') (Join-Path $out 'PandaPad-Signed-PlayStore.aab') -Force

# ---- Checksums ----

# PandaPad.exe.md5 and so on next to the GitHub files, in the usual "<hash>  <name>" form, so
# people can check their download (md5sum -c PandaPad.exe.md5, or Get-FileHash -Algorithm MD5).
# The .aab goes to Google Play, not to people, so it gets none.
foreach ($name in @($windowsBuilds | ForEach-Object { $_.File }) + 'PandaPad-Signed-PlayStore.apk') {
    $file = Join-Path $out $name
    $md5 = (Get-FileHash -Path $file -Algorithm MD5).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText("$file.md5", "$md5  $name`n", (New-Object Text.ASCIIEncoding))
}

# ---- Done ----

Write-Host ''
Write-Host "PandaPad $Version is ready:" -ForegroundColor Green
Get-ChildItem $out | ForEach-Object { Write-Host ("  {0,-36} {1,8:N1} MB" -f $_.Name, ($_.Length / 1MB)) }
Write-Host "  in $out"
Write-Host ''
Write-Host "Next: commit the version change, then make a GitHub release with tag v$Version and attach all the files above except PandaPad-Signed-PlayStore.aab."
Write-Host "      Upload PandaPad-Signed-PlayStore.aab to Google Play (Play Console, a new release in the testing or production track)."
