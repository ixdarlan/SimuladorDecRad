"""Preferências guardadas entre execuções (tema e última pasta usada)."""
from __future__ import annotations

import json
import os
from pathlib import Path


def _arquivo() -> Path:
    base = os.environ.get("APPDATA") or os.environ.get("XDG_CONFIG_HOME") or str(Path.home() / ".config")
    return Path(base) / "DecRad" / "preferencias.json"


def carregar() -> dict:
    try:
        return json.loads(_arquivo().read_text(encoding="utf-8"))
    except (OSError, ValueError):
        return {}


def salvar(dados: dict) -> None:
    try:
        arquivo = _arquivo()
        arquivo.parent.mkdir(parents=True, exist_ok=True)
        arquivo.write_text(json.dumps(dados, ensure_ascii=False, indent=2), encoding="utf-8")
    except OSError:
        pass
