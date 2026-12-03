# Arquitectura de actualizaciones

Esta decisión es una regla permanente del proyecto para cualquier trabajo sobre el actualizador, versionado, compilación, distribución, despliegue o pruebas de publicación.

## Decisión

El programa debe admitir dos canales independientes:

### DEV / Testing

- Se actualiza con frecuencia para probar cambios reales después de hacer push a una rama de desarrollo designada.
- Cada build se identifica con el SHA del commit y/o un identificador de build fiable. No se usa SemVer como único detector de cambios.
- Un push no requiere crear una GitHub Release ni incrementar la versión semántica.
- GitHub Actions debe compilar el programa y publicar un paquete actualizable para el commit más reciente del canal.
- El actualizador debe obtener un manifiesto o referencia equivalente al build más reciente, descargar el paquete de ese build y validar su contenido e integridad antes de instalarlo.
- La fuente del manifiesto y del paquete debe poder consultarse y descargarse sin incluir credenciales privadas en el cliente. La retención y el acceso público de los artefactos deben formar parte del diseño.

### STABLE / Production

- Solo recibe versiones oficiales aprobadas, publicadas mediante GitHub Releases y versionadas con SemVer.
- Los pushes de DEV y sus builds no deben cambiar la versión estable ni aparecer como actualizaciones para una instalación STABLE.
- Se conserva la validación de versión y SHA-256 de los paquetes oficiales.

## Implementación

### Canal STABLE

`ActualizadorGithub` consulta `releases/latest`, compara su tag SemVer con `AssemblyFileVersion` y requiere `ProgramaConcentracion-Portatil.zip` con digest SHA-256. Valida el hash, las rutas y el contenido antes de invocar `ActualizarInstalacion.ps1` con elevación. `.github/workflows/release.yml` conserva el flujo de publicación por tags `v*`.

### Canal DEV

- La rama de desarrollo es `dev`. `.github/workflows/actualizaciones-dev.yml` compila y ejecuta las pruebas en cada push.
- El workflow estampa `AssemblyInformationalVersion` como `DEV+<SHA-completo>`, sin incrementar la versión de archivo ni crear una Release.
- Si el build y las suites pasan y el SHA todavía es la punta de `dev`, GitHub Actions arma un ZIP por commit, calcula SHA-256 y publica el ZIP y `dev/latest.json` en GitHub Pages. Un build obsoleto o fallido no despliega el feed.
- `CanalActualizaciones` valida canal, producto, SHA, versión de archivo, host/ruta HTTPS y digest del manifiesto. El ZIP descargado se valida además contra el producto y la identidad `DEV+SHA` del ejecutable.
- El instalador DEV escribe en `%LOCALAPPDATA%\Programa-de-Concentracion\DEV\ProgramaConcentracion`, no requiere elevación y crea un acceso directo separado. El actualizador DEV solo escribe en esa carpeta.
- DEV usa nombres de instancia y archivos locales separados, incluida su base SQLite, preferencias de apariencia y credenciales offline. STABLE conserva sus rutas existentes.
- El manifiesto público está en `https://elmanueld.github.io/Programa-de-Concentracion/dev/latest.json`; la primera instalación se inicia con `https://elmanueld.github.io/Programa-de-Concentracion/dev/InstalarDev.ps1`.

GitHub Pages está habilitado como sitio público con el origen **GitHub Actions** y HTTPS. El workflow requiere `actions: read`, `pages: write` e `id-token: write`; despliega DEV desde el entorno independiente `github-pages-dev`, para no depender de las reglas de protección del entorno STABLE. Los paquetes se sirven en HTTPS; el cliente no contiene secretos.

### Pruebas y separación

El workflow DEV ejecuta compilación Release, pruebas del Backend, pruebas de reglas del cliente y pruebas de interfaz antes de publicar. La app STABLE continúa consultando únicamente Releases; los builds DEV no pueden sobrescribir su instalación ni mostrarle actualizaciones de desarrollo. Las suites MSTest se ejecutan desde Visual Studio; el inventario de las comprobaciones relacionadas con canales y la guía de ejecución está en `docs/tests/Inventario_pruebas_v1.0.md` y `tests/README.md`. Las suites locales usan un remitente falso y no se conectan a SQL remoto; el SMTP del Backend permanece operativo para la aplicación.

## Reglas para futuras tareas

- Revisa este documento antes de modificar el actualizador, archivos de versión, workflows o paquetes.
- No conviertas pushes ordinarios en Releases STABLE.
- No hagas que una instalación STABLE consulte builds DEV.
- No incrustes tokens, secretos de repositorio ni credenciales de publicación en el ejecutable.
- Conserva validaciones de integridad, contenido y rutas seguras al descargar e instalar.
- Mantén el flujo de actualización DEV exclusivo para la rama `dev`, con manifiesto y paquete asociados al mismo SHA.
- Publica `latest.json` solo después de compilar, pasar las pruebas y confirmar que el build sigue siendo la punta de `dev`.
- Si una solicitud requiere cambiar estas decisiones, explica el motivo, el alcance y los riesgos antes de modificar el comportamiento de actualización.
