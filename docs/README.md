# Documentación del proyecto

La [presentación del proyecto (PDF)](../output/pdf/Presentacion_Programa_de_Concentracion_v2.pdf) resume objetivos, arquitectura, funcionalidades y resultados de pruebas. Su fuente editable está en [`presentacion/`](presentacion/).

## Manuales

- [Manual de usuario (PDF)](manuales/manual_usuario_v1.0.pdf) y [fuente](manuales/manual_usuario_v1.0.md): acceso, tareas, descansos, asociaciones, preferencias y apariencia.
- [Manual técnico (PDF)](manuales/manual_tecnico_v1.0.pdf) y [fuente](manuales/manual_tecnico_v1.0.md): arquitectura, configuración, despliegue, ejecución y pruebas.
- [Capturas originales](manuales/capturas/).

## Pruebas

- [Guía e inventario de los 38 casos MSTest (PDF)](tests/Inventario_pruebas_v1.0.pdf) y [fuente Markdown](tests/Inventario_pruebas_v1.0.md).
- [Plan para Visual Studio](PLAN_PRUEBAS.md).
- [Resultados realmente ejecutados y límites](REPORTE_DE_PRUEBAS.md).
- [Registro de incidencias de pruebas](INCIDENCIAS_PRUEBAS.md).
- [Evidencia de esta revisión](evidencias/pruebas_2026-12-03.md).

El SMTP de la aplicación funciona desde el Backend; los tests usan un remitente falso y no mandan correos durante la suite. Las pruebas automáticas no sustituyen integración con SQL ni pruebas de componentes de Windows. El reporte diferencia las capacidades del programa de las integraciones que no se ejercitaron en esa ejecución.
