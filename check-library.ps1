$ErrorActionPreference = 'Stop'
$plugin = Join-Path $PSScriptRoot 'Multijugador-2026\Assets\Plugins\BaseDLL.dll'
$searchFolders = @(
    (Join-Path $PSScriptRoot 'BaseDLL_Standalone\BaseDLL\bin\Release'),
    (Join-Path $PSScriptRoot 'Multijugador-2026\Builds'),
    (Join-Path $PSScriptRoot 'Release')
)
$shortHashLength = 8

function Get-ShortHash([string]$path) {
    return (Get-FileHash $path -Algorithm SHA256).Hash.Substring(0, $shortHashLength).ToLowerInvariant()
}

function Get-RepositoryPath([string]$path) {
    return $path.Substring($PSScriptRoot.Length + 1)
}

if (-not (Test-Path $plugin)) { throw "Missing $plugin. Build the library first: dotnet build BaseDLL_Standalone\BaseDLL -c Release" }

$pluginHash = Get-ShortHash $plugin
$copyCount = 0
$differentCount = 0
Write-Output "Unity plugin: $pluginHash  $((Get-Item $plugin).LastWriteTime.ToString('dd/MM HH:mm'))"
Write-Output ''

foreach ($folder in $searchFolders) {
    if (-not (Test-Path $folder)) {
        Write-Output "missing: $(Get-RepositoryPath $folder)"
        continue
    }

    foreach ($copy in Get-ChildItem $folder -Recurse -Filter 'BaseDLL.dll') {
        $copyHash = Get-ShortHash $copy.FullName
        $copyCount++
        $state = 'same'

        if ($copyHash -ne $pluginHash) {
            $state = 'DIFFERENT'
            $differentCount++
        }

        Write-Output ('{0}  {1,-9}  {2}  {3}' -f $copyHash, $state, $copy.LastWriteTime.ToString('dd/MM HH:mm'), (Get-RepositoryPath $copy.FullName))
    }
}

Write-Output ''

if ($differentCount -gt 0) {
    Write-Output "$differentCount of $copyCount copies differ from the Unity plugin."
    exit 1
}

Write-Output "All $copyCount copies match the Unity plugin."
