"""Localização dos arquivos do pacote (funciona também dentro do executável do PyInstaller)."""
from __future__ import annotations

import os
from pathlib import Path

ASSETS = Path(__file__).resolve().parent / "assets"
FONTES = ASSETS / "fontes"

_registradas_mpl = False


def caminho(*partes: str) -> Path:
    return ASSETS.joinpath(*partes)


def arquivos_fonte() -> list[Path]:
    """B612 (empacotada) e STIX (vem com o Matplotlib)."""
    import matplotlib

    stix = Path(matplotlib.get_data_path()) / "fonts" / "ttf"
    proprias = sorted(FONTES.glob("*.ttf"))
    stix_texto = [stix / n for n in ("STIXGeneral.ttf", "STIXGeneralBol.ttf",
                                     "STIXGeneralItalic.ttf", "STIXGeneralBolIta.ttf")]
    return proprias + [p for p in stix_texto if p.exists()]


def registrar_fontes_matplotlib() -> None:
    global _registradas_mpl
    if _registradas_mpl:
        return
    from matplotlib import font_manager

    for arquivo in FONTES.glob("*.ttf"):
        font_manager.fontManager.addfont(os.fspath(arquivo))
    _registradas_mpl = True
