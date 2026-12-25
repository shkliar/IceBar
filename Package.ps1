[CmdletBinding()]
param([string]$Destination = (Join-Path $PSScriptRoot 'dist'))
$ErrorActionPreference = 'Stop'
$version = '2.0.0-beta.1'
$app = Get-Item -LiteralPath (Join-Path $PSScriptRoot 'IceBar.exe')
if ($app.VersionInfo.ProductVersion -ne $version) { throw 'Build IceBar 2.0 Beta 1 first.' }
if (Test-Path -LiteralPath $Destination) { throw 'Use a new output directory.' }
$target = (New-Item -ItemType Directory -Path $Destination).FullName
$portable = Join-Path $target "IceBar-$version-win-x64-portable.zip"
$exe = Join-Path $target 'IceBar.exe'
$contents = @('IceBar.exe','START-HERE.txt','RECOVERY.md','LICENSE','THIRD-PARTY-NOTICES.txt','CHANGELOG.md')
$paths = foreach ($item in $contents) { (Get-Item -LiteralPath (Join-Path $PSScriptRoot $item)).FullName }
Copy-Item -LiteralPath $app.FullName -Destination $exe
Compress-Archive -LiteralPath $paths -DestinationPath $portable -CompressionLevel Optimal
$lines = foreach ($item in @($exe,$portable)) {
    $digest = (Get-FileHash -LiteralPath $item -Algorithm SHA256).Hash.ToLowerInvariant()
    $digest + '  ' + [IO.Path]::GetFileName($item)
}
$lines | Set-Content -Encoding ASCII -LiteralPath (Join-Path $target 'SHA256SUMS.txt')
$lines
