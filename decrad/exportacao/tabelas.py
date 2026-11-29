"""Gravação de tabelas em CSV no formato que o Excel em português abre direto."""
from __future__ import annotations

import csv
import math
from typing import Iterable, Sequence


def _celula(valor) -> str:
    if isinstance(valor, float):
        if math.isnan(valor):
            return ""
        return f"{valor:.10g}".replace(".", ",")
    return str(valor)


def salvar_csv(caminho: str, cabecalho: Sequence[str], linhas: Iterable[Sequence],
               metadados: Sequence[tuple[str, str]] = ()) -> None:
    """Separador ';', vírgula decimal e UTF-8 com BOM. Metadados vão antes da tabela."""
    with open(caminho, "w", newline="", encoding="utf-8-sig") as arquivo:
        escritor = csv.writer(arquivo, delimiter=";")
        for chave, valor in metadados:
            escritor.writerow([chave, valor])
        if metadados:
            escritor.writerow([])
        escritor.writerow(cabecalho)
        for linha in linhas:
            escritor.writerow([_celula(v) for v in linha])
