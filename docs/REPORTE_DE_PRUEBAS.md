# Reporte de pruebas

Fecha de ejecución: 3 de diciembre de 2026. Base: suite MSTest local de esta revisión. No se hizo push, merge ni publicación durante esta validación.

## Evidencia ejecutada

| Verificación | Resultado |
|---|---|
| Recompilación Release de `VisualStudioTests` con MSBuild de Visual Studio 2022 | Aprobada, 0 errores. |
| Suite de cliente WinForms con VSTest | **34 aprobadas, 0 fallidas.** |
| `dotnet test` del cliente después de compilar con MSBuild (`--no-build`) | **34 aprobadas, 0 fallidas.** |
| Suite de backend con `dotnet test` | **4 aprobadas, 0 fallidas.** |
| Casos de login y paginador después de corregir la referencia a interfaz | **2 aprobados, 0 fallidos**; también incluidos en las 34 pruebas anteriores. |
| `git diff --check` en los cambios de pruebas | Aprobado en la revisión previa. |
| SQL remoto / MonsterASP | No ejecutado. |
| SMTP de la aplicación | Operativo desde el Backend. La suite usa un remitente falso para no mandar mensajes durante los tests. |

Las 4 pruebas MSTest del backend invocan cuatro escenarios del ejecutable `Backend.Tests`, que reporta 38 comprobaciones internas. No debe confundirse el número de métodos MSTest (38 entre cliente y backend) con el número de aserciones internas de ese ejecutable.

La compilación Release reportó una advertencia preexistente: `CS0169`, el campo `flApp` sin uso en `frmSeleccionarApp.Designer.cs`. La compilación terminó correctamente.

## Cómo se ejecutó

La suite de cliente necesita Visual Studio/MSBuild y VSTest porque es WinForms sobre .NET Framework 4.8. Los escenarios de interfaz corren en STA. El Backend está en .NET 9.

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" `
  tests/VisualStudioTests/ProgramaConcentracion.VisualStudioTests.csproj /restore /t:Rebuild /p:Configuration=Release
& "C:\Program Files\Microsoft Visual Studio\2022\Community\Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe" `
  tests/VisualStudioTests/bin/Release/net48/ProgramaConcentracion.VisualStudioTests.dll /Logger:console
dotnet test tests/Backend.VisualStudioTests/Backend.VisualStudioTests.csproj --configuration Release
```

Tras la compilación MSBuild también se ejecutó `dotnet test tests/VisualStudioTests/ProgramaConcentracion.VisualStudioTests.csproj --configuration Release --no-build`; las 34 pruebas pasaron. `--no-build` evita que el SDK vuelva a procesar los recursos clásicos de WinForms.

`dotnet test` directo para WinForms no es la ruta validada en este entorno; el proyecto clásico necesita generación de recursos de MSBuild Framework. Usa Visual Studio o sus herramientas de línea de comandos.

## Cobertura comprobada

Los 34 casos de cliente cubren validación de contraseñas y cuentas, IDs y aislamiento de propietario previo al acceso a datos, reglas de tareas/aplicaciones/sitios/relaciones/descansos/configuración, vista previa de contraste de apariencia, navegación login, paginador y comprobaciones del manifiesto/canales DEV y STABLE. Los cuatro casos backend cubren registro, verificación, recuperación y contratos mediante repositorios y remitentes falsos.

El inventario con el nombre y propósito de **cada caso** está en [`docs/tests/Inventario_pruebas_v1.0.md`](tests/Inventario_pruebas_v1.0.md). Las pruebas comprueban reglas y unidades delimitadas; no representan cobertura completa end to end de todas las funciones.

## Alcance de integración de esta ejecución

Las funciones de CRUD, persistencia offline, sincronización, correo y supervisión descritas en los manuales pertenecen al producto; esta ejecución reporta pruebas unitarias y de interfaz seleccionadas, no una integración completa. No se conectó a una base ni se ejecutaron scripts SQL; tampoco se enviaron correos durante la suite ni se alteraron Registro de Windows, Firewall, proxy o procesos reales. El SMTP está operativo en la aplicación; el remitente falso aísla los tests para no mandar mensajes. La ausencia de otras acciones en esta ejecución no significa que esas funciones no existan. Para probar integraciones de extremo a extremo se requiere staging y adaptadores/fixtures seguros; no se debe usar producción.
