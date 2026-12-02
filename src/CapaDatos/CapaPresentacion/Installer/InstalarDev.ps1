$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$base = 'https://elmanueld.github.io/Programa-de-Concentracion/dev'
$manifiestoUrl = $base + '/latest.json?t=' + [DateTime]::UtcNow.Ticks
$temporal = Join-Path $env:TEMP ('ProgramaConcentracion-DEV-' + [Guid]::NewGuid().ToString('N'))
$destino = Join-Path $env:LOCALAPPDATA 'Programa-de-Concentracion\DEV\ProgramaConcentracion'
New-Item -ItemType Directory -Path $temporal -Force | Out-Null
try {
    $manifiestoPath = Join-Path $temporal 'latest.json'
    Invoke-WebRequest -Uri $manifiestoUrl -OutFile $manifiestoPath -UseBasicParsing -Proxy $null -TimeoutSec 30
    $manifiesto = Get-Content -LiteralPath $manifiestoPath -Raw | ConvertFrom-Json
    if ($manifiesto.channel -cne 'DEV' -or $manifiesto.product -cne 'Programa de Concentración' -or
        $manifiesto.commit -notmatch '^[0-9a-fA-F]{40}$' -or
        $manifiesto.fileVersion -notmatch '^\d+\.\d+\.\d+\.\d+$' -or
        $manifiesto.sha256 -notmatch '^[0-9a-fA-F]{64}$') {
        throw 'El manifiesto del canal DEV no es válido.'
    }
    $urlEsperada = $base + '/builds/' + $manifiesto.commit.ToLowerInvariant() + '/ProgramaConcentracion-DEV.zip'
    if ($manifiesto.assetUrl -cne $urlEsperada) { throw 'La URL del paquete DEV no coincide con su commit.' }

    $zipPath = Join-Path $temporal 'ProgramaConcentracion-DEV.zip'
    Invoke-WebRequest -Uri $urlEsperada -OutFile $zipPath -UseBasicParsing -Proxy $null -TimeoutSec 90
    $hash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash
    if ($hash -cne $manifiesto.sha256.ToUpperInvariant()) { throw 'La integridad del paquete DEV no coincide.' }

    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead($zipPath)
    try {
        foreach ($entry in $zip.Entries) {
            $ruta = $entry.FullName.Replace('\', '/')
            if ([IO.Path]::IsPathRooted($entry.FullName) -or
                $ruta.Split('/') -contains '..' -or
                -not $ruta.StartsWith('ProgramaConcentracion/', [StringComparison]::OrdinalIgnoreCase)) {
                throw 'El paquete DEV contiene una ruta inesperada.'
            }
        }
        if (-not ($zip.Entries | Where-Object FullName -EQ 'ProgramaConcentracion/ProgramaConcentracion.exe') -or
            -not ($zip.Entries | Where-Object FullName -EQ 'ProgramaConcentracion/ActualizarDev.ps1')) {
            throw 'El paquete DEV está incompleto.'
        }
        [IO.Compression.ZipFile]::ExtractToDirectory($zipPath, $temporal)
    }
    finally { $zip.Dispose() }

    $appOrigen = Join-Path $temporal 'ProgramaConcentracion'
    $exeOrigen = Join-Path $appOrigen 'ProgramaConcentracion.exe'
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($exeOrigen)
    $nombreProductoReal = ([string]$info.ProductName).Trim()
    $versionProductoReal = ([string]$info.ProductVersion).Trim()
    $versionArchivoReal = ([string]$info.FileVersion).Trim()
    $versionProductoEsperada = 'DEV+' + $manifiesto.commit.ToLowerInvariant()
    $versionArchivoEsperada = ([string]$manifiesto.fileVersion).Trim()
    if (-not [String]::Equals($nombreProductoReal, 'Programa de Concentración', [StringComparison]::OrdinalIgnoreCase) -or
        -not [String]::Equals($versionProductoReal, $versionProductoEsperada, [StringComparison]::OrdinalIgnoreCase) -or
        -not [String]::Equals($versionArchivoReal, $versionArchivoEsperada, [StringComparison]::OrdinalIgnoreCase)) {
        throw ('El ejecutable no coincide con la identidad descrita en el manifiesto. ' +
            "Producto='$nombreProductoReal'; versión informativa='$versionProductoReal'; versión de archivo='$versionArchivoReal'. " +
            "Esperado: producto='Programa de Concentración'; versión informativa='$versionProductoEsperada'; versión de archivo='$versionArchivoEsperada'.")
    }

    New-Item -ItemType Directory -Path $destino -Force | Out-Null
    Get-ChildItem -LiteralPath $appOrigen -File -Recurse | ForEach-Object {
        $relativa = $_.FullName.Substring($appOrigen.Length).TrimStart('\')
        $rutaDestino = Join-Path $destino $relativa
        New-Item -ItemType Directory -Path (Split-Path -Parent $rutaDestino) -Force | Out-Null
        Copy-Item -LiteralPath $_.FullName -Destination $rutaDestino -Force
    }

    $carpetaProgramas = [Environment]::GetFolderPath('Programs')
    New-Item -ItemType Directory -Path $carpetaProgramas -Force | Out-Null
    $atajo = Join-Path $carpetaProgramas 'Programa de Concentración DEV.lnk'
    $shell = New-Object -ComObject WScript.Shell
    $link = $shell.CreateShortcut($atajo)
    $link.TargetPath = Join-Path $destino 'ProgramaConcentracion.exe'
    $link.Arguments = '--mostrar'
    $link.WorkingDirectory = $destino
    $link.Save()
    Start-Process -FilePath $link.TargetPath -ArgumentList '--mostrar' -WorkingDirectory $destino
    Write-Host 'Programa de Concentración DEV instalado en:' $destino
}
finally {
    Remove-Item -LiteralPath $temporal -Recurse -Force -ErrorAction SilentlyContinue
}
