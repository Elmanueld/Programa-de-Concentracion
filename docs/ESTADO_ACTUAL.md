# Estado actual del proyecto

Actualizado el 3 de diciembre de 2026. Consulta el [README principal](../README.md), el [manual técnico](manuales/manual_tecnico_v1.0.md) y el [reporte de pruebas](REPORTE_DE_PRUEBAS.md) para procedimientos detallados.

## Componentes

- Cliente Windows Forms en .NET Framework 4.8, organizado en presentación, negocio, datos y entidades.
- SQLite local para conservar datos y permitir trabajo offline; servicio ASP.NET Core .NET 9 para autenticación, registro, verificación, recuperación y sincronización remota.
- Catálogo de tareas, aplicaciones y sitios relacionados, configuración de descansos, avisos, apariencia y supervisión local de bloqueos.
- Canales de actualizaciones de escritorio DEV y STABLE con identificación por commit para DEV y versiones oficiales para STABLE.
- Proyectos MSTest visibles en Visual Studio para cliente y Backend.

## Validación ejecutada

- WinForms: MSBuild Release correcto; VSTest **34/34 pruebas aprobadas**.
- Backend: `dotnet test` **4/4 pruebas aprobadas**. Los cuatro escenarios ejercitan dobles y reúnen 38 comprobaciones internas del ejecutable de backend.
- Los dos casos de interfaz para login y paginador pasan en STA.
- La compilación reportó `CS0169` por `flApp` sin uso; no impidió compilar.
- PDF de presentación, guía de pruebas y manuales se actualizan junto con esta documentación.

## Alcance de validación de esta ejecución

Las funciones de persistencia, sincronización, preferencias, descansos y supervisión forman parte del producto. El SMTP del Backend está operativo; esta tanda usó un remitente falso solo en tests para evitar envíos reales. No se usó SQL remoto; los casos de negocio verificaron reglas previas al acceso a datos, no integración persistida. Las pruebas de dos cuentas, operación con dispositivos reales y políticas de Windows deben ejecutarse como validaciones de integración en entornos aislados. Las pruebas visuales tampoco sustituyen una revisión de escalado DPI, resoluciones y varios monitores.

No se hizo push, merge ni publicación como parte de la actualización de esta documentación.
