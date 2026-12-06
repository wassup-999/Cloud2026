from pathlib import Path
from xml.sax.saxutils import escape
from reportlab.lib import colors
from reportlab.lib.enums import TA_CENTER
from reportlab.lib.pagesizes import letter
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.units import inch
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle

root=Path(__file__).resolve().parents[1]
out=root/'Lab16'/'output'/'pdf'/'MontgomeryMichael_Lab16_ReporteTecnicoFinal.pdf'
out.parent.mkdir(parents=True,exist_ok=True)
navy=colors.HexColor('#14243A'); teal=colors.HexColor('#138A91'); light=colors.HexColor('#EAF1F5')
styles=getSampleStyleSheet()
styles.add(ParagraphStyle(name='ReportTitle',parent=styles['Title'],fontName='Helvetica-Bold',fontSize=22,leading=27,textColor=navy,alignment=TA_CENTER,spaceAfter=10))
styles.add(ParagraphStyle(name='H1x',parent=styles['Heading1'],fontName='Helvetica-Bold',fontSize=15,leading=19,textColor=teal,spaceBefore=10,spaceAfter=6,keepWithNext=True))
styles.add(ParagraphStyle(name='Bodyx',parent=styles['BodyText'],fontSize=10,leading=14,spaceAfter=7))
styles.add(ParagraphStyle(name='Smallx',parent=styles['BodyText'],fontSize=8.5,leading=11,textColor=colors.HexColor('#536477')))
styles.add(ParagraphStyle(name='Headerx',parent=styles['BodyText'],fontName='Helvetica-Bold',fontSize=8.5,leading=11,textColor=colors.white))
def footer(c,d):
    c.saveState(); c.setStrokeColor(light); c.line(.72*inch,.58*inch,7.78*inch,.58*inch)
    c.setFont('Helvetica',8); c.setFillColor(colors.HexColor('#536477')); c.drawString(.72*inch,.38*inch,'Cloud2026 | Lab 16 | 06-12-2026'); c.drawRightString(7.78*inch,.38*inch,str(d.page)); c.restoreState()
doc=SimpleDocTemplate(str(out),pagesize=letter,leftMargin=.75*inch,rightMargin=.75*inch,topMargin=.72*inch,bottomMargin=.78*inch,title='Lab 16 - Reporte tecnico final',author='Michael Montgomery Rosell')
story=[Spacer(1,.28*inch),Paragraph('Cloud2026: reporte técnico final',styles['ReportTitle']),Paragraph('Auditoría de seguridad, escalabilidad y resiliencia<br/>Michael Montgomery Rosell | 6 de diciembre de 2026',styles['Bodyx'])]
flag=Table([[Paragraph('<b>Estado de evidencia</b>',styles['Bodyx']),Paragraph('Se consultó Cloud Code Logs en development durante 7 días, sin entradas visibles. El rango de 14 días, las pruebas de servicio y la carga siguen pendientes.',styles['Bodyx'])]],colWidths=[1.45*inch,5.25*inch])
flag.setStyle(TableStyle([('BACKGROUND',(0,0),(0,0),light),('BOX',(0,0),(-1,-1),.5,colors.HexColor('#CCD7E0')),('VALIGN',(0,0),(-1,-1),'TOP'),('LEFTPADDING',(0,0),(-1,-1),8),('RIGHTPADDING',(0,0),(-1,-1),8),('TOPPADDING',(0,0),(-1,-1),7),('BOTTOMPADDING',(0,0),(-1,-1),3)]))
story += [flag,Spacer(1,8)]
for raw in (root/'Lab16'/'reporte-tecnico-final.md').read_text(encoding='utf-8').splitlines():
    line=raw.strip()
    if not line: story.append(Spacer(1,3)); continue
    if line.startswith('# '): continue
    if line.startswith('## '): story.append(Paragraph(escape(line[3:]),styles['H1x'])); continue
    if line.startswith('- '): line='- '+line[2:]
    story.append(Paragraph(escape(line).replace('**',''),styles['Bodyx']))
story += [Spacer(1,8),Paragraph('Modelo de consumo de referencia',styles['H1x'])]
rows=[[Paragraph('Servicio',styles['Headerx']),Paragraph('Por sesión',styles['Headerx']),Paragraph('10 000 sesiones',styles['Headerx'])],['Cloud Save reads','10','100 000'],['Cloud Save writes','4','40 000'],['Remote Config reads','7','70 000'],['Cloud Code invocations','5','50 000'],['Leaderboard writes','3','30 000']]
t=Table(rows,colWidths=[2.6*inch,1.5*inch,2.6*inch],repeatRows=1)
t.setStyle(TableStyle([('BACKGROUND',(0,0),(-1,0),navy),('TEXTCOLOR',(0,0),(-1,0),colors.white),('GRID',(0,0),(-1,-1),.4,colors.HexColor('#CCD7E0')),('ROWBACKGROUNDS',(0,1),(-1,-1),[colors.white,light]),('ALIGN',(1,1),(-1,-1),'RIGHT'),('VALIGN',(0,0),(-1,-1),'MIDDLE'),('LEFTPADDING',(0,0),(-1,-1),7),('RIGHTPADDING',(0,0),(-1,-1),7),('TOPPADDING',(0,0),(-1,-1),6),('BOTTOMPADDING',(0,0),(-1,-1),6)]))
story += [t,Spacer(1,7),Paragraph('Ejemplo con tres combates y una compra. Conteos derivados del código, no medición de logs. No incluye almacenamiento, cómputo ni otros servicios. Consulte la tabla S14 y la fuente de precios antes de usarlo como presupuesto.',styles['Smallx'])]
doc.build(story,onFirstPage=footer,onLaterPages=footer)
print(out)
