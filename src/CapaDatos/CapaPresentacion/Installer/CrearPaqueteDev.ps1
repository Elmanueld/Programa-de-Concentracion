param(
    [Parameter(Mandatory = $true)] [string]$CommitSha,
    [Parameter(Mandatory = $true)] [string]$SalidaSitio
)

$ErrorActionPreference = 'Stop'
if ($CommitSha -notmatch '^[0-9a-fA-F]{40}$') { throw 'El SHA del build DEV no es válido.' }
$CommitSha = $CommitSha.ToLowerInvariant()

$raizPresentacion = Split-Path -Parent $PSScriptRoot
$salidaRelease = Join-Path $raizPresentacion 'bin\Release'
$sitio = [IO.Path]::GetFullPath($SalidaSitio)
$raizPaquete = Join-Path $sitio 'dev'
$carpetaBuild = Join-Path $raizPaquete ('builds\' + $CommitSha)
$carpetaAplicacion = Join-Path $carpetaBuild 'ProgramaConcentracion'
$rutaZip = Join-Path $carpetaBuild 'ProgramaConcentracion-DEV.zip'
$rutaExe = Join-Path $salidaRelease 'ProgramaConcentracion.exe'
if (-not (Test-Path -LiteralPath $rutaExe)) { throw 'Primero compila CapaPresentacion en configuración Release.' }

$info = [Diagnostics.FileVersionInfo]::GetVersionInfo($rutaExe)
$versionInformativaEsperada = 'DEV+' + $CommitSha
$versionArchivo = $info.FileVersion
$versionNumerica = [Version]::MinValue
if ($info.ProductName -ne 'Programa de Concentración' -or
    $info.ProductVersion -ne $versionInformativaEsperada -or
    -not [Version]::TryParse($versionArchivo, [ref]$versionNumerica)) {
    throw 'El ejecutable compilado no contiene la identidad DEV esperada.'
}

New-Item -ItemType Directory -Path $carpetaAplicacion -Force | Out-Null
New-Item -ItemType Directory -Path $raizPaquete -Force | Out-Null
$archivos = Get-ChildItem -LiteralPath $salidaRelease -File -Recurse | Where-Object {
    $_.Extension -notin '.pdb', '.xml' -and $_.Name -notlike '*.vshost.*'
}
foreach ($archivo in $archivos) {
    $relativa = $archivo.FullName.Substring($salidaRelease.TrimEnd('\').Length).TrimStart('\')
    $destino = Join-Path $carpetaAplicacion $relativa
    New-Item -ItemType Directory -Path (Split-Path -Parent $destino) -Force | Out-Null
    Copy-Item -LiteralPath $archivo.FullName -Destination $destino -Force
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ActualizarDev.ps1') `
    -Destination (Join-Path $carpetaAplicacion 'ActualizarDev.ps1') -Force

Compress-Archive -Path (Join-Path $carpetaBuild 'ProgramaConcentracion') `
    -DestinationPath $rutaZip -CompressionLevel Optimal -Force
$hash = (Get-FileHash -LiteralPath $rutaZip -Algorithm SHA256).Hash.ToUpperInvariant()
$assetUrl = 'https://elmanueld.github.io/Programa-de-Concentracion/dev/builds/' +
    $CommitSha + '/ProgramaConcentracion-DEV.zip'
$manifiesto = [ordered]@{
    channel = 'DEV'
    product = 'Programa de Concentración'
    commit = $CommitSha
    fileVersion = $versionArchivo
    assetUrl = $assetUrl
    sha256 = $hash
}
$json = $manifiesto | ConvertTo-Json -Depth 4
[IO.File]::WriteAllText((Join-Path $raizPaquete 'latest.json'), $json, [Text.UTF8Encoding]::new($false))
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'InstalarDev.ps1') `
    -Destination (Join-Path $raizPaquete 'InstalarDev.ps1') -Force

$pagina = @'
<!doctype html>
<html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Programa de Concentración DEV</title>
<body><main><h1>Programa de Concentración DEV</h1>
<p>Canal de pruebas. Descarga y ejecuta <a href="InstalarDev.ps1">InstalarDev.ps1</a> para instalarlo en una carpeta separada de STABLE.</p>
<p>Build actual: <a href="latest.json">ver manifiesto</a>.</p></main></body></html>
'@
[IO.File]::WriteAllText((Join-Path $raizPaquete 'index.html'), $pagina, [Text.UTF8Encoding]::new($false))

$paginaRaiz = @'
<!doctype html>
<html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<meta http-equiv="refresh" content="0; url=dev/">
<title>Programa de Concentración</title>
<body><main><h1>Programa de Concentración</h1>
<p>Abriendo el canal DEV. Si no ocurre automáticamente, <a href="dev/">continúa aquí</a>.</p></main></body></html>
'@
[IO.File]::WriteAllText((Join-Path $sitio 'index.html'), $paginaRaiz, [Text.UTF8Encoding]::new($false))
Write-Host "Paquete DEV creado: $rutaZip"
Write-Host "SHA256: $hash"
