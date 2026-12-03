# Plan de pruebas

## Ejecutar en Visual Studio

Abre `Programa-de-Concentracion.slnx`, espera a que se carguen los dos proyectos MSTest y usa **Prueba > Ejecutar todas las pruebas**. El Explorador permite filtrar por `TestCategory`, incluidas categorías en español y la categoría `Backend`.

| Proyecto | Runtime | Alcance principal |
|---|---|---|
| `tests/VisualStudioTests/ProgramaConcentracion.VisualStudioTests.csproj` | .NET Framework 4.8 | Cliente, reglas de negocio previas a datos, contraste de apariencia, formularios Windows en STA y validaciones de los canales del actualizador. |
| `tests/Backend.VisualStudioTests/Backend.VisualStudioTests.csproj` | .NET 9 | Servicios de registro, verificación, recuperación y validación de contratos con repositorios y correo falsos. |

La [guía de pruebas](tests/Inventario_pruebas_v1.0.md) explica **cada uno de los 38 casos MSTest**, sus aserciones y su propósito. El [reporte de ejecución](REPORTE_DE_PRUEBAS.md) registra los resultados efectivamente observados.

## Ejecución desde PowerShell

Desde la raíz del repositorio y en Windows con Visual Studio 2022:

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" `
  tests/VisualStudioTests/ProgramaConcentracion.VisualStudioTests.csproj /restore /t:Rebuild /p:Configuration=Release
& "C:\Program Files\Microsoft Visual Studio\2022\Community\Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe" `
  tests/VisualStudioTests/bin/Release/net48/ProgramaConcentracion.VisualStudioTests.dll /Logger:console
dotnet test tests/Backend.VisualStudioTests/Backend.VisualStudioTests.csproj --configuration Release
```

Las rutas de herramientas corresponden a la instalación Community usada en la ejecución registrada. Si Visual Studio está instalado en otro directorio o edición, ajusta las rutas. No es necesario lanzar la antigua suite `Pruebas.exe` para ejecutar MSTest.

## Reglas de seguridad para pruebas

- No usar datos de producción ni cadenas SQL/SMTP reales.
- No enviar correo real desde una suite automática; los servicios backend usan un remitente falso.
- No ejecutar scripts SQL ni alterar archivos personales, Registro, Firewall, proxy o procesos del sistema.
- Las pruebas con formularios necesitan Windows y un hilo STA.
- Los fallos de validación intencionados deben suceder antes de tocar la base.

## Límites y siguientes pruebas de integración

Las suites actuales no recorren todas las funcionalidades de punta a punta. Para cubrir CRUD de tareas, plantillas, aplicaciones y webs, sincronización offline/reintentos/conflictos, preferencias guardadas, expiración de temporizadores y aplicación real de bloqueos, primero se necesitan proveedores falsos/adaptadores y fixtures aislados. Las pruebas de dos usuarios y de procedimientos SQL deben ejecutarse en staging con cuentas y datos desechables. La instalación real de actualizaciones DEV/STABLE y los componentes Windows requieren una VM de pruebas restaurable. No se debe afirmar que esas áreas pasan basándose en las pruebas unitarias actuales.
