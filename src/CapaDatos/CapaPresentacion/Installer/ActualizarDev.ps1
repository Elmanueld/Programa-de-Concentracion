param(
    [Parameter(Mandatory = $true)] [string]$Origen,
    [Parameter(Mandatory = $true)] [string]$Destino,
    [Parameter(Mandatory = $true)] [string]$Ejecutable,
    [Parameter(Mandatory = $true)] [string]$Commit,
    [Parameter(Mandatory = $true)] [int]$ProcessId,
    [switch]$Reiniciar
)

$ErrorActionPreference = 'Stop'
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
if ($info.ProductName -ne 'Programa de Concentración' -or $info.ProductVersion -ne "DEV+$Commit") {
    throw 'El ejecutable descargado no coincide con el build DEV validado.'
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
if (-not $mutex.WaitOne(0)) { exit 0 }
try {
    $limite = [DateTime]::UtcNow.AddMinutes(3)
    while (Get-Process -Id $ProcessId -ErrorAction SilentlyContinue) {
        if ([DateTime]::UtcNow -ge $limite) { throw 'El programa DEV no terminó a tiempo para actualizarse.' }
        Start-Sleep -Seconds 1
    }

    New-Item -ItemType Directory -Path $destinoCompleto -Force | Out-Null
    $archivos = Get-ChildItem -LiteralPath $raizOrigen -File -Recurse
    foreach ($archivo in $archivos) {
        $relativa = $archivo.FullName.Substring($raizOrigen.Length).TrimStart('\')
        $rutaDestino = Join-Path $destinoCompleto $relativa
        New-Item -ItemType Directory -Path (Split-Path -Parent $rutaDestino) -Force | Out-Null
        Copy-Item -LiteralPath $archivo.FullName -Destination $rutaDestino -Force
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
    if ($Reiniciar -and (Test-Path -LiteralPath $ejecutableCompleto)) {
        Start-Process -FilePath $ejecutableCompleto -ArgumentList '--mostrar' -WorkingDirectory $destinoCompleto
    }
}
finally {
    $mutex.ReleaseMutex()
    $mutex.Dispose()
}
