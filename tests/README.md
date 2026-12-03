# Ejecutar pruebas en Visual Studio

Abre `Programa-de-Concentracion.slnx`, compila la solución y usa **Prueba > Ejecutar todas las pruebas** o la ventana **Explorador de pruebas**. Los proyectos `VisualStudioTests` y `Backend.VisualStudioTests` publican las pruebas en el Explorador de pruebas.

Las pruebas WinForms necesitan Windows y se ejecutan en un hilo STA. Las pruebas existentes de reglas, interfaz y servicios del backend también se muestran como pruebas agrupadas; no conectan SQL Server remoto ni envían correo real.

Para ejecutar el proyecto WinForms desde una terminal, compílalo con MSBuild de Visual Studio y luego inicia VSTest:

```powershell
nuget restore src/CapaDatos/ProgramaConcentracion.sln
msbuild tests/VisualStudioTests/ProgramaConcentracion.VisualStudioTests.csproj /restore /t:Rebuild /p:Configuration=Debug
dotnet test tests/VisualStudioTests/ProgramaConcentracion.VisualStudioTests.csproj --configuration Debug --no-build
dotnet test tests/Backend.VisualStudioTests/Backend.VisualStudioTests.csproj
```

Las pruebas de interfaz verifican controles y navegación, no sustituyen una prueba manual con escalares DPI, varios monitores, Windows Firewall, SMTP ni SQL Server real.
