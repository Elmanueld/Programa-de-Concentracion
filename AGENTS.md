# Instrucciones del proyecto

## Arquitectura de actualizaciones

Antes de cambiar el actualizador, la versionación, los workflows de compilación, la distribución o las pruebas de publicación, lee [`docs/ARQUITECTURA_ACTUALIZACIONES.md`](docs/ARQUITECTURA_ACTUALIZACIONES.md).

Este proyecto debe mantener dos canales separados:

- **DEV / Testing:** permitir probar pushes frecuentes identificando cada build por commit o identificador fiable, sin exigir una Release ni aumentar SemVer.
- **STABLE / Production:** conservar publicaciones oficiales versionadas y no recibir automáticamente los builds experimentales de DEV.

No cambies el comportamiento del canal STABLE al implementar DEV. Si la arquitectura o los servicios disponibles no permiten cumplir esta separación, documenta el estado y presenta primero un plan de implementación y sus riesgos.
