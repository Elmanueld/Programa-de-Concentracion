from pathlib import Path

from reportlab.lib import colors
from reportlab.lib.pagesizes import A4, landscape
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.units import mm
from reportlab.pdfgen import canvas
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import Paragraph
from reportlab.lib.utils import ImageReader


ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "output" / "pdf" / "Presentacion_Programa_de_Concentracion_v2.pdf"
CAPTURAS = ROOT / "docs" / "manuales" / "capturas"
FONT = ROOT / "src" / "CapaDatos" / "CapaPresentacion" / "Fonts"

pdfmetrics.registerFont(TTFont("Inter", str(FONT / "Inter-Regular.ttf")))
pdfmetrics.registerFont(TTFont("Inter-Bold", str(FONT / "Inter-Bold.ttf")))
W, H = landscape(A4)
NAVY = colors.HexColor("#17263E")
BLUE = colors.HexColor("#356FD1")
CYAN = colors.HexColor("#21A7A1")
PALE = colors.HexColor("#F2F6FB")
INK = colors.HexColor("#1E293B")
MUTED = colors.HexColor("#5D6B7E")
WHITE = colors.white


def paragraph(canvas, text, x, top, width, size=12, color=INK, leading=None, bold=False):
    style = ParagraphStyle(
        "body", fontName="Inter-Bold" if bold else "Inter", fontSize=size,
        leading=leading or size * 1.35, textColor=color, spaceAfter=0,
    )
    p = Paragraph(text, style)
    _, h = p.wrap(width * mm, H)
    p.drawOn(canvas, x * mm, H - top * mm - h)
    return h / mm


def box(canvas, x, top, width, height, fill=WHITE, stroke=None, radius=4):
    canvas.setFillColor(fill)
    canvas.setStrokeColor(stroke or fill)
    canvas.roundRect(x * mm, H - (top + height) * mm, width * mm, height * mm,
                     radius * mm, fill=1, stroke=1 if stroke else 0)


def image_fit(canvas, path, x, top, width, height):
    box(canvas, x, top, width, height, WHITE, colors.HexColor("#D7E0EB"), 3)
    image = ImageReader(str(path))
    iw, ih = image.getSize()
    scale = min((width - 4) * mm / iw, (height - 4) * mm / ih)
    dw, dh = iw * scale, ih * scale
    dx = x * mm + (width * mm - dw) / 2
    dy = H - (top + height) * mm + (height * mm - dh) / 2
    canvas.drawImage(image, dx, dy, dw, dh, preserveAspectRatio=True, mask="auto")


def base(canvas, section, title, page):
    canvas.setFillColor(PALE)
    canvas.rect(0, 0, W, H, fill=1, stroke=0)
    canvas.setFillColor(NAVY)
    canvas.rect(0, H - 18 * mm, W, 18 * mm, fill=1, stroke=0)
    paragraph(canvas, "PROGRAMA DE CONCENTRACIÓN", 14, 5, 100, 10, WHITE, bold=True)
    paragraph(canvas, section.upper(), 218, 5.5, 65, 8, colors.HexColor("#C9D8F0"))
    paragraph(canvas, title, 15, 27, 265, 23, NAVY, leading=27, bold=True)
    canvas.setStrokeColor(colors.HexColor("#D8E1ED"))
    canvas.line(15 * mm, 13 * mm, 282 * mm, 13 * mm)
    paragraph(canvas, "Resumen del proyecto | 3 de diciembre de 2026", 15, 199, 205, 7.5, MUTED)
    paragraph(canvas, f"{page:02d} / 08", 260, 199, 22, 7.5, MUTED)


def card(canvas, title, body, x, top, width, height, accent=BLUE):
    box(canvas, x, top, width, height, WHITE, colors.HexColor("#DCE5EF"), 3)
    canvas.setFillColor(accent)
    canvas.roundRect(x * mm, H - (top + 12) * mm, 2.1 * mm, 8 * mm, 1 * mm, fill=1, stroke=0)
    paragraph(canvas, title, x + 6, top + 5, width - 11, 13, NAVY, bold=True)
    paragraph(canvas, body, x + 6, top + 16, width - 12, 10, INK, leading=14)


