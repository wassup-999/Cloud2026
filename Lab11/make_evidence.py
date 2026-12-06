from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(r"C:/Github Desktop/Cloud2026")
OUT = ROOT / "Lab11/evidence"
OUT.mkdir(parents=True, exist_ok=True)
FONT = r"C:/Windows/Fonts/consola.ttf"
BOLD = r"C:/Windows/Fonts/consolab.ttf"

def capture(filename, title, source, start, end):
    lines = (ROOT / source).read_text(encoding="utf-8").splitlines()
    body = [f"{i:04d}  {lines[i-1].rstrip()}" for i in range(start, min(end, len(lines))+1)]
    regular, heading = ImageFont.truetype(FONT, 18), ImageFont.truetype(BOLD, 21)
    width, row = 1500, 28
    image = Image.new("RGB", (width, 104 + row * len(body)), "#111827")
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 0, width, 62), fill="#24364b")
    draw.text((26, 17), title, font=heading, fill="#f3f4f6")
    draw.text((26, 72), source, font=regular, fill="#7dd3fc")
    for n, line in enumerate(body):
        draw.text((26, 104+n*row), line[:128], font=regular,
                  fill="#e5e7eb" if n % 2 == 0 else "#cbd5e1")
    image.save(OUT / filename)

capture("reglas-trofeos.png", "Regla pura: victoria, derrota y suelo cero", "Tienda/Project/Ranking.cs", 12, 19)
capture("publicacion-servidor.png", "Cloud Code publica total después de guardar combate", "Tienda/Project/Ranking.cs", 28, 53)
capture("tabla-trofeos.png", "Configuración local trofeos_dvsc.lb", "Tienda/trofeos_dvsc.lb", 1, 24)
capture("politica-acceso.png", "Access Control: denegar escritura directa de Player", "Tienda/S11-politica-ranking.ac", 1, 14)
capture("pruebas-ranking.png", "Pruebas puras de trofeos, incluye 10 000 combates", "Tienda/TestProject/ProgressionTests.cs", 7, 29)
capture("cliente-ranking.png", "Unity: consultas top 10, puesto, vecinos y temporada", "Assets/Scripts/Services/UGSRankingService.cs", 16, 54)
