# Guía e inventario de pruebas automatizadas

Estado documental: actualizado el 3 de diciembre de 2026. Los nombres que siguen son los métodos visibles en el Explorador de pruebas de Visual Studio. Categorías MSTest permiten filtrar por área. Resultado de la última ejecución registrada: **34 pruebas cliente y 4 pruebas backend aprobadas**.

## Cómo ejecutar

Abre `Programa-de-Concentracion.slnx` en Visual Studio 2022 y selecciona **Prueba > Ejecutar todas las pruebas**. La guía de comandos de consola está en [`tests/README.md`](../../tests/README.md). Las pruebas WinForms requieren Windows y ejecutan sus formularios en un hilo STA. El backend se prueba con repositorios y remitentes de correo falsos.

## Cliente WinForms - 34 pruebas

### Cuentas y acceso

- `Contrasena_HashProtegeYVerificaCredenciales`: verifica que el hash PBKDF2 no sea la contraseña, que use una sal diferente, acepte la contraseña correcta, rechace una incorrecta o un hash malformado y rechace claves demasiado cortas.
- `Usuario_RechazaCorreoInvalidoYAceptaCorreoValido`: comprueba la validación de direcciones antes de iniciar un flujo de cuenta.
- `Usuario_RegistroRechazaNombreVacioYCorreoInvalidoAntesDeGuardar`: comprueba que nombre vacío y correo inválido se rechacen antes de crear un registro pendiente.
- `Usuario_CambioCorreoValidaIdDireccionYConfirmacionAntesDeConectar`: comprueba que se exijan propietario válido, dirección válida y coincidencia entre el correo nuevo y su confirmación.
- `Usuario_EliminarYVerificarCuentaExigenIdValido`: comprueba que eliminar, verificar o recuperar una cuenta rechace identificadores inválidos.

### Privacidad por usuario

- `Usuario_ValidaIdentificadoresAntesDeConsultarDatos`: comprueba que las operaciones de tarea, aplicación, web y configuración validen `idUsuario` antes de acceder a datos.
- `Aplicaciones_RechazaModificarRegistroDeOtroUsuario`: impide editar una aplicación cuyo propietario no coincide con el usuario que llama.
- `SitiosWeb_RechazaModificarRegistroDeOtroUsuario`: impide editar un sitio cuyo propietario no coincide con el usuario que llama.

### Aplicaciones

- `Aplicaciones_CrearYEditarValidanNombreIdentificadorEIdentidad`: comprueba nombre, identificador y existencia del ID antes de guardar.
- `Aplicaciones_EliminarExigePropietarioEId`: comprueba que borrar requiere un usuario y un ID de aplicación válidos.

### Sitios web

- `SitiosWeb_CrearYEditarValidanNombreEnlaceEIdentidad`: comprueba nombre, enlace y existencia del ID antes de guardar.
- `SitiosWeb_EliminarExigePropietarioEId`: comprueba que borrar requiere un usuario y un ID de web válidos.

### Tareas

- `Tarea_RechazaIntervaloVacio`: rechaza inicio y fin iguales.
- `Tarea_CrearYEditarValidanNombrePropietarioYFechas`: comprueba nombre, propietario y orden temporal al insertar o editar.
- `Tarea_EditarEliminarYEstadoExigenIdYPropietario`: comprueba IDs y propietario válidos en modificación, eliminación y cambio de estado.
- `Tarea_RechazaEstadoNoAdmitido`: rechaza estados que no forman parte del contrato de tareas.

### Relaciones de tareas

- `RelacionAplicacion_ValidaPropietarioYTareaYAplicacion`: comprueba propietario, tarea y aplicación en buscar, insertar y eliminar la relación.
- `RelacionSitioWeb_ValidaPropietarioYTareaYSitio`: comprueba propietario, tarea y sitio en buscar, insertar y eliminar la relación.

### Descansos y configuración

- `Descanso_ValidaPropietarioEIdentificadores`: comprueba propietario e IDs en lectura y eliminación de descansos.
- `Descanso_RechazaIntervaloODuracionIncompletos`: impide guardar solo el intervalo o solo la duración.
- `Configuracion_RechazaPropietarioInvalidoAntesDeConsultarDatos`: comprueba que leer o modificar configuración requiera un usuario válido.

### Apariencia

