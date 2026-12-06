from pathlib import Path
from shutil import copy2, copytree, rmtree
from zipfile import ZipFile, ZIP_DEFLATED

ROOT = Path(r"C:/Github Desktop/Cloud2026").resolve()
PACKAGE = (ROOT / "Lab10/package/MontgomeryMichael_Lab10").resolve()
assert PACKAGE.is_relative_to(ROOT)
if PACKAGE.exists():
    rmtree(PACKAGE)
PACKAGE.mkdir(parents=True)

def copy_file(src, rel):
    dst = PACKAGE / rel
    dst.parent.mkdir(parents=True, exist_ok=True)
    copy2(ROOT / src, dst)

copy_file("Tienda/Tienda.sln", "Tienda/Tienda.sln")
copy_file("Tienda/global.json", "Tienda/global.json")
copy_file("Tienda/.gitignore", "Tienda/.gitignore")
copy_file("Tienda/README.md", "Tienda/README.md")
for folder in ("Project", "TestProject"):
    copytree(ROOT / "Tienda" / folder, PACKAGE / "Tienda" / folder,
             ignore=lambda _directory, names: {n for n in names if n in {"bin", "obj"}},
             dirs_exist_ok=True)
for name in ("S08-rivales-npc.rc", "S09-consulta-nivel.json", "S09-indice-nivel.json", "S10-progresion.rc"):
    copy_file(f"Tienda/{name}", f"Tienda/{name}")

copytree(ROOT / "Assets/Scripts", PACKAGE / "Assets/Scripts",
         ignore=lambda _directory, names: {n for n in names if n in {"bin", "obj"}}, dirs_exist_ok=True)
for rel in (
    "Assets/Editor/MainFlowSceneBuilder.cs", "Assets/Editor/MainFlowSceneBuilder.cs.meta",
    "Assets/Scenes/MainFlow.unity", "Assets/Scenes/MainFlow.unity.meta",
):
    copy_file(rel, rel)

for name in (
    "Lab10-combate-progresion-hires-1.png",
    "Lab09-CloudCode-endpoints.png",
):
    src = ROOT / "Tienda/Evidence" / name
    if src.exists():
        (PACKAGE / "Evidence").mkdir(parents=True, exist_ok=True)
        copy2(src, PACKAGE / "Evidence" / name)
copytree(ROOT / "Lab10/evidence", PACKAGE / "Evidence/Extractos-fuente", dirs_exist_ok=True)
copy_file("Lab10/GLAB-S10-MMONTGOMERY-2026-02_Resuelto.docx", "GLAB-S10-MMONTGOMERY-2026-02_Resuelto.docx")
copy_file("C:/Users/USUARIO/Desktop/4to ciclo/Desarrollo de Videojuegos en Soluciones Cloud/Faltantes/Semana 10/GLAB-S10-MMONTGOMERY-2026-02.docx", "GLAB-S10-MMONTGOMERY-2026-02_Original.docx")
(PACKAGE / "README.txt").write_text(
    "Lab 10 - Backend de progresión y entrega segura de recompensas\n\n"
    "Incluye el módulo Tienda sin bin/obj, S10-progresion.rc, pruebas, cliente y escena Unity, "
    "guía original y resuelta, y capturas.\n"
    "No incluye claves ni secretos.\n"
    "Cloud Code/Remote Config y Cloud Save Protected no se desplegaron/verificaron desde esta "
    "máquina porque `ugs` no tiene credenciales locales activas; confirma publicación y estado "
    "de seis claves Protected al iniciar sesión.\n",
    encoding="utf-8")

archive = ROOT / "MontgomeryMichael_Lab10.zip"
with ZipFile(archive, "w", ZIP_DEFLATED, compresslevel=8) as zf:
    for file in PACKAGE.rglob("*"):
        if file.is_file() and not ({"bin", "obj", ".git"} & set(file.parts)):
            zf.write(file, file.relative_to(PACKAGE.parent))
print(archive)
