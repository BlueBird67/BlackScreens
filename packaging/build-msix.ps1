# Fabrique le paquet MSIX du Microsoft Store dans artifacts\store.
#   powershell -ExecutionPolicy Bypass -File packaging\build-msix.ps1
# L'identite vient de store-identity.json (Partner Center > Identite du produit).
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$project = Join-Path $root 'BlackScreens.csproj'
$toolsVersion = '10.0.28000.3231'

function Invoke-Tool([string]$exe, [string[]]$arguments) {
    $output = & $exe @arguments
    if ($LASTEXITCODE -ne 0) { $output | Write-Host; throw "$(Split-Path $exe -Leaf) : erreur $LASTEXITCODE" }
}

$identity = Get-Content (Join-Path $PSScriptRoot 'store-identity.json') -Raw -Encoding UTF8 | ConvertFrom-Json
[xml]$csproj = Get-Content $project -Raw -Encoding UTF8
$fullVersion = [string]($csproj.Project.PropertyGroup.Version | Where-Object { $_ })
# Le Store demande quatre nombres et se reserve le dernier : 1.15.0-beta1 -> 1.15.0.0
$version = ($fullVersion -split '-')[0] + '.0'

# Dossier neuf a chaque fois : aucun ancien fichier ne peut entrer dans le paquet
$work = Join-Path $root ("artifacts\store\{0}-{1:yyyyMMdd-HHmmss}" -f $version, (Get-Date))
$content = Join-Path $work 'content'
New-Item -ItemType Directory $content | Out-Null

Write-Host "BlackScreens $fullVersion -> paquet $version"
Invoke-Tool 'dotnet' @('restore', $project, '-r', 'win-x64', '-p:PackMsix=true', '-v', 'q')
Invoke-Tool 'dotnet' @('publish', $project, '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true', '-p:DebugType=none', '-p:PackMsix=true', '-nologo', '-v', 'q', '-o', $content)

$packages = ((& dotnet nuget locals global-packages --list) -split 'global-packages:\s*')[1].Trim()
$tools = Join-Path $packages "microsoft.windows.sdk.buildtools\$toolsVersion\bin"
$makeappx = (Get-ChildItem $tools -Recurse -Filter makeappx.exe | Where-Object { $_.Directory.Name -eq 'x64' } | Select-Object -First 1).FullName
$makepri = Join-Path (Split-Path $makeappx) 'makepri.exe'

$manifest = Get-Content (Join-Path $PSScriptRoot 'AppxManifest.xml') -Raw -Encoding UTF8
$values = @{ Name = $identity.Name; Publisher = $identity.Publisher; PublisherDisplayName = $identity.PublisherDisplayName; DisplayName = $identity.DisplayName; Version = $version }
foreach ($key in $values.Keys) {
    $manifest = $manifest.Replace("@$key@", [Security.SecurityElement]::Escape($values[$key]))
}
$manifestFile = Join-Path $content 'AppxManifest.xml'
[IO.File]::WriteAllText($manifestFile, $manifest)

$assets = New-Item -ItemType Directory (Join-Path $content 'Assets')
Get-ChildItem (Join-Path $PSScriptRoot 'Assets') -Filter *.png | Where-Object Name -notlike 'StoreListing*' | Copy-Item -Destination $assets

# Index des icones par taille
$priConfig = Join-Path $work 'priconfig.xml'
Invoke-Tool $makepri @('createconfig', '/cf', $priConfig, '/dq', 'en-US_fr-FR', '/o')
# Un seul fichier d'index : le paquet n'est pas decoupe par langue
[xml]$pri = Get-Content $priConfig -Raw
$pri.resources.packaging | Where-Object { $_ } | ForEach-Object { [void]$pri.resources.RemoveChild($_) }
$pri.Save($priConfig)
Invoke-Tool $makepri @('new', '/pr', $content, '/cf', $priConfig, '/mn', $manifestFile, '/of', (Join-Path $content 'resources.pri'), '/o')

$msix = Join-Path $work "BlackScreens-$version-x64.msix"
Invoke-Tool $makeappx @('pack', '/d', $content, '/p', $msix, '/o')

Write-Host ("Paquet pret : {0} ({1:N0} Mo)" -f $msix, ((Get-Item $msix).Length / 1MB))
if ($identity.Provisional) {
    Write-Warning "Identite provisoire : ce paquet sera refuse par le Store. Completez packaging\store-identity.json et mettez Provisional a false."
}
