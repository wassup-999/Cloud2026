from pathlib import Path
from docx import Document
from docx.shared import Inches
from docx.enum.text import WD_ALIGN_PARAGRAPH
root=Path(__file__).resolve().parents[1]
src=Path(r'C:\Users\USUARIO\Desktop\4to ciclo\Desarrollo de Videojuegos en Soluciones Cloud\Faltantes\Semana 15\GLAB-S15-MMONTGOMERY-2026-02.docx')
out=root/'Lab15'/'MontgomeryMichael_Lab15.docx'; d=Document(str(src)); d.add_page_break(); d.add_heading('Implementación y reporte de resiliencia — Lab 15',0)
d.add_paragraph('Fecha: 6 de diciembre de 2026. Las pruebas UGS se mantienen pendientes; esta sección registra la evidencia actual sin trasladar mediciones históricas como si fueran de este corte.')
d.add_heading('Pruebas locales y acceso',1)
d.add_paragraph('La suite NUnit de Cloud Code compiló, pero `dotnet test` se quedó tras encontrar el ensamblado de pruebas y no emitió un resumen. No se declara aprobada. Unity EditMode había pasado 43/43 pruebas en el corte previo del mismo día; es la suite del cliente, no Cloud Code.')
d.add_paragraph('La captura siguiente es la PowerShell del usuario: muestra la cuenta de servicio activa y el entorno development configurado. La CLI en el proceso aislado de Codex no hereda esa sesión.')
img=d.add_picture(str(root/'Lab15'/'Evidence'/'2026-12-06_ugs_status_development_user_terminal.png'),width=Inches(6.6))
d.paragraphs[-1].alignment=WD_ALIGN_PARAGRAPH.CENTER
p=d.add_paragraph('Figura 1. `ugs status` y configuración de development observados en la terminal del usuario. No contiene el secreto de servicio.')
p.alignment=WD_ALIGN_PARAGRAPH.CENTER
d.add_heading('Pruebas de resiliencia pendientes',1)
for s in ['Simular 2000 ms de latencia y 30 % de pérdida, y registrar reintentos/duración.','Repetir compras y combates con el mismo idOperacion y verificar una sola mutación en Cloud Save.','Probar retención de 20 recibos y documentar una política temporal.','Ejecutar 50 peticiones simultáneas y dos compras en carrera; registrar media, p95, peor caso y errores.','Agregar capturas auténticas de las ejecuciones. No se inventaron tiempos, resultados ni estados de Dashboard.']:
 d.add_paragraph('• '+s)
d.add_paragraph('La guía original incluye cifras de una corrida histórica; no se presentan como resultados medidos el 6 de diciembre de 2026.')
for sec in d.sections: sec.top_margin=Inches(.7); sec.bottom_margin=Inches(.7)
d.save(str(out)); print(out)
