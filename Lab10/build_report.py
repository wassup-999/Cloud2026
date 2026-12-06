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
SOURCE = Path(r"C:/Users/USUARIO/Desktop/4to ciclo/Desarrollo de Videojuegos en Soluciones Cloud/Faltantes/Semana 10/GLAB-S10-MMONTGOMERY-2026-02.docx")
OUT = ROOT / "Lab10" / "GLAB-S10-MMONTGOMERY-2026-02_Resuelto.docx"
copy2(SOURCE, OUT)
doc = Document(OUT)

# Complete the original numbered conclusions placeholder while preserving its list numbering.
heading = next((p for p in doc.paragraphs if p.text.strip() == "Conclusiones:"), None)
if heading is not None:
    first_xml = heading._p.getnext()
    if first_xml is not None:
        conclusions = [
            "La progresión se calcula en el servidor con estado protegido; el cliente solicita acciones y presenta el resultado.",
            "Una escritura por lote y el mismo idOperacion evitan volver a entregar XP, niveles, moneda y botín cuando hay reintentos.",
            "La configuración permite ajustar experiencia y botín. El Dashboard todavía debe confirmar la versión y el estado Protected antes de dar por completado el despliegue."
        ]
        first = Paragraph(first_xml, heading._parent)
        previous = None
        for index, sentence in enumerate(conclusions):
            target = first if index == 0 else Paragraph(deepcopy(first_xml), heading._parent)
            if index > 0:
                previous._p.addnext(target._p)
            target.clear()
            run = target.add_run(sentence)
            run.bold = False; run.font.name = "Arial"; run.font.size = Pt(10)
            previous = target

doc.add_page_break()
doc.add_heading("Implementación y evidencias del laboratorio", level=1)
doc.add_paragraph(
    "Se implementó en Tienda la progresión de cuenta y héroes, la asignación de botín "
    "determinista, la persistencia protegida e idempotente del combate y el desbloqueo seguro "
    "de nodos. Este anexo diferencia el código y la compilación local de los pasos de nube que "
    "requieren una sesión de Unity Gaming Services autenticada."
)

doc.add_heading("Resultado local", level=2)
for item in [
    "Tienda/Project/Progresion.cs añade reglas puras para experiencia, costo cuadrático y subida de varios niveles con sobrante, botín con semilla separada y validación de prerequisitos/nivel de cuenta.",
    "Tienda/S10-progresion.rc define victoria 50 XP, derrota 15 XP, +1 por turno hasta 20, nivel máximo 10, costo base 100 y bono de atributos 5 % por nivel. Se define caidosGanan=false.",
    "ResolverCombate acepta idOperacion, devuelve el resultado anterior sin volver a premiar cuando se repite, y escribe saldos, inventario, progreso, perfil, últimas 20 operaciones y último combate mediante una sola operación protegida.",
    "El inventario registra nivel y XP por héroe. El cliente genera y conserva el GUID al reintentar, refresca perfil/inventario protegidos y pide desbloquear nodos enviando solo idNodo.",
    "La escena principal agrega controles de reintento con el mismo idOperacion y desbloqueo de nodo. dotnet build de Cloud2026.sln: 0 advertencias y 0 errores.",
    "Suite local: 22 pruebas aprobadas en una ejecución anterior registrada durante esta sesión (9 existentes y 13 nuevas). La última invocación del runner no concluyó; por eso se identifica como resultado previo y no como una verificación de esa última invocación."
]:
    p = doc.add_paragraph(style="List Paragraph")
    p.add_run("– " + item)

doc.add_page_break()
doc.add_heading("Estado de servicios en la nube", level=2)
table = doc.add_table(rows=1, cols=3)
table.alignment = WD_TABLE_ALIGNMENT.CENTER
table.style = "Table Grid"
headers = ["Comprobación", "Estado observado", "Alcance"]
for cell, value in zip(table.rows[0].cells, headers):
    cell.text = value
    cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
    for run in cell.paragraphs[0].runs:
        run.bold = True
        run.font.color.rgb = RGBColor(255, 255, 255)
    shd = OxmlElement("w:shd"); shd.set(qn("w:fill"), "1F4E78"); cell._tc.get_or_add_tcPr().append(shd)
