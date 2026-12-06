from pathlib import Path
from shutil import copy2
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

root = Path(r"C:/Github Desktop/Cloud2026")
source = Path(r"C:/Users/USUARIO/Desktop/4to ciclo/Desarrollo de Videojuegos en Soluciones Cloud/Faltantes/Semana 9/GLAB-S09-MMONTGOMERY-2026-02.docx")
output = root / "Lab09" / "GLAB-S09-MMONTGOMERY-2026-02_Resuelto.docx"
copy2(source, output)
doc = Document(output)
doc.add_page_break()
doc.add_heading("Implementación y evidencias del laboratorio", level=1)
doc.add_paragraph("Desarrollo de rivales asíncronos con Cloud Save y Cloud Code para el proyecto Cloud2026. Se conserva la guía original y se adjunta este registro de implementación, resultados comprobados y tareas remotas pendientes.")

doc.add_heading("Resultado de la implementación local", level=2)
for item in [
    "Publicación conjunta de `defensa` y `nivel` en Cloud Save Public, con lectura pública por PlayerId y cambio entre tres perfiles anónimos de prueba.",
    "Cliente Unity con panel de prueba para publicar defensa, buscar y leer rivales, probar escritura sobre otra cuenta y enviar combate PvP.",
    "Módulo C# `BuscarRival`: lee el perfil del jugador, amplía el rango de nivel en pasos de dos y contabiliza consultas y registros examinados; el código filtra el propio PlayerId.",
    "Archivo de definición del índice `nivel`, cuerpo de consulta de ejemplo y reglas PvP incorporadas a la configuración Remote Config local.",
    "Combate PvP valida que los héroes pertenezcan al inventario protegido del atacante, deriva estadísticas de Remote Config y maneja defensas vacías y autoemparejamientos.",
    "La escena principal incluye acceso al panel de rivales. Compilación .NET correcta y nueve pruebas automatizadas aprobadas (0 fallidas)."
]:
    doc.add_paragraph("• " + item, style="List Paragraph")

doc.add_heading("Validación en Unity Services", level=2)
table = doc.add_table(rows=1, cols=3)
table.alignment = WD_TABLE_ALIGNMENT.CENTER
table.style = "Table Grid"
headers = ["Comprobación", "Resultado", "Evidencia"]
for cell, value in zip(table.rows[0].cells, headers):
    cell.text = value
    for run in cell.paragraphs[0].runs:
        run.bold = True
        run.font.color.rgb = RGBColor(255,255,255)
    tcPr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd"); shd.set(qn("w:fill"), "1F4E78"); tcPr.append(shd)
rows = [
    ("Player Authentication / Cloud Save", "Comprobado", "Unity Services inicializado; perfiles anónimos A, B y C autenticados."),
    ("Publicación Cloud Save", "Comprobado", "Tres registros `defensa` + `nivel` guardados en Public: niveles 20, 21 y 22. Las defensas de prueba tienen equipo vacío porque las cuentas no tienen héroes."),
    ("Módulo Cloud Code remoto Tienda", "Pendiente de actualización", "El Dashboard de producción informa que `Tienda` solo publica `ComprarHeroe`, `ConsultarEconomia` y `HoraDelServidor`. La llamada nueva devuelve HTTP 404: `BuscarRival` aún no está desplegado."),
    ("Índice Cloud Save y búsqueda real", "Pendiente", "La definición y consulta están incluidas en el paquete. El índice remoto no pudo verificarse y el flujo de matchmaking no puede completarse hasta publicar la función."),
    ("Build y pruebas locales", "Correcto", "`dotnet build` correcto; `dotnet test`: 9 aprobadas, 0 fallidas, 0 omitidas.")
]
for row in rows:
    cells = table.add_row().cells
    for cell, value in zip(cells, row):
        cell.text = value
        cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER

doc.add_paragraph("El Dashboard abierto corresponde a Cloud2026 (1), entorno production. Se comprobó en la página del módulo Tienda que todavía no aparecen los endpoints del Lab 9. Esta limitación se deja explícita; las capturas no representan un despliegue ni una búsqueda remota exitosa.")

doc.add_heading("Captura del módulo remoto observado", level=2)
image = root / "Tienda" / "Evidence" / "Lab09-CloudCode-endpoints.png"
if image.exists():
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.add_run().add_picture(str(image), width=Inches(6.4))
    cap = doc.add_paragraph("Figura 1. Dashboard de Cloud Code en production. La versión remota de Tienda muestra tres endpoints previos al Lab 9.")
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
    for run in cap.runs:
        run.italic = True
        run.font.size = Pt(9)

doc.add_heading("Captura del cliente Unity", level=2)
image = root / "Tienda" / "Evidence" / "Lab09-Rivales-panel.png"
if image.exists():
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.add_run().add_picture(str(image), width=Inches(6.0))
    cap = doc.add_paragraph("Figura 2. Panel de Unity implementado para perfiles, publicación, lectura, búsqueda, prueba de escritura y combate.")
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
    for run in cap.runs:
        run.italic = True
        run.font.size = Pt(9)

doc.add_heading("Archivos incorporados", level=2)
doc.add_paragraph("El ZIP adjunto incluye el módulo Cloud Code y sus pruebas, los JSON del índice y la consulta, los scripts y la escena Unity, las capturas de evidencia y esta guía resuelta. Se excluyen binarios de build, carpetas temporales y credenciales.")
doc.save(output)
print(output)
