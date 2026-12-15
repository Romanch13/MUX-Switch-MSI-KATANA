[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    $bad = @(Get-ChildItem 'src' -Recurse -File | Where-Object {
        $_.FullName -notmatch '[\\/](bin|obj)[\\/]' -and $_.Extension -in '.dll','.sys','.exe','.mof'
    })
    if ($bad.Count) { throw 'Use a clean source tree without vendor binaries for this check.' }
    dotnet restore src/Katana.csproj -r win-x64 --locked-mode
    if ($LASTEXITCODE) {throw 'Restore failed'}
    $out = Join-Path 'artifacts' ('check-'+[guid]::NewGuid().ToString('N'))
    dotnet publish src/Katana.csproj -c Release -r win-x64 --self-contained true --no-restore -o $out
    if ($LASTEXITCODE) {throw 'Publish failed'}
    $exe = Join-Path $out 'Katana.exe'
    $checks = @(& $exe --tests | ForEach-Object { $_ })
    if ($LASTEXITCODE -ne 0 -or $checks.Count -eq 0 -or @($checks | Where-Object {$_ -match '^PASS '}).Count -eq 0) {throw 'Katana tests failed'}
    $checks
    Copy-Item README.md,Recovery.md -Destination $out
    Copy-Item licenses -Destination $out -Recurse
    Write-Output "Local build: $out"
} finally {Pop-Location}
