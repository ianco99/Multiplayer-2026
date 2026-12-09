param(
    [ValidateSet('Server', 'Client')]
    [string]$Authority = 'Server',
    [ValidateRange(0, 4)]
    [int]$Clients = 2,
    [switch]$Repack
)

$ErrorActionPreference = 'Stop'
$staging = Join-Path $PSScriptRoot 'Release\staging'
$matchmaker = Join-Path $staging '2-Matchmaker\Matchmaker.exe'
$clientFolders = @{ Server = '8-ClienteNoAutoritativo'; Client = '7-ClienteAutoritativo' }
$client = Join-Path $staging (Join-Path $clientFolders[$Authority] 'NetBananaArena.exe')
$windowWidth = 960
$windowHeight = 540

if ($Repack -or -not (Test-Path $matchmaker) -or -not (Test-Path $client)) {
    & (Join-Path $PSScriptRoot 'package-release.ps1') -SkipZip
}

Start-Process -FilePath $matchmaker -WorkingDirectory (Split-Path $matchmaker)

for ($i = 1; $i -le $Clients; $i++) {
    Start-Process -FilePath $client -WorkingDirectory (Split-Path $client) -ArgumentList '-screen-fullscreen', '0', '-screen-width', $windowWidth, '-screen-height', $windowHeight
}

Write-Output "Matchmaker and $Clients client(s) started ($Authority authority)."
Write-Output 'Give each client a different player name and press Play in each one.'
Write-Output 'To use the Unity editor as one of the players, run with -Clients 1 -Authority Server and press Play in the Menu scene.'
Write-Output 'Type quit in the matchmaker window to close it and every server it started.'