def make_pdf():
    OUT.parent.mkdir(parents=True, exist_ok=True)
    c = canvas.Canvas(str(OUT), pagesize=landscape(A4), pageCompression=1)
    c.setTitle("Presentación - Programa de Concentración")
    c.setAuthor("Programa de Concentración")

    # 1. Portada
    c.setFillColor(NAVY)
    c.rect(0, 0, W, H, fill=1, stroke=0)
    c.setFillColor(BLUE)
    c.circle(26 * mm, H - 30 * mm, 7 * mm, fill=1, stroke=0)
    paragraph(c, "PC", 22.4, 25.3, 9, 12, WHITE, bold=True)
    paragraph(c, "PRESENTACIÓN DEL PROYECTO", 15, 58, 125, 11, colors.HexColor("#9CC0FF"), bold=True)
    paragraph(c, "Programa de<br/>Concentración", 15, 70, 125, 31, WHITE, leading=37, bold=True)
    paragraph(c, "Planifica tareas, organiza descansos y mantén el trabajo sincronizado con una aplicación de escritorio Windows.",
              16, 112, 112, 15, colors.HexColor("#D6E1F0"), leading=21)
    for i, (label, fill) in enumerate([("CALENDARIO", BLUE), ("OFFLINE", CYAN), ("CUENTAS", colors.HexColor("#56677F"))]):
        x = 16 + i * 40
        box(c, x, 158, 35, 11, fill, None, 5)
        paragraph(c, label, x + 4, 160, 27, 7.5, WHITE, bold=True)
    image_fit(c, CAPTURAS / "03_calendario.png", 146, 33, 133, 112)
    paragraph(c, "Calendario principal", 148, 149, 128, 8, colors.HexColor("#C9D8F0"))
    paragraph(c, "Contenido y resultados de pruebas al 3 de diciembre de 2026", 16, 192, 220, 9, colors.HexColor("#C9D8F0"))
    c.showPage()

    # 2. Introducción y objetivos
    base(c, "01 | Propósito", "Una herramienta para planificar y sostener el enfoque", 2)
    paragraph(c, "El proyecto reúne planificación personal y controles de apoyo en una aplicación Windows. La copia local permite conservar el trabajo cuando la conexión no está disponible.",
              16, 62, 118, 15, INK, leading=21)
    card(c, "Planificar", "Crear tareas en el calendario con fechas, horario y estado.", 145, 56, 64, 50, BLUE)
    card(c, "Organizar", "Asociar aplicaciones, sitios y descansos a cada actividad.", 214, 56, 64, 50, CYAN)
    card(c, "Continuar", "Conservar datos localmente y sincronizar cuando regresa la conexión.", 145, 114, 64, 50, colors.HexColor("#7766C5"))
    card(c, "Proteger", "Validar acceso y mantener las operaciones privadas ligadas al usuario.", 214, 114, 64, 50, colors.HexColor("#D48A32"))
    paragraph(c, "Objetivo de producto", 16, 133, 112, 12, BLUE, bold=True)
    paragraph(c, "Conectar tareas, descansos y herramientas permitidas en un flujo sencillo de revisar y configurar.",
              16, 142, 114, 12, NAVY, leading=17, bold=True)
    c.showPage()

    # 3. Tecnologías y arquitectura
    base(c, "02 | Tecnología", "Capas de escritorio conectadas a servicios remotos", 3)
    layers = [
        ("PRESENTACIÓN", "Windows Forms | .NET Framework 4.8", BLUE),
        ("NEGOCIO", "Validación, tareas, cuenta y coordinación offline", CYAN),
        ("DATOS", "SQLite local | cliente HTTP | procedimientos", colors.HexColor("#7766C5")),
        ("SERVICIOS", "ASP.NET Core Web API | .NET 9 | SQL Server", colors.HexColor("#D48A32")),
    ]
    for i, (head, detail, color) in enumerate(layers):
        y = 55 + i * 29
        box(c, 17, y, 122, 22, WHITE, colors.HexColor("#DCE5EF"), 3)
        c.setFillColor(color)
        c.rect(17 * mm, H - (y + 22) * mm, 3 * mm, 22 * mm, fill=1, stroke=0)
        paragraph(c, head, 25, y + 3, 44, 9, color, bold=True)
        paragraph(c, detail, 25, y + 10, 105, 9, INK)
        if i < 3:
            paragraph(c, "↓", 73, y + 21, 12, 12, MUTED, bold=True)
    card(c, "Pruebas", "MSTest en Visual Studio; MSBuild/VSTest para el cliente y dotnet test para Backend.",
         154, 58, 124, 45, BLUE)
    card(c, "Correo", "El Backend envía correos SMTP para verificación y recuperación. Solo los tests usan remitente falso.",
         154, 111, 124, 45, CYAN)
    paragraph(c, "La conexión SQL no se distribuye al cliente. La API y la base remota se configuran en el entorno de servidor.",
              155, 169, 120, 10, MUTED, leading=14)
    c.showPage()

    # 4. Funcionalidades
    base(c, "03 | Funciones", "Recorrido por las funciones principales", 4)
    image_fit(c, CAPTURAS / "03_calendario.png", 16, 52, 145, 118)
    paragraph(c, "CALENDARIO Y TAREAS", 173, 54, 105, 10, BLUE, bold=True)
    paragraph(c, "1. Seleccionar una fecha y revisar la lista.<br/><br/>2. Crear o editar una tarea con nombre y horario.<br/><br/>3. Asociar aplicaciones y sitios web que se supervisan durante la tarea.<br/><br/>4. Configurar descansos y avisos.<br/><br/>5. Guardar y revisar el estado en el calendario.",
              173, 70, 103, 12, INK, leading=16)
    box(c, 173, 153, 104, 19, NAVY, None, 3)
    paragraph(c, "Bloqueo de aplicaciones y páginas web según la tarea y la configuración del equipo.",
              178, 157, 94, 9, WHITE, leading=12)
    c.showPage()

    # 5. Apariencia y personalización
    base(c, "04 | Personalización", "Previsualizar la apariencia antes de guardar", 5)
    image_fit(c, CAPTURAS / "08_apariencia.png", 16, 54, 150, 116)
    card(c, "Controles del usuario", "Elegir tipografía, tamaño de texto y colores asociados a fondos claros u oscuros.",
         178, 56, 100, 39, BLUE)
    card(c, "Vista previa", "Revisar los cambios en pantalla antes de aplicarlos o descartarlos.",
         178, 102, 100, 39, CYAN)
    card(c, "Regla cubierta por tests", "Un color decorativo no debe recolorear texto ajeno; una superficie solo afecta a sus textos asociados cuando hace falta contraste.",
         178, 148, 100, 44, colors.HexColor("#7766C5"))
    c.showPage()

    # 6. Resultados
    base(c, "05 | Pruebas", "Resultados de ejecución documentados", 6)
    box(c, 17, 58, 119, 60, NAVY, None, 5)
    paragraph(c, "34 / 34", 26, 67, 100, 29, WHITE, bold=True)
    paragraph(c, "pruebas MSTest del cliente aprobadas", 27, 98, 98, 12, colors.HexColor("#C9D8F0"))
    box(c, 146, 58, 132, 60, BLUE, None, 5)
    paragraph(c, "4 / 4", 156, 67, 100, 29, WHITE, bold=True)
    paragraph(c, "escenarios MSTest del Backend aprobados", 157, 98, 112, 12, colors.HexColor("#E2EBFA"))
    card(c, "Cliente", "Cuenta y privacidad, reglas de tareas/catálogos, apariencia, formularios, paginación y validación de manifiestos DEV/STABLE.",
         17, 130, 126, 53, BLUE)
    card(c, "Backend", "Registro, verificación, recuperación y contratos con repositorios y remitentes falsos.",
         151, 130, 127, 53, CYAN)
    paragraph(c, "Ejecución local: 3 dic 2026 | cero errores de compilación | una advertencia existente CS0169 por campo sin uso.",
              18, 187, 260, 8, MUTED)
    c.showPage()

    # 7. Evidencias y límites
    base(c, "06 | Evidencia", "Funciones del producto y alcance de las pruebas", 7)
    paragraph(c, "FUNCIONES DEL PROGRAMA", 17, 56, 120, 10, CYAN, bold=True)
    paragraph(c, "- Crear, consultar, editar y eliminar tareas y asociaciones.<br/>- Conservar datos localmente y sincronizarlos cuando hay conexión.<br/>- Usar cuenta, preferencias, descansos y avisos.<br/>- Enviar códigos por SMTP para verificar cuentas y recuperar acceso.<br/>- Supervisar aplicaciones y sitios según las reglas configuradas.",
              17, 72, 125, 12, INK, leading=17)
    paragraph(c, "EVIDENCIA DE ESTA EJECUCIÓN", 154, 56, 125, 10, BLUE, bold=True)
    paragraph(c, "- MSBuild Release del proyecto VisualStudioTests.<br/>- VSTest 17.14.0: 34 casos del cliente aprobados.<br/>- dotnet test: 4 casos del Backend aprobados.<br/>- Login y paginador ejecutados en Windows con STA.<br/>- Los tests usan un remitente falso para no enviar correos durante la ejecución.",
              154, 72, 123, 12, INK, leading=17)
    box(c, 17, 157, 260, 27, colors.HexColor("#EAF2FF"), colors.HexColor("#C8D9F4"), 3)
    paragraph(c, "Las capacidades listadas pertenecen al producto. Las cifras resumen la ejecución automatizada del 3 de diciembre.",
              23, 164, 248, 10, NAVY, leading=14)
    c.showPage()

    # 8. Conclusiones y mejoras
    base(c, "07 | Cierre", "Próximas mejoras del producto", 8)
    paragraph(c, "La evolución del programa se enfocará en llegar a más plataformas y dispositivos, y en hacer más satisfactorio el avance diario con metas y reconocimiento del esfuerzo.",
              17, 58, 115, 16, NAVY, leading=22, bold=True)
    card(c, "Otros sistemas", "Ampliar compatibilidad a más sistemas operativos.", 143, 55, 64, 46, BLUE)
    card(c, "Móviles", "Llevar la experiencia a teléfonos y tabletas.", 213, 55, 65, 46, CYAN)
    card(c, "Puntuación", "Asignar puntos según tareas realizadas o pendientes y mostrar el progreso.", 143, 111, 64, 46, colors.HexColor("#7766C5"))
    card(c, "Motivación", "Sumar metas, rachas y reconocimientos para celebrar el progreso.", 213, 111, 65, 46, colors.HexColor("#D48A32"))
    paragraph(c, "Fuentes: README, manuales, reporte y guía de pruebas del repositorio. Corte documental: 3 de diciembre de 2026.",
              17, 177, 260, 8, MUTED)
    c.save()
    print(OUT)


if __name__ == "__main__":
    make_pdf()
