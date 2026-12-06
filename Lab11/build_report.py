from pathlib import Path
from shutil import copy2
from copy import deepcopy
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.text.paragraph import Paragraph

ROOT = Path(r"C:/Github Desktop/Cloud2026")
SOURCE = Path(r"C:/Users/USUARIO/Desktop/4to ciclo/Desarrollo de Videojuegos en Soluciones Cloud/Faltantes/Semana 11/GLAB-S11-MMONTGOMERY-2026-02.docx")
OUT = ROOT / "Lab11/GLAB-S11-MMONTGOMERY-2026-02_Resuelto.docx"
copy2(SOURCE, OUT)
doc = Document(OUT)

heading = next((p for p in doc.paragraphs if p.text.strip() == "Conclusiones:"), None)
if heading is not None:
    first_xml = heading._p.getnext()
    if first_xml is not None:
        conclusions = [
            "El servidor aplica los cambios de trofeos al estado protegido y publica después el total en un leaderboard configurado con keepLatest.",
            "El cliente ya dispone de consultas para el top 10, el propio puesto, los vecinos y la vista de temporada; la autenticación UGS y la tabla remota son necesarias para verificarlas en ejecución.",
            "La tabla trofeos_dvsc se creó en el Dashboard de production y se verificaron los niveles Bronce, Plata y Oro. El despliegue de Cloud Code, Remote Config y Access Control sigue pendiente: ugs status local no encuentra credenciales."
        ]
        first = Paragraph(first_xml, heading._parent)
        previous = None
        for index, sentence in enumerate(conclusions):
            target = first if index == 0 else Paragraph(deepcopy(first_xml), heading._parent)
            if index > 0: previous._p.addnext(target._p)
            target.clear(); run = target.add_run(sentence); run.font.name = "Arial"; run.font.size = Pt(10)
            previous = target

doc.add_page_break()
doc.add_heading("Implementación y evidencias del Laboratorio 11", level=1)
doc.add_paragraph("Se prepararon localmente el módulo, la tabla, la política de acceso, la configuración de temporada y las consultas del cliente para integrar el ranking. Este anexo identifica qué se implementó y qué depende de una sesión UGS autenticada; las capturas de código son evidencia local, no una prueba de publicación en Dashboard.")

doc.add_heading("Resultado de implementación local", level=2)
items = [
    "La tabla trofeos_dvsc existe en el Dashboard de production con orden descendente, Latest score, reinicio mensual desde 1 de enero de 2027 a las 05:00 UTC y niveles Bronce (mínimo), Plata (100) y Oro (200).",
    "ResolverCombate guarda el estado protegido y luego publica el total de trofeos con token de servicio. Si el envío falla, devuelve puesto 0 y conserva el combate guardado para resincronizar en una batalla posterior.",
    "ReglasRanking.CambioDeTrofeos suma la recompensa rival por victoria, resta la mitad por derrota y limita el saldo a cero.",
    "Unity incluye consultas top 10, posición propia, rango vecino de ±5 y la función Cloud Code VistaTemporada. Actualiza el nombre a Ana una sola vez por instalación.",
    "La política S11-politica-ranking.ac deniega escrituras de puntaje del principal Player; S11-quitar-politica.json contiene el identificador para retirar esa declaración.",
    "La escena MainFlow incluye un acceso de menú a Ranking global cuando Unity actualice su base de assets.",
    "dotnet build Tienda.sln compiló sin advertencias ni errores. El runner VSTest se anuló porque testhost no inició conexión dentro de 90 segundos; las pruebas no se cuentan como aprobadas."
]
for item in items:
    p = doc.add_paragraph(style="List Paragraph"); p.add_run("– " + item)

