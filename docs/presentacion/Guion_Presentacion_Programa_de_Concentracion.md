# Guion para presentar Programa de Concentración

Guion oral para acompañar las ocho páginas de la presentación. Está pensado para una exposición de unos 6 a 8 minutos. Se puede adaptar al ritmo de quien presenta.

## Página 1 - Portada

Hola. Hoy les voy a presentar Programa de Concentración, una aplicación de escritorio pensada para ayudar a organizar tareas y mantener periodos de enfoque. La idea es reunir en un mismo lugar el calendario, los descansos y las herramientas que se usan durante cada actividad. También contempla el trabajo sin conexión mediante una copia local de los datos. Durante el recorrido voy a mostrar cómo se organiza una tarea, cómo se relacionan aplicaciones y páginas web, y qué parte de la solución se comprobó con pruebas.

**Transición:** Primero, veamos qué necesidad busca atender el proyecto.

## Página 2 - Introducción y objetivos

Cuando uno intenta concentrarse, no basta con anotar una tarea: también ayuda tener claro cuándo hacerla, cuándo descansar y qué herramientas necesita. Por eso el programa permite organizar actividades en un calendario con fechas, horarios y estados; asociar aplicaciones o sitios web; y configurar descansos y avisos. La información puede conservarse en el equipo y sincronizarse cuando vuelve la conexión. Además, las operaciones de cuenta y los datos privados se vinculan al usuario correspondiente. El objetivo es que planificar y empezar una sesión requiera pocos pasos.

**Transición:** Para entender cómo se conectan esas funciones, paso a la arquitectura.

## Página 3 - Tecnologías y arquitectura

La aplicación de escritorio está construida con Windows Forms sobre .NET Framework 4.8. La capa local utiliza SQLite, lo que permite conservar información en el equipo. Para los servicios remotos se usa una API en ASP.NET Core sobre .NET 9, junto con SQL Server. El correo SMTP del Backend está operativo para procesos como la verificación y la recuperación de cuentas. La precisión importante es que las pruebas automatizadas usan un remitente falso para no mandar mensajes mientras se ejecutan; eso aísla las pruebas, no significa que el servicio real esté deshabilitado. También contamos con pruebas MSTest que se pueden ejecutar desde Visual Studio.

**Transición:** Con esa estructura en mente, veamos el flujo que usaría una persona al planificar.

## Página 4 - Funcionalidades principales

El punto de partida es el calendario. Se elige un día, se crea una tarea con su nombre y horario y, si hace falta, se configuran descansos y avisos. También se pueden asociar aplicaciones y páginas web a esa tarea. Durante la actividad, el sistema supervisa esas asociaciones y aplica las reglas de bloqueo disponibles en el equipo Windows, para reducir las distracciones y dejar accesibles las herramientas permitidas. El comportamiento depende de que el supervisor correspondiente esté disponible y de los permisos y la configuración del equipo. Después, la tarea se puede revisar y editar desde el calendario.

**Transición:** Además de organizar las tareas, el programa deja ajustar cómo se ve la interfaz.

## Página 5 - Apariencia y personalización

En la sección de apariencia se puede elegir la tipografía, ajustar el tamaño del texto y definir colores para texto sobre fondos claros u oscuros. La vista previa permite revisar el resultado antes de guardar o cancelar. También se cuida una regla concreta: cambiar un color decorativo no debe modificar textos de otras zonas. Cuando cambia una superficie, solo se consideran los textos asociados a esa superficie, y se conserva el color actual si todavía resulta legible. Hay pruebas específicas del cliente que comprueban estos comportamientos en la vista previa.

**Transición:** Ahora les comparto los resultados medidos en la ejecución documentada.

## Página 6 - Resultados de pruebas

En la ejecución registrada el 3 de diciembre de 2026, pasaron las 34 pruebas MSTest del cliente y los 4 escenarios MSTest del Backend. La compilación Release terminó sin errores; reportó una advertencia existente por un campo sin uso, que no impidió compilar. Entre las áreas cubiertas están validaciones de cuenta y privacidad, reglas de tareas y asociaciones, apariencia, navegación de la pantalla de acceso y paginación. En el Backend se probaron flujos de registro, verificación, recuperación y contratos con repositorios y remitentes de prueba. Estos números describen esa ejecución, no equivalen a una prueba integral de cada función.

**Transición:** La siguiente página separa las funciones del programa de lo que cubrió esa ejecución de pruebas.

## Página 7 - Funciones y alcance de la evidencia

El producto incluye gestión de tareas y asociaciones, almacenamiento local, sincronización, preferencias, descansos, avisos, supervisión de aplicaciones y sitios, y envío de códigos por SMTP para verificación y recuperación. En la ejecución que acabamos de ver, las pruebas no se conectaron a SQL remoto ni enviaron correos reales: usaron dobles para probar reglas y flujos sin afectar servicios externos. Por eso conviene leer ambas columnas de la diapositiva de manera distinta: una describe capacidades del programa y la otra resume la evidencia concreta de esa corrida. Así evitamos presentar el alcance de los tests como si fuera una lista de funciones ausentes.

**Transición:** Para cerrar, comparto hacia dónde podría evolucionar el producto.

## Página 8 - Conclusiones y mejoras futuras

El programa ya reúne planificación, descansos, reglas para reducir distracciones y trabajo con datos locales y remotos en una aplicación Windows. El siguiente horizonte es ampliar su alcance: ofrecer compatibilidad con otros sistemas operativos y llevar la experiencia a teléfonos y tabletas. También se pueden explorar ideas para que el progreso diario resulte más motivador, como dar puntuación por tareas completadas, reflejar las que quedan pendientes y sumar metas, rachas o reconocimientos. Son mejoras futuras propuestas, no funciones que estemos afirmando como ya disponibles. Gracias; con eso concluyo la presentación.

## Referencia rápida para quien expone

- Presentación y cifras de pruebas: corte documental del 3 de diciembre de 2026.
- La suite automatizada usa remitente falso; el SMTP del Backend está operativo en la aplicación.
- El bloqueo se describe dentro del alcance de Windows y depende de los supervisores y permisos del equipo.
- Compatibilidad multiplataforma, experiencia móvil y puntuación son propuestas futuras.
