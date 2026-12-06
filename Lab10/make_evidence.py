from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(r"C:/Github Desktop/Cloud2026")
OUT = ROOT / "Lab10/evidence"
OUT.mkdir(parents=True, exist_ok=True)
FONT_PATH = r"C:/Windows/Fonts/consola.ttf"
FONT_BOLD = r"C:/Windows/Fonts/consolab.ttf"

def capture(filename, title, source, lines, max_lines=40):
    src = ROOT / source
    text = src.read_text(encoding="utf-8").splitlines()
    body = []
    for line_no in lines:
        if line_no <= len(text):
            body.append(f"{line_no:04d}  {text[line_no-1].rstrip()}")
    body = body[:max_lines]
    font = ImageFont.truetype(FONT_PATH, 19)
    bold = ImageFont.truetype(FONT_BOLD, 22)
    width = 1500
    row_h = 29
    height = 92 + row_h * len(body) + 28
    im = Image.new("RGB", (width, height), "#111827")
    draw = ImageDraw.Draw(im)
    draw.rectangle((0, 0, width, 64), fill="#24364b")
    draw.text((28, 17), title, font=bold, fill="#f3f4f6")
    draw.text((28, 72), source, font=font, fill="#7dd3fc")
    y = 106
    for i, line in enumerate(body):
        if y + row_h > height - 8: break
        draw.text((28, y), line[:124], font=font, fill="#e5e7eb" if i % 2 == 0 else "#cbd5e1")
        y += row_h
    im.save(OUT / filename)

capture("config-progresion.png", "Configuración de progresión (archivo local)", "Tienda/S10-progresion.rc", list(range(1, 45)))
capture("reglas-progresion.png", "Reglas de XP y subidas de nivel (archivo local)", "Tienda/Project/Progresion.cs", list(range(108, 142)))
capture("botin-progresion.png", "Tabla de botín con semilla independiente (archivo local)", "Tienda/Project/Progresion.cs", list(range(143, 166)))
capture("combate-idempotencia.png", "Idempotencia y escritura de las seis claves (archivo local)", "Tienda/Project/Combate.cs", list(range(42, 51)) + list(range(316, 333)))
capture("nodo-seguro.png", "Validación del nodo desde el servidor (archivo local)", "Tienda/Project/Progresion.cs", list(range(192, 229)))
capture("pruebas-progresion.png", "Pruebas de progresión (archivo local)", "Tienda/TestProject/ProgressionTests.cs", list(range(9, 44)))
