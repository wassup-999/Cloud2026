from pathlib import Path
from shutil import copy2, copytree, rmtree
from zipfile import ZipFile, ZIP_DEFLATED

ROOT = Path(r"C:/Github Desktop/Cloud2026").resolve()
PACKAGE = ROOT / "Lab11/package/MontgomeryMichael_Lab11"
if PACKAGE.exists(): rmtree(PACKAGE)
PACKAGE.mkdir(parents=True)

def copy_file(source, dest):
    target = PACKAGE / dest; target.parent.mkdir(parents=True, exist_ok=True); copy2(ROOT / source, target)

copy_file("Tienda/Tienda.sln", "Tienda/Tienda.sln")
copy_file("Tienda/global.json", "Tienda/global.json")
copy_file("Tienda/.gitignore", "Tienda/.gitignore")
copy_file("Tienda/README.md", "Tienda/README.md")
for folder in ("Project", "TestProject"):
    copytree(ROOT / "Tienda" / folder, PACKAGE / "Tienda" / folder,
             ignore=lambda _d, names: {n for n in names if n in {"bin", "obj"}}, dirs_exist_ok=True)
for name in ("S08-rivales-npc.rc", "S10-progresion.rc", "trofeos_dvsc.lb", "S11-temporada.rc",
             "S11-politica-ranking.ac", "S11-quitar-politica.json"):
    copy_file(f"Tienda/{name}", f"Tienda/{name}")
copytree(ROOT / "Assets/Scripts", PACKAGE / "Assets/Scripts",
         ignore=lambda _d, names: {n for n in names if n in {"bin", "obj"}}, dirs_exist_ok=True)
for name in ("Assets/Scripts/Cloud2026.Runtime.asmdef", "Assets/Editor/MainFlowSceneBuilder.cs",
             "Assets/Editor/MainFlowSceneBuilder.cs.meta", "Assets/Scenes/MainFlow.unity",
             "Assets/Scenes/MainFlow.unity.meta", "Packages/manifest.json", "Packages/packages-lock.json"):
    copy_file(name, name)
copy_file("Lab11/GLAB-S11-MMONTGOMERY-2026-02_Resuelto.docx", "GLAB-S11-MMONTGOMERY-2026-02_Resuelto.docx")
copy_file(r"C:/Users/USUARIO/Desktop/4to ciclo/Desarrollo de Videojuegos en Soluciones Cloud/Faltantes/Semana 11/GLAB-S11-MMONTGOMERY-2026-02.docx",
          "GLAB-S11-MMONTGOMERY-2026-02_Original.docx")
copytree(ROOT / "Lab11/evidence", PACKAGE / "Evidence/Extractos-fuente", dirs_exist_ok=True)
copy_file("Assets/Evidence/Lab11-ranking-panel.png", "Evidence/Interfaz/Lab11-ranking-panel.png")
(PACKAGE / "README.txt").write_text(
    "Laboratorio 11 — ranking de trofeos\n\nIncluye módulo Cloud Code, pruebas, cliente Unity, configuración de Leaderboards, Remote Config, Access Control y guía con evidencias locales.\n"
    "La tabla trofeos_dvsc se creó en Dashboard production con reinicio mensual y niveles Bronce, Plata y Oro. Sin binarios, secretos ni carpetas bin/obj.\n"
    "Pendiente: publicar Cloud Code y Remote Config con la clave existente, verificación multiusuario y captura de Entries. El runner VSTest no conectó con testhost.\n",
    encoding="utf-8")
archive = ROOT / "MontgomeryMichael_Lab11.zip"
with ZipFile(archive, "w", ZIP_DEFLATED, compresslevel=8) as z:
    for f in PACKAGE.rglob("*"):
        if f.is_file() and not ({"bin", "obj", ".git"} & set(f.parts)):
            z.write(f, f.relative_to(PACKAGE.parent))
print(archive, archive.stat().st_size)
