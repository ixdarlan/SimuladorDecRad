"""Unidades de tempo usadas no programa."""
from __future__ import annotations

ANO_JULIANO = 365.25 * 86400.0

SEGUNDOS = {"s": 1.0, "min": 60.0, "h": 3600.0, "d": 86400.0, "a": ANO_JULIANO}
NOMES = {"s": "segundos", "min": "minutos", "h": "horas", "d": "dias", "a": "anos"}
SINGULAR = {"s": "segundo", "min": "minuto", "h": "hora", "d": "dia", "a": "ano"}
ORDEM = ["s", "min", "h", "d", "a"]
POR_NOME = {nome: chave for chave, nome in NOMES.items()}


def converter(valor: float, de: str, para: str) -> float:
    return valor * SEGUNDOS[de] / SEGUNDOS[para]


def unidade_adequada(segundos: float) -> str:
    """Maior unidade em que o valor fica maior ou igual a 1."""
    for chave in reversed(ORDEM):
        if segundos >= SEGUNDOS[chave]:
            return chave
    return "s"


def simbolo(chave: str) -> str:
    return chave


def inversa(chave: str) -> str:
    """Unidade de taxa, por exemplo 'a⁻¹'."""
    return f"{chave}⁻¹"
