# Programa de Concentración

## Introducción y objetivos

Programa de Concentración es una aplicación de escritorio Windows para organizar actividades y ayudar a mantener periodos de enfoque. El proyecto une planificación diaria, herramientas permitidas durante una tarea y opciones para continuar con una copia local cuando la red no está disponible.

Objetivos principales:

- Planificar tareas en un calendario con inicio, fin y estado.
- Asociar aplicaciones y sitios web a cada tarea.
- Programar descansos y avisos.
- Conservar datos locales y sincronizarlos cuando vuelve la conexión.
- Proteger las cuentas y separar los datos por usuario.
- Permitir ajustar la apariencia y comprobar cambios antes de guardarlos.

## Tecnologías

- C# y Windows Forms sobre .NET Framework 4.8 para la aplicación de escritorio.
- SQLite para datos locales y funcionamiento offline.
- ASP.NET Core Web API sobre .NET 9 para operaciones remotas de cuenta y sincronización.
- SQL Server/Azure SQL y procedimientos almacenados en la capa remota.
- SMTP operativo desde el Backend para verificación y recuperación de cuenta; las pruebas automatizadas usan un remitente falso.
- Visual Studio 2022, MSTest, MSBuild y VSTest para compilar y ejecutar pruebas.

## Funcionalidades principales

El calendario organiza tareas por fecha. Cada tarea puede tener horario, estado, descansos y asociaciones con aplicaciones o sitios. Durante la tarea, el sistema de bloqueo supervisa las aplicaciones y páginas web asociadas para limitar distracciones, respetando las reglas y permisos disponibles en Windows. El usuario puede crear, consultar, modificar o eliminar tareas desde la interfaz.

El cliente conserva una base SQLite local y dispone de mecanismos online/offline. El backend gestiona flujos de cuenta, verificación de correo, recuperación de contraseña y endpoints remotos. Las operaciones de datos privados deben mantener el alcance del propietario (`IdUsuario`).

La configuración incluye avisos, opciones de inicio, personalización visual, tipografía y colores para texto sobre fondos claros u oscuros. La vista previa de apariencia conserva el texto cuando se cambia un rol no relacionado y reevalúa el contraste respecto a la superficie asociada.

![Vista del calendario con tareas](../manuales/capturas/03_calendario.png)

## Evidencia de pruebas

Ejecución local registrada el 3 de diciembre de 2026:

- **34 de 34** pruebas MSTest del cliente aprobadas.
- **4 de 4** escenarios MSTest de backend aprobados.
- Compilación Release del cliente completada con cero errores.
- Los escenarios de login y paginador pasaron en hilo STA.

La suite de cliente verifica reglas de cuenta y privacidad, validaciones de tareas y catálogos, asociaciones, descansos, configuración, vista previa de apariencia, interfaz y manifiestos de actualización. La suite backend utiliza repositorios y remitentes falsos para probar registro, verificación, recuperación y contratos.

![Opciones de apariencia y previsualización](../manuales/capturas/08_apariencia.png)

La suite automatizada de esta ejecución verifica reglas seleccionadas y servicios con dobles; no es una corrida de integración contra SQL o el sistema operativo. El SMTP del Backend funciona en la aplicación; el doble de correo en tests solo evita enviar mensajes durante las pruebas. Esto delimita la evidencia presentada, no indica que esas funciones falten en el programa. La [guía de pruebas](../tests/Inventario_pruebas_v1.0.md) describe cada método y su alcance; la [evidencia de ejecución](../evidencias/pruebas_2026-12-03.md) registra los comandos y resultados.

## Conclusiones y próximos pasos del producto

El proyecto reúne una aplicación de organización personal con servicios remotos y almacenamiento local, y dispone de pruebas MSTest visibles desde Visual Studio para las áreas comprobadas. La evolución del producto se orientará a llegar a más plataformas y dispositivos y a hacer más satisfactorio el progreso del usuario.

Próximas mejoras del producto:

- Añadir compatibilidad con otros sistemas operativos.
- Desarrollar una experiencia para dispositivos móviles y tabletas.
- Incorporar puntuación por tareas completadas y tareas no realizadas o pendientes.
- Añadir metas, rachas y reconocimientos para que completar tareas resulte más satisfactorio.
- Mantener evidencias de integración sin usar credenciales o datos de producción.

## Fuentes del proyecto

- [README principal](../../README.md)
- [Estado actual](../ESTADO_ACTUAL.md)
- [Reporte de pruebas](../REPORTE_DE_PRUEBAS.md)
- [Manual de usuario](../manuales/manual_usuario_v1.0.md)
- [Manual técnico](../manuales/manual_tecnico_v1.0.md)
