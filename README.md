# Programa de Concentración

Aplicación Windows Forms para planificar tareas, administrar aplicaciones y sitios asociados, y continuar trabajando sin conexión mediante SQLite. El Backend ASP.NET Core es el acceso remoto a SQL Server y gestiona autenticación, sincronización, verificación de correo y recuperación de contraseña.

## Requisitos de desarrollo

- Windows 10/11.
- Visual Studio 2022 con desarrollo de escritorio .NET.
- .NET Framework 4.8 Developer Pack para WinForms y .NET 9 SDK para el Backend y sus pruebas.
- Conexión a Internet para restaurar dependencias NuGet.

SQL Server Express/LocalDB no es requisito de la aplicación ni de las pruebas automáticas actuales. No se necesita instalar SQL Server en los equipos cliente.

## Soluciones

Abre `src/CapaDatos/ProgramaConcentracion.sln` o la solución de Visual Studio `Programa-de-Concentracion.slnx` en la raíz. Ambas incluyen las capas de escritorio, el Backend .NET 9 y `Backend.Tests`. `CapaPresentacion` es el proyecto de inicio para ejecutar el programa.

- `src/CapaDatos/CapaPresentacion`: formularios y controles WinForms.
- `src/CapaDatos/CapaNegocio`: reglas y flujo offline/online.
- `src/CapaDatos/CapaEntidades`: entidades.
- `src/CapaDatos/CapaDatos`: SQLite local, cliente HTTP y sincronización.
- `src/CapaDatos/Backend`: API ASP.NET Core y acceso a SQL Server remoto.
- `src/CapaDatos/Backend.Tests`: pruebas del Backend con repositorios falsos.
- `tests/VisualStudioTests`: MSTest del cliente Windows, vista previa de apariencia, validaciones de reglas y UI.
- `tests/Backend.VisualStudioTests`: MSTest para los escenarios del Backend.

## Datos y configuración

WinForms conserva SQLite en `%LOCALAPPDATA%\Programa-de-Concentracion\DatosOffline\ProgramaConcentracion.sqlite`. La API remota usa `ConnectionStrings__DefaultConnection`, SMTP y `Verification__HashKey`, configurados en el entorno del Backend. No agregues credenciales, cadenas de conexión, contraseñas de publicación ni códigos al repositorio.

La API pública configurada para WinForms es `https://concentracion-api.runasp.net/`. La conexión SQL no se distribuye a los equipos cliente.

## Base de datos

Selecciona la base asignada por MonsterASP antes de ejecutar los scripts. Para una instalación nueva sigue el orden indicado en `database/00_Leeme_Antes_de_Empezar.md`. Para una base existente aplica únicamente las migraciones requeridas y respaldadas. Las migraciones de registro idempotente y recuperación de contraseña son `database/09_MigracionRegistroApiIdempotente.sql` y `database/10_MigracionRecuperacionContrasena.sql`.

Los procedimientos y tablas deben conservar el aislamiento por `IdUsuario`; no ejecutes scripts contra producción desde las pruebas automatizadas.

## Compilar

Desde Developer PowerShell de Visual Studio, en la raíz del repositorio:

```powershell
nuget restore src/CapaDatos/ProgramaConcentracion.sln -NonInteractive
msbuild src/CapaDatos/ProgramaConcentracion.sln /restore /t:Rebuild /p:Configuration=Release /p:Platform="Any CPU"
msbuild tests/VisualStudioTests/ProgramaConcentracion.VisualStudioTests.csproj /restore /t:Rebuild /p:Configuration=Release
dotnet test tests/VisualStudioTests/ProgramaConcentracion.VisualStudioTests.csproj --configuration Release --no-build
dotnet test tests/Backend.VisualStudioTests/Backend.VisualStudioTests.csproj --configuration Release
```

## Descargar e instalar

Descarga el [instalador para Windows](https://github.com/Elmanueld/Programa-de-Concentracion/releases/latest/download/ProgramaConcentracion-Setup.exe) y ábrelo. El asistente instala la aplicación, crea el acceso en el menú Inicio y, si hace falta, ofrece instalar .NET Framework 4.8. No hace falta descargar el repositorio, Visual Studio ni archivos para desarrolladores. Windows puede pedir autorización para instalar.

Como alternativa, descarga el [paquete portátil](https://github.com/Elmanueld/Programa-de-Concentracion/releases/latest/download/ProgramaConcentracion-Portatil.zip), extráelo y abre `ProgramaConcentracion/ProgramaConcentracion.exe`; mantén juntos todos los archivos de esa carpeta. También puedes explorar la [carpeta de la aplicación en el repositorio](ProgramaConcentracion/). Cada compilación Release genera el instalador y el paquete portátil desde el mismo ejecutable, y CI comprueba el paquete antes de publicarlo. La aplicación usa la API remota por HTTPS y mantiene SQLite local para trabajar sin conexión; los paquetes no incluyen credenciales de SQL ni SMTP. Para descargar los archivos publicados, visita [Versiones](https://github.com/Elmanueld/Programa-de-Concentracion/releases).

## Manuales

- [Presentación del proyecto (PDF)](output/pdf/Presentacion_Programa_de_Concentracion_v2.pdf) | [fuente Markdown](docs/presentacion/Presentacion_Programa_de_Concentracion.md)
- [Guion de exposición (PDF)](output/pdf/Guion_Presentacion_Programa_de_Concentracion.pdf) | [fuente editable](docs/presentacion/Guion_Presentacion_Programa_de_Concentracion.md)
- [Manual de usuario (PDF)](docs/manuales/manual_usuario_v1.0.pdf) | [fuente Markdown](docs/manuales/manual_usuario_v1.0.md)
- [Manual técnico (PDF)](docs/manuales/manual_tecnico_v1.0.pdf) | [fuente Markdown](docs/manuales/manual_tecnico_v1.0.md)
- [Capturas del manual de usuario](docs/manuales/capturas/)
- [Guía e inventario de pruebas (PDF)](docs/tests/Inventario_pruebas_v1.0.pdf) | [fuente Markdown](docs/tests/Inventario_pruebas_v1.0.md) | [reporte de ejecución](docs/REPORTE_DE_PRUEBAS.md)

## Pruebas automáticas

Abre `Programa-de-Concentracion.slnx` en Visual Studio 2022 y ejecuta **Prueba > Ejecutar todas las pruebas**. El cliente WinForms compila con MSBuild/VSTest de Visual Studio; el Backend se ejecuta con `dotnet test`. Los comandos y los 38 casos nombrados están en `tests/README.md` y `docs/tests/Inventario_pruebas_v1.0.md`.

La ejecución documentada el 3 de diciembre de 2026 pasó 34 casos de cliente y 4 de backend. El SMTP del servicio está operativo; los tests usan un remitente falso únicamente para no enviar mensajes durante la suite. Las pruebas no consultan SQL remoto ni modifican datos de producción. La cobertura actual no es un recorrido completo de cada función; los límites y validaciones pendientes están en `docs/REPORTE_DE_PRUEBAS.md`.

## Publicación

La compilación del Backend y el push a GitHub no publican automáticamente en MonsterASP. La publicación requiere ejecutar el perfil de Web Deploy de forma manual y configurar las variables del sitio. No publiques el perfil local `.pubxml.user`.

La arquitectura permanente de canales de actualización DEV y STABLE está documentada en [`docs/ARQUITECTURA_ACTUALIZACIONES.md`](docs/ARQUITECTURA_ACTUALIZACIONES.md) y debe revisarse antes de cambiar el actualizador o la distribución.
