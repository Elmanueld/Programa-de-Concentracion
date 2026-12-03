# Pruebas ejecutables desde Visual Studio

Abre `Programa-de-Concentracion.slnx` y ejecuta **Prueba > Ejecutar todas las pruebas**. Los dos proyectos MSTest aparecen en el Explorador de pruebas y los casos se agrupan mediante categorías en español:

- `VisualStudioTests`: cuentas y acceso, privacidad por usuario, tareas, aplicaciones, sitios web, relaciones, descansos, configuración, apariencia, interfaz y actualizadores STABLE/DEV.
- `Backend.VisualStudioTests`: verificación de correo, registro, recuperación de cuenta y contratos de API. Los servicios usan repositorios y remitentes falsos.

Las pruebas WinForms deben ejecutarse en Windows; los formularios se crean en un hilo STA. El SMTP de la aplicación funciona desde el Backend; los casos automatizados usan un remitente falso para no enviar correos. Los escenarios backend tampoco necesitan SQL remoto. `VisualStudioTests` incluye directamente `PruebasInterfaz.cs`; no depende de cargar el antiguo ejecutable `Pruebas.exe` para acceder a esa clase.

## Ejecución desde PowerShell

Para compilar las pruebas de WinForms .NET Framework 4.8, usa MSBuild y VSTest instalados con Visual Studio:

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" `
  tests/VisualStudioTests/ProgramaConcentracion.VisualStudioTests.csproj /restore /t:Rebuild /p:Configuration=Release
& "C:\Program Files\Microsoft Visual Studio\2022\Community\Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe" `
  tests/VisualStudioTests/bin/Release/net48/ProgramaConcentracion.VisualStudioTests.dll /Logger:console
dotnet test tests/Backend.VisualStudioTests/Backend.VisualStudioTests.csproj --configuration Release
```

## Categorías en el Explorador de pruebas

Los casos tienen nombres en español y `TestCategory` para filtrarlos por área. Los cuatro casos del Backend tienen tanto la categoría `Backend` como su función (`Registro de cuenta`, `Verificación de correo`, `Recuperación de cuenta` o `Contratos de API`). El inventario en `docs/tests/Inventario_pruebas_v1.0.md` explica uno por uno los 38 métodos MSTest.

## Alcance y límites actuales

Estas pruebas ejecutan reglas de validación, aislamiento de propietario previo a base de datos, presentación WinForms, vista previa de apariencia, contratos y escenarios de backend con dobles. No simulan un servidor SQL ni comprueban CRUD integrado con datos persistidos. Tampoco alteran Registro de Windows, Firewall, proxy, procesos reales, archivos personales ni la cuenta del usuario. El SMTP operativo de la aplicación se sustituye por un remitente falso para no enviar correos desde la suite. Los recorridos exitosos de CRUD, sincronización offline, temporizadores/bloqueos en el sistema y preferencias guardadas requieren puertos de prueba o adaptadores aislados antes de poder probarse de forma automática; no se consideran cubiertos por los tests actuales.
