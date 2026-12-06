from pathlib import Path
from docx import Document
from docx.shared import Inches
root=Path(__file__).resolve().parents[1]
src=Path(r'C:\Users\USUARIO\Desktop\4to ciclo\Desarrollo de Videojuegos en Soluciones Cloud\Faltantes\Semana 15\GLAB-S15-MMONTGOMERY-2026-02.docx')
out=root/'Lab15'/'MontgomeryMichael_Lab15.docx'; d=Document(str(src)); d.add_page_break(); d.add_heading('Implementación y reporte de resiliencia — Lab 15',0)
d.add_paragraph('Fecha: 6 de diciembre de 2026. Esta sección describe lo que se implementó y el resultado real del intento de pruebas locales.')
d.add_heading('Cambios y medición local',1)
for s in ['Se ampliaron las pruebas puras de combate con entrada vacía, empate y selección de objetivos.','Unity EditMode pasó 43/43 pruebas el 6 de diciembre de 2026. Esto cubre la suite del cliente Unity, no la suite NUnit del módulo Cloud Code. El proyecto Cloud2026.Tests.csproj generado por Unity se limita a compilar al invocar dotnet test.','No se habilitó conexión ni bot para ejecutar stress en development.']:
 d.add_paragraph('• '+s)
d.add_heading('Pasos de la guía pendientes',1)
for s in ['Ejecutar por separado la suite NUnit de Cloud Code y registrar su conteo final aprobado.','Mutar deliberadamente una regla y demostrar prueba roja/verde.','Construir y ejecutar red_mala.py y bot_carga.py para idempotencia, límite 50 concurrentes y carrera de compras; capturar las métricas.','Agregar capturas verdaderas del dashboard/terminal con secretos ocultos.']:
 d.add_paragraph('• '+s)
d.add_paragraph('Los datos medidos contra development en la guía original se mantienen como referencia histórica y no se presentan como mediciones de esta ejecución.')
for sec in d.sections: sec.top_margin=Inches(.7); sec.bottom_margin=Inches(.7)
d.save(str(out)); print(out)
