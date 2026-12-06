from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

ROOT = Path(__file__).resolve().parents[1]

REPLACEMENTS = {
    12: {
        "MontgomeryMichael_Lab12.docx": "Lab12/MontgomeryMichael_Lab12.docx",
    },
    13: {
        "MontgomeryMichael_Lab13.docx": "Lab13/MontgomeryMichael_Lab13.docx",
        "S13-plan-telemetria.md": "Lab13/S13-plan-telemetria.md",
        "Evidence/2026-12-06_Analytics-EventManager-development.png": "Lab13/Evidence/2026-12-06_Analytics-EventManager-development.png",
        "Evidence/2026-12-06_Analytics-parameter-heroe.png": "Lab13/Evidence/2026-12-06_Analytics-parameter-heroe.png",
        "Evidence/2026-12-06_Analytics-parameters-verification.jpg": "Lab13/Evidence/2026-12-06_Analytics-parameters-verification.jpg",
        "Evidence/2026-12-06_Analytics-parameter-heroe.jpg": "Lab13/Evidence/2026-12-06_Analytics-parameter-heroe.jpg",
        "Evidence/2026-12-06_Analytics-parameter-origen.jpg": "Lab13/Evidence/2026-12-06_Analytics-parameter-origen.jpg",
        "Evidence/2026-12-06_Analytics-parameter-moneda.jpg": "Lab13/Evidence/2026-12-06_Analytics-parameter-moneda.jpg",
        "Evidence/2026-12-06_Analytics-parameter-nivel_rival.jpg": "Lab13/Evidence/2026-12-06_Analytics-parameter-nivel_rival.jpg",
        "Evidence/2026-12-06_Analytics-parameter-turnos.jpg": "Lab13/Evidence/2026-12-06_Analytics-parameter-turnos.jpg",
        "Evidence/2026-12-06_Analytics-parameter-segundos.jpg": "Lab13/Evidence/2026-12-06_Analytics-parameter-segundos.jpg",
        "Evidence/2026-12-06_Analytics-parameter-precio.jpg": "Lab13/Evidence/2026-12-06_Analytics-parameter-precio.jpg",
        "Evidence/2026-12-06_Analytics-parameter-faltante.jpg": "Lab13/Evidence/2026-12-06_Analytics-parameter-faltante.jpg",
        "Evidence/2026-12-06_Analytics-event-juego_iniciado.jpg": "Lab13/Evidence/2026-12-06_Analytics-event-juego_iniciado.jpg",
        "Evidence/2026-12-06_Analytics-event-tutorial_completado.jpg": "Lab13/Evidence/2026-12-06_Analytics-event-tutorial_completado.jpg",
    },
    14: {
        "MontgomeryMichael_Lab14.docx": "Lab14/MontgomeryMichael_Lab14.docx",
    },
    15: {
        "MontgomeryMichael_Lab15.docx": "Lab15/MontgomeryMichael_Lab15.docx",
        "informe-resiliencia.md": "Lab15/informe-resiliencia.md",
    },
    16: {
        "MontgomeryMichael_Lab16.docx": "Lab16/MontgomeryMichael_Lab16.docx",
        "reporte-tecnico-final.md": "Lab16/reporte-tecnico-final.md",
        "MontgomeryMichael_Lab16_ReporteTecnicoFinal.pdf": "Lab16/output/pdf/MontgomeryMichael_Lab16_ReporteTecnicoFinal.pdf",
        "MontgomeryMichael_Lab16.pptx": "Lab16/MontgomeryMichael_Lab16.pptx",
    },
}


def rebuild(lab: int) -> None:
    folder = ROOT / f"Lab{lab}"
    archive = folder / f"MontgomeryMichael_Lab{lab}.zip"
    replace = REPLACEMENTS[lab]
    temp = archive.with_suffix(".zip.tmp")
    written: set[str] = set()

    with ZipFile(archive, "r") as old, ZipFile(temp, "w", ZIP_DEFLATED) as new:
        for item in old.infolist():
            if item.filename in replace:
                continue
            new.writestr(item, old.read(item.filename))
            written.add(item.filename)

        for name, relative in replace.items():
            source = ROOT / relative
            if not source.is_file():
                raise FileNotFoundError(source)
            if name in written:
                raise ValueError(f"Duplicate archive entry: {name}")
            new.write(source, name)
            written.add(name)

        if len(written) != len(set(written)):
            raise ValueError(f"Duplicate entries detected in Lab {lab} archive")

    temp.replace(archive)
    with ZipFile(archive) as check:
        names = check.namelist()
        if len(names) != len(set(names)):
            raise ValueError(f"Duplicate entries detected after rebuilding Lab {lab}")
        bad = check.testzip()
        if bad:
            raise ValueError(f"Corrupt entry in Lab {lab}: {bad}")
    print(f"Lab {lab}: {archive} ({len(written)} entries)")


if __name__ == "__main__":
    for number in range(12, 17):
        rebuild(number)
