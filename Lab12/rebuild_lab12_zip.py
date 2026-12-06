from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

root = Path(__file__).resolve().parents[1]
lab = root / "Lab12"
archive = lab / "MontgomeryMichael_Lab12.zip"
temporary = archive.with_suffix(".tmp.zip")
evidence_files = [
    lab / "Evidence" / "2026-12-06_Tienda-CloudCode-development.jpg",
    lab / "Evidence" / "2026-12-06_RemoteConfig-keys-development.png",
]

with ZipFile(archive, "r") as original, ZipFile(temporary, "w", ZIP_DEFLATED) as updated:
    for item in original.infolist():
        if item.filename == "MontgomeryMichael_Lab12.docx" or item.filename.startswith("Evidence/"):
            continue
        updated.writestr(item, original.read(item.filename))
    updated.write(lab / "MontgomeryMichael_Lab12.docx", "MontgomeryMichael_Lab12.docx")
    for evidence in evidence_files:
        if evidence.exists():
            updated.write(evidence, f"Evidence/{evidence.name}")

temporary.replace(archive)
print(archive)
