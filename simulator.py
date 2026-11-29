"""Núcleo da simulação de decaimento radioativo (sem interface)."""
from __future__ import annotations

import math
from dataclasses import dataclass, field

import numpy as np


@dataclass
class Resultado:
    qtd_inicial: int
    taxa: float
    anos: list[int]
    nucleos: list[int]
    teorico: list[float] = field(default_factory=list)

    @property
    def restantes(self) -> int:
        return self.nucleos[-1]

    @property
    def meia_vida_teorica(self) -> float:
        """t½ = ln 2 / λ, com λ = -ln(1 - p) para probabilidade anual p."""
        return math.log(2) / -math.log(1 - self.taxa)

    @property
    def meia_vida_observada(self) -> float | None:
        """Primeiro instante (interpolado) em que restou metade da amostra."""
        alvo = self.qtd_inicial / 2
        for i in range(1, len(self.nucleos)):
            a, b = self.nucleos[i - 1], self.nucleos[i]
            if b <= alvo:
                if a == b:
                    return float(self.anos[i])
                return self.anos[i - 1] + (a - alvo) / (a - b)
        return None

    @property
    def log(self) -> list[str]:
        return [f"Ano {t}: {n:,} núcleos restantes".replace(",", ".")
                for t, n in zip(self.anos, self.nucleos)]


def validar(qtd_inicial: int, taxa: float, anos: int) -> None:
    if qtd_inicial <= 0:
        raise ValueError("A quantidade inicial deve ser maior que zero.")
    if qtd_inicial > 10**12:
        raise ValueError("Use no máximo 1 trilhão de núcleos.")
    if not (0 < taxa < 1):
        raise ValueError("A taxa de decaimento deve estar entre 0 e 1 (ex.: 0.1).")
    if not (1 <= anos <= 10_000):
        raise ValueError("A duração deve estar entre 1 e 10.000 anos.")


def simular(qtd_inicial: int, taxa: float, anos: int, semente: int | None = None) -> Resultado:
    """Cada núcleo decai com probabilidade `taxa` por ano (processo binomial)."""
    validar(qtd_inicial, taxa, anos)
    rng = np.random.default_rng(semente)
    restantes = qtd_inicial
    serie = [qtd_inicial]
    for _ in range(anos):
        restantes = restantes - int(rng.binomial(restantes, taxa)) if restantes else 0
        serie.append(restantes)
    tempos = list(range(anos + 1))
    teorico = [qtd_inicial * (1 - taxa) ** t for t in tempos]
    return Resultado(qtd_inicial, taxa, tempos, serie, teorico)


# Compatibilidade com a versão anterior
def simular_decaimento_radioativo(qtd_inicial: int, taxa: float, anos: int):
    r = simular(qtd_inicial, taxa, anos)
    return r.anos, r.nucleos, r.log