for row in [
    ("Configuración progresion", "Incluida localmente", "No se afirma que S10-progresion.rc se haya publicado."),
    ("Cloud Code Tienda", "Pendiente de actualización", "La captura disponible del Dashboard enseña solo ComprarHeroe, ConsultarEconomia y HoraDelServidor; no confirma ResolverCombate ni DesbloquearNodo de esta versión."),
    ("Cloud Save Protected", "No verificado en el jugador remoto", "Sin credenciales locales activas para ejecutar el combate y capturar antes/después en Dashboard."),
    ("Compilación Unity", "Correcta", "Cloud2026.sln compila con 0 advertencias y 0 errores."),
    ("Pruebas de reglas", "22 aprobadas en ejecución previa", "La última llamada al runner quedó sin terminar y no se cuenta como un resultado nuevo.")
]:
    cells = table.add_row().cells
    for cell, value in zip(cells, row):
        cell.text = value
        cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER

doc.add_paragraph(
    "La autenticación local de `ugs` no está activa. Por ello no se ejecutaron despliegues ni "
    "mutaciones del Dashboard para Lab 10. El módulo y la llave quedan listos en el paquete; "
    "la publicación y la prueba de datos Protected deben realizarse desde una CLI autenticada."
)

def add_figure(path, caption, width=6.25):
    path = ROOT / path
    if path.exists():
        p = doc.add_paragraph(); p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.add_run().add_picture(str(path), width=Inches(width))
        c = doc.add_paragraph(caption); c.alignment = WD_ALIGN_PARAGRAPH.CENTER
        c.paragraph_format.keep_with_next = False
        for run in c.runs:
            run.italic = True; run.font.size = Pt(9)

doc.add_heading("Captura de la interfaz Unity", level=2)
doc.add_paragraph("La pantalla muestra la selección de equipo y rival, el reintento de idempotencia y el campo de nodo; corresponde a la escena local compilada.")
add_figure("Tienda/Evidence/Lab10-combate-progresion-hires-1.png", "Figura 1. Captura del Game View de Unity con los controles del Lab 10.")

doc.add_heading("Captura del módulo remoto observado", level=2)
doc.add_paragraph("Esta evidencia es del estado existente del Dashboard y se incluye para documentar que la versión remota observada aún no contiene las funciones del laboratorio.")
add_figure("Tienda/Evidence/Lab09-CloudCode-endpoints.png", "Figura 2. Cloud Code production: la versión observada de Tienda publica tres endpoints anteriores.")

doc.add_heading("Evidencia del código local", level=2)
doc.add_paragraph("Las siguientes figuras son capturas de extractos de los archivos fuente locales; no representan una publicación remota.")
add_figure("Lab10/evidence/config-progresion.png", "Figura 3. Extracto de S10-progresion.rc: experiencia, niveles, pesos de botín y nodos.")
add_figure("Lab10/evidence/reglas-progresion.png", "Figura 4. Extracto de reglas de experiencia y subidas de nivel.")
add_figure("Lab10/evidence/botin-progresion.png", "Figura 5. Botín ponderado con corriente aleatoria independiente.")
add_figure("Lab10/evidence/combate-idempotencia.png", "Figura 6. Idempotencia y escritura conjunta de las seis claves protegidas.")
add_figure("Lab10/evidence/nodo-seguro.png", "Figura 7. DesbloquearNodo valida desde configuración y estado protegido; solo recibe idNodo.")
add_figure("Lab10/evidence/pruebas-progresion.png", "Figura 8. Extracto de las pruebas automatizadas de las reglas puras.")

doc.add_heading("Alcance de la entrega", level=2)
doc.add_paragraph(
    "El ZIP contiene el módulo C#, configuración Remote Config, pruebas, cliente Unity, escena "
    "y evidencias. No contiene credenciales, binarios ni carpetas bin/obj. El despliegue, la "
    "lectura de las seis claves Protected del jugador y las capturas de un combate real en "
    "Dashboard quedan pendientes de la sesión autenticada."
)

doc.save(OUT)
print(OUT)
