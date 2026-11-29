# Receita do PyInstaller para gerar o DecRad.exe (um arquivo só, sem console).
# Uso, a partir da raiz do repositório:  pyinstaller empacotamento/DecRad.spec
import os
from PyInstaller.utils.hooks import collect_data_files, collect_submodules

import sys

raiz = os.path.abspath(os.path.join(SPECPATH, ".."))
sys.path.insert(0, raiz)  # para collect_submodules encontrar o pacote decrad
assets = os.path.join(raiz, "decrad", "assets")

a = Analysis(
    [os.path.join(raiz, "main.py")],
    pathex=[raiz],
    datas=collect_data_files("customtkinter") + [(assets, "decrad/assets")],
    hiddenimports=collect_submodules("decrad"),
    excludes=["pytest", "IPython", "PyQt5", "PySide6", "PyQt6", "PySide2", "pandas", "scipy"],
    noarchive=False,
)
pyz = PYZ(a.pure)
splash = Splash(os.path.join(assets, "splash.png"), binaries=a.binaries, datas=a.datas,
                text_pos=None, minify_script=True, always_on_top=False)
exe = EXE(
    pyz, a.scripts, splash, splash.binaries, a.binaries, a.datas, [],
    name="DecRad",
    console=False,
    upx=False,
    icon=os.path.join(assets, "icone.ico"),
    version=os.path.join(SPECPATH, "versao_windows.txt"),
)
