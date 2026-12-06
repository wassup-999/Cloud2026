from pathlib import Path
from docx import Document
from docx.shared import Inches, Pt
from docx.enum.text import WD_ALIGN_PARAGRAPH

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Lab12' / 'MontgomeryMichael_Lab12.docx'
src = Path(r'C:\Users\USUARIO\Desktop\4to ciclo\Desarrollo de Videojuegos en Soluciones Cloud\Faltantes\Semana 12\GLAB-S12-MMONTGOMERY-2026-02.docx')
doc = Document(str(src))
doc.add_page_break()
doc.add_heading('Implementación y evidencias locales — Lab 12', 0)
doc.add_paragraph('Proyecto: Cloud2026 / Tienda. Fecha de revisión: 6 de diciembre de 2026. Esta sección documenta el estado comprobable en el código local y separa claramente las verificaciones de servicio que requieren Dashboard/UGS.')
doc.add_heading('Resultado de implementación', 1)
for p in [
    'Configuración base: Tienda/S12-campana-evento.rc deja campana_evento apagada; Tienda/S12-bonus-bienvenida.rc define ORO y cantidad cero.',
    'Reglas de evento en servidor: ReglasEvento aplica el multiplicador de daño antes de simular, el descuento al cobrar y el botín exclusivo sin mutar la tabla base. ComprarHeroe consulta Remote Config. ResolverCombate conserva el equipo ya escalado en la instantánea para poder repetirlo.',
    'Lectura en vivo: VistaEvento devuelve el estado y segundos restantes. EventoLiveOps consulta cada 15 segundos y la tienda muestra estado, descuento y contador.',
    'Bono: ReclamarBonusBienvenida calcula el nivel desde perfil Protected, consulta el monto del servidor y registra el reclamo en Protected con control de escritura. El cliente no envía cantidad, moneda ni playerId.',
    'Prueba local de compilación: dotnet build Tienda/Project/Tienda.csproj --no-restore terminó con 0 errores. El endpoint de bono presenta dos advertencias anulables de write-lock, que dependen de si el jugador aún no tiene el ítem protegido.',
    'Prueba de Unity Editor: 43/43 pruebas EditMode pasaron el 6 de diciembre de 2026. Es la suite del proyecto Unity; no sustituye pruebas de integración contra UGS.',
]: doc.add_paragraph('• ' + p)
doc.add_heading('Evidencia remota verificada', 1)
doc.add_paragraph('Unity Dashboard → Cloud Code → Módulos de C# → Tienda, entorno development. La captura confirma el módulo publicado con 10 endpoints. La salida de terminal aportada por el usuario confirma que `ugs deploy .\\Tienda.sln` terminó correctamente en development. En cambio, la captura de Remote Config presenta el estado vacío para Configs; no acredita que campana_evento ni bonus_bienvenida estén publicadas. Por ello, el despliegue de las dos configuraciones base y los overrides quedan pendientes.')
evidence = ROOT / 'Lab12' / 'Evidence' / '2026-12-06_Tienda-CloudCode-development.jpg'
if evidence.exists():
    doc.add_picture(str(evidence), width=Inches(6.5))
    cap = doc.add_paragraph('Figura. Módulo Tienda publicado en development; la tabla informa 10 endpoints.')
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
rc_evidence = ROOT / 'Lab12' / 'Evidence' / '2026-12-06_RemoteConfig-keys-development.png'
if rc_evidence.exists():
    doc.add_picture(str(rc_evidence), width=Inches(6.5))
    cap = doc.add_paragraph('Figura. Remote Config en development muestra el estado vacío de Configs; las claves base aún no aparecen como publicadas en esta evidencia.')
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
doc.add_heading('Evidencias y verificaciones pendientes', 1)
table=doc.add_table(rows=1, cols=3); table.style='Table Grid'
for c,t in zip(table.rows[0].cells,['Paso','Evidencia local incluida','Estado externo']): c.text=t
rows=[
('1–4','Fuentes C#/RC y capturas del módulo Tienda y Remote Config','Módulo Tienda publicado en development. Las dos claves base no aparecen en Configs; invocaciones funcionales y uso desde cliente pendientes'),
('5','JSON del override con ventana UTC 2027-01-01 17:05–17:12','Crear/habilitar el override en Dashboard pendiente'),
('6–7','EventoLiveOps y actualización del panel de tienda','Prueba Play y cambio en vivo/video pendiente'),
('8','Endpoint protegido y configuraciones base','Segmento JEXL y override de bienvenida pendiente en Dashboard'),
('9','Tabla de impacto debajo','Cifras son objetivos de medición, no datos observados'),
('10','ZIP y DOCX entregables','Video de activación automática pendiente; no se simula como captura real'),
]
for row in rows:
    cells=table.add_row().cells
    for c,t in zip(cells,row): c.text=t
doc.add_heading('Matriz de impacto', 1)
t=doc.add_table(rows=1, cols=5); t.style='Table Grid'
for c,x in zip(t.rows[0].cells,['Cambio','Base','Evento','Ventana UTC','Métrica por medir']): c.text=x
for row in [
('Daño global','×1.00','×1.25','2027-01-01 17:05–17:12','Duración media y tasa de victoria'),
('Precio Mago','1 200 ORO','840 ORO (−30 %)','Ventana del festival','Conversión y ORO gastado'),
('Botín','Sin emblema','EMBLEMA_FESTIVAL ×1','Ventana del festival','Combates por sesión'),
('Bienvenida','0 ORO','150 ORO a perfil nuevo','Override segmentado','Retención D1'),
]:
    cells=t.add_row().cells
    for c,x in zip(cells,row): c.text=x
doc.add_heading('Pasos reproducibles para cerrar la evidencia de nube', 1)
for s in [
    'Desplegar las dos configuraciones Remote Config en Cloud2026 (1)/development; la captura actual de Configs no muestra claves. Después guardar la salida de CLI sin credenciales junto con la verificación del proyecto y entorno.',
    'En Dashboard crear y habilitar el override festival con las mismas horas UTC del JSON; capturar la programación y la lista de overrides.',
    'Crear el override de bienvenida con segmentación de jugador nuevo y cantidad 150 ORO; verificar dos cuentas sin incluir identificadores personales en las capturas.',
    'En Play medir aparición y apagado (intervalo esperado de hasta 15 s), actualizar contador/precio y probar el reclamo una vez, repetición y perfil no elegible. Grabar video real del cambio en vivo.',
]: doc.add_paragraph(s)
doc.add_paragraph('No se incluyeron capturas inventadas del Dashboard ni del modo Play. Las capturas requeridas para esos pasos deben reemplazarse por evidencia del servicio después de ejecutar estas comprobaciones.')
for sec in doc.sections:
    sec.top_margin=Inches(.7); sec.bottom_margin=Inches(.7)
doc.save(str(OUT))
print(OUT)
