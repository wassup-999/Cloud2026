from pathlib import Path
from docx import Document
from docx.shared import Inches

root=Path(__file__).resolve().parents[1]
src=Path(r'C:\Users\USUARIO\Desktop\4to ciclo\Desarrollo de Videojuegos en Soluciones Cloud\Faltantes\Semana 13\GLAB-S13-MMONTGOMERY-2026-02.docx')
out=root/'Lab13'/'MontgomeryMichael_Lab13.docx'
d=Document(str(src)); d.add_page_break(); d.add_heading('Implementación y evidencias — Lab 13',0)
d.add_paragraph('Estado local y Dashboard revisado el 6 de diciembre de 2026. Se conserva la guía original, incluidas sus imágenes. Esta sección distingue el código local de las verificaciones que requieren el servicio Analytics en Dashboard.')
d.add_heading('Implementación local',1)
for s in ['Se añadió Unity Analytics 6.3.0 al manifiesto y ensamblado del proyecto.','Telemetria usa CustomEvent/RecordEvent; el consentimiento habilita la recolección solo después de la acción del jugador y ofrece el PrivacyUrl.','Se instrumentaron inicio de juego, tienda, primer combate, combates ganados/perdidos y compras/rechazos. El nivel del rival y el héroe se toman de la respuesta autoritativa del servidor.','Se añadió el plan de nueve eventos con nombres y parámetros en S13-plan-telemetria.md.','Unity EditMode: 43/43 pruebas pasaron el 6 de diciembre de 2026. Este resultado valida la suite local y no la recepción de Analytics en la nube.','Event Manager en development confirma ocho parámetros personalizados: heroe, origen y moneda (STRING); nivel_rival, turnos, segundos, precio y faltante (INTEGER).','En Event Manager se crearon y habilitaron juego_iniciado y tutorial_completado; el segundo está vinculado a segundos. Los otros siete esquemas aún no constan en el Dashboard.']:
 d.add_paragraph('• '+s)
for fname, caption in [('2026-12-06_Analytics-EventManager-development.png','Figura. Event Manager en development; captura inicial del entorno antes de completar los parámetros personalizados.'),('2026-12-06_Analytics-parameters-verification.jpg','Figura. Event Manager confirma el parámetro origen (STRING).')]:
 img=root/'Lab13'/'Evidence'/fname
 if img.exists():
  d.add_picture(str(img),width=Inches(6.4)); d.add_paragraph(caption).alignment=1
for name, kind in [('heroe','STRING'),('origen','STRING'),('moneda','STRING'),('nivel_rival','INTEGER'),('turnos','INTEGER'),('segundos','INTEGER'),('precio','INTEGER'),('faltante','INTEGER')]:
 fname=f'2026-12-06_Analytics-parameter-{name}.jpg'
 img=root/'Lab13'/'Evidence'/fname
 if img.exists():
  d.add_picture(str(img),width=Inches(6.4))
  d.add_paragraph(f'Figura. Event Manager muestra el parámetro {name} con tipo {kind}.').alignment=1
for name, caption in [('juego_iniciado','Event Manager confirma juego_iniciado habilitado en development.'),('tutorial_completado','Event Manager confirma tutorial_completado habilitado en development; la fila muestra 0 eventos válidos e inválidos.')]:
 img=root/'Lab13'/'Evidence'/f'2026-12-06_Analytics-event-{name}.jpg'
 if img.exists():
  d.add_picture(str(img),width=Inches(6.4)); d.add_paragraph(f'Figura. {caption}').alignment=1
d.add_heading('Pendiente de Dashboard / ejecución',1)
for s in ['Crear y habilitar los siete esquemas pendientes: primer_combate_iniciado, combate_iniciado, combate_ganado, combate_perdido, tienda_abierta, personaje_comprado y compra_fallida_sin_fondos; juego_iniciado y tutorial_completado ya están en development.','Ejecutar sesiones con consentimiento y comprobar Valid Events/Invalid Events con ExternalUserId independiente por usuario; esta verificación aún no se ha realizado.','Crear y capturar el funnel de cuatro pasos y el reporte por héroe × nivel de rival después de generar eventos válidos. La consola local no prueba recepción ni validez en la nube.','tutorial_completado tiene su método de registro y esquema, pero no existe todavía un tutorial jugable que invoque el método.']:
 d.add_paragraph('• '+s)
d.add_paragraph('No se agregaron capturas simuladas del Dashboard. La guía original conserva las figuras de referencia; las capturas de Event Manager, Funnels y Data Explorer de este proyecto deben tomarse tras la verificación real.')
for sec in d.sections: sec.top_margin=Inches(.7); sec.bottom_margin=Inches(.7)
d.save(str(out)); print(out)