doc.add_heading("Comprobaciones pendientes en la nube", level=2)
table = doc.add_table(rows=1, cols=3); table.alignment = WD_TABLE_ALIGNMENT.CENTER; table.style = "Table Grid"
headers = ["Comprobación", "Estado", "Qué falta"]
for cell, value in zip(table.rows[0].cells, headers):
    cell.text = value; cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
    for run in cell.paragraphs[0].runs: run.bold = True; run.font.color.rgb = RGBColor(255,255,255)
    shd = OxmlElement("w:shd"); shd.set(qn("w:fill"), "24364B"); cell._tc.get_or_add_tcPr().append(shd)
rows = [
    ("ugs status", "Sin credenciales configuradas", "Iniciar ugs login con la clave existente en PowerShell local."),
    ("Leaderboard", "Creado en Dashboard; tabla y niveles verificados", "Capturar evidencia desde Dashboard/Entries tras publicar puntuaciones de prueba."),
    ("Remote Config + Cloud Code", "Archivos listos; no desplegados", "Autenticar la CLI local con la clave existente y desplegar S11-temporada.rc y el módulo Tienda."),
    ("Access Control", "Política lista; no desplegada", "Aplicar solo después de probar escrituras directas y confirmar que no impide nombres de jugador."),
    ("Prueba con varios jugadores", "Pendiente", "Cuatro identidades anónimas, capturas de Dashboard Entries y consulta del cliente."),
    ("Capturas remotas", "Tabla y niveles verificados; faltan las entradas y el cliente conectado", "Publicar módulo, añadir cuatro cuentas de prueba y capturar Entries/consola del juego.")
]
for row in rows:
    cells = table.add_row().cells
    for cell, value in zip(cells, row): cell.text = value; cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER

doc.add_paragraph("La tabla remota ya se creó desde el Dashboard y se verificó su configuración y sus tres niveles. Para completar la verificación multiusuario y la publicación del resto de servicios, inicia `ugs login` → `Service Account` en PowerShell local usando la clave existente y comprueba `ugs status`. El estado local de esta sesión sigue indicando que no encuentra credenciales. No escribas ni envíes el secreto por este chat.")

def add_figure(relative, caption):
    p = doc.add_paragraph(); p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.add_run().add_picture(str(ROOT / relative), width=Inches(6.25))
    c = doc.add_paragraph(caption); c.alignment = WD_ALIGN_PARAGRAPH.CENTER
    for run in c.runs: run.italic = True; run.font.size = Pt(9)

doc.add_page_break(); doc.add_heading("Evidencia local del código y la configuración", level=2)
doc.add_paragraph("Las figuras siguientes muestran extractos de archivos fuente/configuración generados desde el proyecto y el panel de juego en Unity. La tabla se creó y sus niveles se comprobaron en Dashboard; las capturas de Entries y de la ejecución multiusuario quedan pendientes porque todavía no hay módulo Cloud Code publicado ni puntuaciones de prueba.")
figures = [
    ("Lab11/evidence/interfaz-ranking.png", "Figura 1. Panel del ranking en Unity. La consulta indica que falta autenticar/desplegar servicios; no representa entradas de nube."),
    ("Lab11/evidence/tabla-trofeos.png", "Figura 2. Tabla trofeos_dvsc: keepLatest, descenso, temporada y niveles."),
    ("Lab11/evidence/reglas-trofeos.png", "Figura 3. Regla de trofeos con suelo cero."),
    ("Lab11/evidence/publicacion-servidor.png", "Figura 4. Publicación con token de servicio después del guardado del combate."),
    ("Lab11/evidence/cliente-ranking.png", "Figura 5. Consultas del SDK de Unity y endpoint VistaTemporada."),
    ("Lab11/evidence/pruebas-ranking.png", "Figura 6. Prueba de seguridad de la regla con 10 000 combates simulados; el runner aún no concluye."),
    ("Lab11/evidence/politica-acceso.png", "Figura 7. Política Access Control para negar escritura de puntajes desde Player.")
]
for figure, caption in figures: add_figure(figure, caption)
doc.save(OUT)
print(OUT)
