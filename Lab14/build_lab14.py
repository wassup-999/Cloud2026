from pathlib import Path
from docx import Document
from docx.shared import Inches
root=Path(__file__).resolve().parents[1]
src=Path(r'C:\Users\USUARIO\Desktop\4to ciclo\Desarrollo de Videojuegos en Soluciones Cloud\Faltantes\Semana 14\GLAB-S14-MMONTGOMERY-2026-02.docx')
out=root/'Lab14'/'MontgomeryMichael_Lab14.docx'; d=Document(str(src)); d.add_page_break(); d.add_heading('Implementación y estado de verificación — Lab 14',0)
d.add_paragraph('Fecha: 6 de diciembre de 2026. Se adjunta desplegar.ps1 y el modelo de consumo. El usuario mostró una salida real de ugs deploy exitosa en development y Unity EditMode pasó 43/43 pruebas locales. No se afirma una medición de tiempo ni una verificación del script de publicación.')
d.add_heading('Hecho localmente',1)
for s in ['Script PowerShell parametrizado por development/production, bloqueo por Confirmar, Simular, respaldos con fecha, reversión del módulo, prueba NUnit antes de mutar y despliegue de configuración antes del módulo.','Manifiesto que separa recursos CLI y configuración manual de Dashboard. Se detectó que las llaves históricas S05 y S06 no están en el checkout; el script actual no puede publicar esas llaves hasta que se agreguen.','Tabla de consumo por sesión para tres combates, con cuentas derivadas del código y fuentes actuales de precio. Las cifras no son métricas observadas.']:
 d.add_paragraph('• '+s)
d.add_heading('Pendiente / límites',1)
for s in ['Validar los subcomandos export/import y flags contra la versión instalada de UGS CLI; las 43 pruebas ejecutadas fueron de Unity EditMode, no el test gate del script Cloud Code.','No hay verificación de versión ni circuito económico REST integrado; el modo VerificarEconomia detiene con error explicativo después del despliegue.','No se provocó mutación deliberada ni reversión. El despliegue exitoso de la captura del usuario no valida este script de automatización.','La instrumentación estructurada Metricas para las tres funciones principales y el pipeline CI permanecen por implementar.']:
 d.add_paragraph('• '+s)
d.add_paragraph('El script no contiene credenciales. Lee UGS_PROJECT_ID y usa el perfil local de ugs login. Nunca se incluye material secreto en el ZIP.')
for sec in d.sections: sec.top_margin=Inches(.7); sec.bottom_margin=Inches(.7)
d.save(str(out)); print(out)
