param(
    [Parameter(Mandatory = $true)] [string]$Origen,
    [Parameter(Mandatory = $true)] [string]$Destino,
    [Parameter(Mandatory = $true)] [string]$Ejecutable,
    [Parameter(Mandatory = $true)] [string]$Commit,
    [Parameter(Mandatory = $true)] [int]$ProcessId,
    [switch]$Reiniciar
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$registro = Join-Path $env:LOCALAPPDATA 'Programa-de-Concentracion-DEV\Logs\actualizacion.log'

function Escribir-RegistroActualizacion([string]$Mensaje) {
    try {
        $carpetaRegistro = Split-Path -Parent $registro
        New-Item -ItemType Directory -Path $carpetaRegistro -Force | Out-Null
        $linea = '[' + [DateTime]::Now.ToString('s') + '] ' + $Mensaje + [Environment]::NewLine
        [IO.File]::AppendAllText($registro, $linea, [Text.UTF8Encoding]::new($false))
    }
    catch { }
}

function Copiar-ArchivoConReintentos([string]$OrigenArchivo, [string]$DestinoArchivo) {
    $maximoIntentos = 60
    for ($intento = 1; $intento -le $maximoIntentos; $intento++) {
        try {
            Copy-Item -LiteralPath $OrigenArchivo -Destination $DestinoArchivo -Force -ErrorAction Stop
            return
        }
        catch {
            $codigoError = $_.Exception.HResult -band 0xFFFF
            $archivoEnUso = $codigoError -eq 32 -or $codigoError -eq 33 -or
                $_.Exception.Message -match 'being used by another process|en uso por otro proceso'
            if (-not $archivoEnUso -or $intento -eq $maximoIntentos) { throw }
            if ($intento -eq 1 -or $intento % 10 -eq 0) {
                Escribir-RegistroActualizacion ('Archivo ocupado; reintento ' + $intento + '/' +
                    $maximoIntentos + ': ' + $DestinoArchivo)
            }
            Start-Sleep -Seconds 1
        }
    }
}

function Invocar-ActualizacionDev {
    if ($Commit -notmatch '^[0-9a-fA-F]{40}$') { throw 'El SHA del build DEV no es válido.' }

    $raizEsperada = Join-Path $env:LOCALAPPDATA 'Programa-de-Concentracion\DEV\ProgramaConcentracion'
    $destinoCompleto = [IO.Path]::GetFullPath($Destino).TrimEnd('\')
    if (-not [String]::Equals($destinoCompleto, [IO.Path]::GetFullPath($raizEsperada).TrimEnd('\'),
        [StringComparison]::OrdinalIgnoreCase)) {
        throw 'El actualizador DEV solo puede modificar su carpeta de instalación por usuario.'
    }

    $raizOrigen = (Resolve-Path -LiteralPath $Origen).Path.TrimEnd('\')
    $ejecutableOrigen = Join-Path $raizOrigen 'ProgramaConcentracion.exe'
    if (-not (Test-Path -LiteralPath $ejecutableOrigen) -or
        -not (Test-Path -LiteralPath (Join-Path $raizOrigen 'ActualizarDev.ps1'))) {
        throw 'El paquete DEV no contiene el ejecutable o el actualizador esperado.'
    }
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($ejecutableOrigen)
    $productoEsperado = 'Programa de Concentraci' + [char]0x00F3 + 'n'
    $versionEsperada = 'DEV+' + $Commit.Trim()
    Escribir-RegistroActualizacion ('Validando paquete. Producto=[' + $info.ProductName + '], versión=[' +
        $info.ProductVersion + '], commit=[' + $Commit + '].')
    if (-not [String]::Equals(($info.ProductName -as [string]).Trim(), $productoEsperado,
            [StringComparison]::OrdinalIgnoreCase) -or
        -not [String]::Equals(($info.ProductVersion -as [string]).Trim(), $versionEsperada,
            [StringComparison]::OrdinalIgnoreCase)) {
        throw 'La identidad del ejecutable descargado no coincide con el build DEV validado.'
    }

    $ejecutableCompleto = [IO.Path]::GetFullPath($Ejecutable)
    if (-not [String]::Equals($ejecutableCompleto, (Join-Path $destinoCompleto 'ProgramaConcentracion.exe'),
        [StringComparison]::OrdinalIgnoreCase)) {
        throw 'La ruta del ejecutable DEV no coincide con la carpeta de destino.'
    }
    $proceso = Get-Process -Id $ProcessId -ErrorAction SilentlyContinue
    if ($proceso -and $proceso.ProcessName -ne 'ProgramaConcentracion') {
        throw 'El proceso que inició la actualización ya no corresponde al programa.'
    }

    $mutex = New-Object System.Threading.Mutex($false, 'Local\ProgramaConcentracionActualizadorDEV')
    $adquirido = $false
    try {
        $adquirido = $mutex.WaitOne(0)
        if (-not $adquirido) { throw 'Ya hay otra actualización DEV en curso.' }

        $limite = [DateTime]::UtcNow.AddMinutes(3)
        while (Get-Process -Id $ProcessId -ErrorAction SilentlyContinue) {
            if ([DateTime]::UtcNow -ge $limite) { throw 'El programa DEV no terminó a tiempo para actualizarse.' }
            Start-Sleep -Seconds 1
        }

        Escribir-RegistroActualizacion ('Aplicando el build ' + $Commit + ' en ' + $destinoCompleto + '.')
        New-Item -ItemType Directory -Path $destinoCompleto -Force | Out-Null
        $archivos = Get-ChildItem -LiteralPath $raizOrigen -File -Recurse
        foreach ($archivo in $archivos) {
            $relativa = $archivo.FullName.Substring($raizOrigen.Length).TrimStart('\')
            $rutaDestino = Join-Path $destinoCompleto $relativa
            New-Item -ItemType Directory -Path (Split-Path -Parent $rutaDestino) -Force | Out-Null
            Copiar-ArchivoConReintentos $archivo.FullName $rutaDestino
        }

        $ejecutableInstalado = Join-Path $destinoCompleto 'ProgramaConcentracion.exe'
        $infoInstalado = [Diagnostics.FileVersionInfo]::GetVersionInfo($ejecutableInstalado)
        if (-not [String]::Equals(($infoInstalado.ProductVersion -as [string]).Trim(), $versionEsperada,
            [StringComparison]::OrdinalIgnoreCase)) {
            throw 'La copia terminó, pero el ejecutable instalado no tiene la identidad DEV esperada.'
        }

        $atajo = Join-Path ([Environment]::GetFolderPath('Programs')) 'Programa de Concentración DEV.lnk'
        if (Test-Path -LiteralPath $atajo) {
            $shell = New-Object -ComObject WScript.Shell
            $link = $shell.CreateShortcut($atajo)
            $link.TargetPath = $ejecutableCompleto
            $link.Arguments = '--mostrar'
            $link.WorkingDirectory = $destinoCompleto
            $link.Save()
        }

        Escribir-RegistroActualizacion ('Actualización completada. Versión instalada: ' + $infoInstalado.ProductVersion + '.')
        if ($Reiniciar) {
            Start-Process -FilePath $ejecutableCompleto -ArgumentList '--mostrar' -WorkingDirectory $destinoCompleto
        }
    }
    finally {
        if ($adquirido) { $mutex.ReleaseMutex() }
        $mutex.Dispose()
    }
}

try {
    Escribir-RegistroActualizacion ('Iniciando actualización para el commit ' + $Commit + '.')
    Invocar-ActualizacionDev
}
catch {
    $detalle = $_.Exception.Message
    Escribir-RegistroActualizacion ('ERROR: ' + $detalle)
    try {
        Add-Type -AssemblyName System.Windows.Forms
        [void][System.Windows.Forms.MessageBox]::Show(
            "No se pudo completar la actualización DEV.`r`n`r`n$detalle`r`n`r`nRegistro: $registro",
            'No se pudo actualizar', [System.Windows.Forms.MessageBoxButtons]::OK,
            [System.Windows.Forms.MessageBoxIcon]::Error)
    }
    catch { Write-Error $detalle }
}
