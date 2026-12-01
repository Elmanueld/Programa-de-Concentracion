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

## Estado actual inspeccionado

El sistema todavía no implementa DEV. El comportamiento actual es únicamente STABLE:

1. `ActualizadorGithub` consulta `releases/latest` en GitHub.
2. Compara el tag de esa Release con `AssemblyFileVersion` del ejecutable instalado.
3. Solo ofrece instalar si el tag es superior y la Release contiene `ProgramaConcentracion-Portatil.zip` con digest SHA-256.
4. Comprueba el hash, valida las rutas y archivos del ZIP y ejecuta el actualizador de instalación.
5. `.github/workflows/release.yml` solo se ejecuta al subir un tag `v*`; estampa ese tag en el ejecutable, compila y publica el instalador y el ZIP portátil.
6. `.github/workflows/validar-entregable-3.yml` valida pushes y pull requests de `main`, pero no publica un build actualizable para DEV.
7. El ejecutable no distingue actualmente si pertenece a DEV o STABLE. La rama remota de trabajo observada es `main`; no hay una rama `dev` establecida por este diseño todavía.

Por eso, un push normal a `main` no crea hoy una actualización descargable. El actualizador continúa viendo exclusivamente la última Release oficial.

## Dirección de implementación propuesta

Antes de empezar una implementación, confirmar que la publicación del canal DEV puede descargarse de forma pública, fiable y segura sin depender de una Release ni de un token secreto integrado en el cliente. La opción de almacenamiento debe tener en cuenta la retención de builds, los límites de tamaño y la actualización atómica del manifiesto.

Una implementación debe cubrir, como mínimo, estos pasos:

1. Designar y documentar una rama de desarrollo (se propone `dev`; todavía no se crea aquí).
2. Añadir un modo/canal de compilación explícito al ejecutable y a su distribución, de modo que cada instalación quede asociada a DEV o STABLE. Los instaladores estables existentes deben seguir consultando solo Releases.
3. Añadir un workflow activado por push a la rama DEV que compile el artefacto Windows, incluya el SHA del commit, calcule SHA-256 y publique un manifiesto `latest` junto con un artefacto identificable por commit.
4. Hacer que solo los builds DEV consulten el manifiesto DEV. Comparar el SHA/identificador actual con el publicado, validar el manifiesto, la versión ejecutable esperada, el hash y el contenido del paquete, y luego usar la ruta segura de instalación existente cuando sea compatible.
5. Mantener sin cambios la fuente de actualizaciones STABLE (`releases/latest`) y probar ambos canales: push DEV actualizable sin nueva Release, y Release STABLE aislada de builds DEV.
6. Asegurar que un build fallido no reemplace el manifiesto del último build DEV correcto.

No se ha elegido ni configurado aún el alojamiento público del manifiesto y los paquetes DEV, ni se ha implementado la selección del canal. Antes de cambiar el actualizador o la distribución, presenta un plan concreto con esa elección, el flujo de ramas, el impacto en instalaciones existentes y las verificaciones de aislamiento entre canales.

## Reglas para futuras tareas

- Revisa este documento antes de modificar el actualizador, archivos de versión, workflows o paquetes.
- No conviertas pushes ordinarios en Releases STABLE.
- No hagas que una instalación STABLE consulte builds DEV.
- No incrustes tokens, secretos de repositorio ni credenciales de publicación en el ejecutable.
- Conserva validaciones de integridad, contenido y rutas seguras al descargar e instalar.
- Si una solicitud requiere cambiar estas decisiones, explica el motivo, el alcance y los riesgos antes de modificar el comportamiento de actualización.
