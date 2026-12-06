from pathlib import Path
from docx import Document
from docx.shared import Inches
from docx.enum.text import WD_ALIGN_PARAGRAPH
from pptx import Presentation
from pptx.util import Inches as PptInches, Pt as PptPt
from pptx.dml.color import RGBColor
root=Path(__file__).resolve().parents[1]
src=Path(r'C:\Users\USUARIO\Desktop\4to ciclo\Desarrollo de Videojuegos en Soluciones Cloud\Faltantes\Semana 16\GLAB-S16-MMONTGOMERY-2026-02.docx')
out=root/'Lab16'/'MontgomeryMichael_Lab16.docx'; d=Document(str(src)); d.add_page_break(); d.add_heading('Auditoría y reporte técnico — Lab 16',0)
d.add_paragraph('Corte local: 6 de diciembre de 2026. Se conserva la guía original y se agrega el reporte de seguridad, escalabilidad, resiliencia y arquitectura actual. No se atribuyen verificaciones de Dashboard ni mediciones de nube que no se realizaron en esta sesión.')
for title,body in [
('Seguridad','Cloud Code es autoridad para economía/combate; los datos principales pasan por Protected Cloud Save. No se incluyen secretos en archivos del entregable. El cliente requiere consentimiento explícito para habilitar Analytics. Pendiente verificar con token real que los writes directos a Protected fallen y auditar roles/logs en el Dashboard.'),
('Escalabilidad','Modelo por lectura del código: para p combates, CS reads 4+2p, Remote Config 1+2p, CS writes p+1 compra, leaderboard p y Cloud Code 2+p invocaciones. No hay medición de métricas estructuradas ni prueba de carga de este corte.'),
('Resiliencia','La economía conserva recibos por idOperacion con límite de 20; reintentos más allá de ese límite requieren política temporal. Unity EditMode pasó 43/43 pruebas el 6 de diciembre de 2026. La suite NUnit independiente de Cloud Code y las mediciones de red mala, carga, carrera y rollback permanecen pendientes.'),
('Deuda técnica','La matriz de cierre está en reporte-tecnico-final.md. Los faltantes de mayor prioridad son la verificación real de Access Control, instrumentación Metricas, arreglo del runner y despliegue/verificación de development.')]:
 d.add_heading(title,1); d.add_paragraph(body)
d.add_heading('Arquitectura y demostración',1)
d.add_paragraph('Se adjunta arquitectura-actual.mmd y un guion de presentación de cinco bloques en reporte-tecnico-final.md. La demostración con UGS necesita ejecutarse en development; las capturas de logs, Protected y Dashboard deben completarse allí.')
d.add_heading('Captura del Dashboard',1)
d.add_paragraph('El 6 de diciembre de 2026 se consultó Cloud Code → Logs en development. En el rango visible del 29 de noviembre al 6 de diciembre no aparecen entradas. La guía pide dos semanas; este panel se revisó por siete días, así que el resultado es parcial y no permite afirmar que no hubo errores en todo el periodo. Se ocultó el nombre de la cuenta en la captura.')
img=d.add_picture(str(root/'Lab16'/'Evidence'/'2026-12-06_cloudcode_logs_development_7d.png'),width=Inches(6.5))
d.paragraphs[-1].alignment=WD_ALIGN_PARAGRAPH.CENTER
p=d.add_paragraph('Figura 1. Cloud Code Logs, entorno development, rango de siete días sin entradas visibles.')
p.alignment=WD_ALIGN_PARAGRAPH.CENTER
d.add_paragraph('El formato de entrega de equipo `Equipo_NN` requiere el número de equipo, no presente en los archivos proporcionados. Se entrega una versión personal identificada por MontgomeryMichael y no se inventa el NN.')
for sec in d.sections: sec.top_margin=Inches(.7); sec.bottom_margin=Inches(.7)
d.save(str(out)); print(out)
ppt=Presentation(); ppt.slide_width=PptInches(13.33); ppt.slide_height=PptInches(7.5)
slides=[
('Cloud2026: cierre técnico','Auditoría S16 · Michael Montgomery Rosell · Corte local 06/12/2026'),
('1. Problema','Proteger economía y resultados del cliente; habilitar LiveOps y analítica con consentimiento.'),
('2. Arquitectura','Unity cliente → Cloud Code Tienda → Protected Cloud Save. Remote Config sirve valores; Leaderboards se actualiza después. Analytics requiere consentimiento. Ver arquitectura-actual.mmd.'),
('3. Demostración','Guion: combate + reintento idéntico; demostrar que parámetros manipulados no son autoridad; verificar Protected con auditoría real antes de presentarla. Logs development: sin entradas visibles en el rango de siete días capturado.'),
('4. Evidencia disponible','PowerShell del usuario muestra UGS autenticado y development configurado. El Dashboard muestra 7 días sin logs. dotnet test compiló, pero el runner no terminó; Unity EditMode previo: 43/43, suite del cliente. Sin stress/latencia medidos en este corte.'),
('5. Qué haría distinto','Habilitar acceso de CLI en el proceso autorizado; reparar y ejecutar NUnit; instrumentar Metricas; medir carga/red/carrera; auditar Protected, roles y los últimos 14 días; fijar retención de recibos.')]
for title,body in slides:
 slide=ppt.slides.add_slide(ppt.slide_layouts[6]); bg=slide.background.fill; bg.solid(); bg.fore_color.rgb=RGBColor(18,35,58)
 box=slide.shapes.add_textbox(PptInches(.8),PptInches(.7),PptInches(11.8),PptInches(1.1)); tf=box.text_frame; tf.text=title
 tf.paragraphs[0].font.size=PptPt(30); tf.paragraphs[0].font.bold=True; tf.paragraphs[0].font.color.rgb=RGBColor(105,210,220)
 box2=slide.shapes.add_textbox(PptInches(1),PptInches(2.25),PptInches(11.3),PptInches(3.9)); tf2=box2.text_frame; tf2.word_wrap=True; tf2.text=body
 tf2.paragraphs[0].font.size=PptPt(23); tf2.paragraphs[0].font.color.rgb=RGBColor(245,247,250)
ppt.save(str(root/'Lab16'/'MontgomeryMichael_Lab16.pptx'))