- `Apariencia_BlancoSobreFondoBlancoUsaTextoNegroEnControlesAntd`: verifica el color de primer plano de controles AntdUI concretos al previsualizar fondos blancos.
- `Apariencia_CambioDeColorNoRelacionadoConservaTexto`: verifica que un color no relacionado no cambie el texto; luego cambia la superficie asociada y vuelve a cambiar un rol ajeno.
- `Apariencia_SoloReevaluaTextosDeLaSuperficieModificada`: verifica que cambiar el fondo del día normal afecte a su etiqueta y conserve la de otro día.
- `Apariencia_ConservaTextoBlancoLegibleSobreAzul`: comprueba que un texto blanco legible se conserva sobre azul.

### Interfaz

- `Login_ValidaNavegacionCamposYDisposicionEnHiloSta`: ejecuta el formulario de acceso en STA y comprueba pestañas, ocultación de contraseñas, navegación y distribución del contenido.
- `Paginador_MuestraContenidoYControlesDentroDeLaVista`: comprueba flechas, contador, encabezado y que tarjetas y etiquetas quepan en el área de paginación.

### Actualización STABLE y DEV

- `ActualizadorStable_MuestraLaLineaDeVersionEstable`: comprueba el texto de versión estable expuesto por la interfaz.
- `ActualizadorDev_IdentificaBuildPorCommitCompletoYSeparaDatosLocales`: comprueba el reconocimiento de `DEV+<SHA>` y la ruta de datos distinta entre DEV y STABLE.
- `ActualizadorDev_AceptaManifiestoValidoConCommitNuevo`: acepta un manifiesto DEV bien formado cuyo commit aún no está instalado.
- `ActualizadorDev_RechazaCommitYaInstalado`: evita ofrecer como nuevo el commit que ya está instalado.
- `ActualizadorDev_RechazaHostDeDescargaNoOficial`: rechaza una URL que no pertenece al host oficial esperado.
- `ActualizadorDev_RechazaCanalStableEnManifiestoDev`: impide que un manifiesto STABLE se interprete como actualización DEV.
- `ActualizadorDev_RechazaHashSha256Malformado`: rechaza un digest SHA-256 que no cumple el formato esperado.

## Backend - 4 pruebas MSTest

- `Verificacion_NormalizaCorreoGeneraCodigoYConfirmaHash`: ejecuta el escenario de verificación; comprueba normalización, código de seis dígitos, almacenamiento del resumen, confirmación, rechazo de códigos inválidos, clave HMAC requerida y manejo del fallo de envío.
- `Registro_ValidaNombreHashYConflictosAntesDePersistir`: ejecuta el escenario de registro con repositorio falso; comprueba nombres permitidos y rechazados, normalización, hash PBKDF2, idempotencia y conflicto.
- `Recuperacion_NoRevelaExistenciaYActualizaSoloConCodigoValido`: ejecuta el escenario de recuperación con repositorio y correo falsos; comprueba respuesta que no revela cuentas, resumen del código y cambio de contraseña condicionado a confirmar.
- `API_ConservaValidacionesEnLosModelosDeSolicitud`: comprueba los atributos de validación de los modelos de solicitud de verificación, registro y recuperación.

El ejecutable `Backend.Tests` informa 38 comprobaciones internas al ejecutar sus escenarios. En Test Explorer esas comprobaciones se organizan como cuatro pruebas MSTest, etiquetadas tanto con `Backend` como con su categoría funcional.

## Alcance de integración de esta ejecución

El programa incluye flujos de CRUD, persistencia local, sincronización, preferencias, descansos, supervisión y correo SMTP operativo. La suite usa un remitente falso para no mandar correos durante las pruebas. No ejecutó recorridos integrales contra una base SQLite/SQL ni realizó acciones de Firewall, proxy, Registro de Windows o procesos. Describe el alcance de los tests ejecutados; no indica que esas funciones falten en el producto. Para añadir pruebas automatizadas de integración se necesitan datos aislados y adaptadores seguros. No se deben ejecutar contra producción.

## Evidencia

La compilación y ejecución de Release de esta suite se documentan en [`REPORTE_DE_PRUEBAS.md`](../REPORTE_DE_PRUEBAS.md). Los artefactos históricos en `tests/evidencias/` pertenecen a una versión anterior y no representan esta ejecución.
