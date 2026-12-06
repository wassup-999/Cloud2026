from pathlib import Path
from docx import Document
from docx.shared import Inches

root=Path(__file__).resolve().parents[1]
src=Path(r'C:\Users\USUARIO\Desktop\4to ciclo\Desarrollo de Videojuegos en Soluciones Cloud\Faltantes\Semana 13\GLAB-S13-MMONTGOMERY-2026-02.docx')
out=root/'Lab13'/'MontgomeryMichael_Lab13.docx'
d=Document(str(src)); d.add_page_break(); d.add_heading('Implementación y evidencias — Lab 13',0)
d.add_paragraph('Estado local revisado el 6 de diciembre de 2026. Se conserva la guía original, incluidas sus imágenes. Esta sección distingue el código local de las verificaciones que requieren el servicio Analytics en Dashboard.')
d.add_heading('Implementación local',1)
for s in ['Se añadió Unity Analytics 6.3.0 al manifiesto y ensamblado del proyecto.','Telemetria usa CustomEvent/RecordEvent; el consentimiento habilita la recolección solo después de la acción del jugador y ofrece el PrivacyUrl.','Se instrumentaron inicio de juego, tienda, primer combate, combates ganados/perdidos y compras/rechazos. El nivel del rival y el héroe se toman de la respuesta autoritativa del servidor.','Se añadió el plan de nueve eventos con nombres y parámetros en S13-plan-telemetria.md.','Compilación de scripts revisada en Unity; no hubo errores. StartDataCollection produce advertencia de obsolescencia de la API 6.3.0 en este proyecto.']:
 d.add_paragraph('• '+s)
d.add_heading('Pendiente de Dashboard / ejecución',1)
for s in ['Crear los ocho parámetros en Analytics Event Manager, crear y habilitar los nueve esquemas con los tipos indicados.','Ejecutar sesiones con consentimiento, esperar el envío y comprobar Valid Events/Invalid Events con ExternalUserId independiente por usuario.','Crear y capturar el funnel de cuatro pasos y el reporte por héroe × nivel de rival. La consola local no prueba recepción ni validez en la nube.','El evento tutorial_completado tiene su método de registro, pero no existe todavía un tutorial jugable que invoque el método.']:
 d.add_paragraph('• '+s)
d.add_paragraph('No se agregaron capturas simuladas del Dashboard. La guía original conserva las figuras de referencia; las capturas de Event Manager, Funnels y Data Explorer de este proyecto deben tomarse tras la verificación real.')
for sec in d.sections: sec.top_margin=Inches(.7); sec.bottom_margin=Inches(.7)
d.save(str(out)); print(out)
