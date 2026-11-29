"""Repetição da simulação estocástica (método de Monte Carlo) e análise das flutuações."""
from __future__ import annotations

import math
import time
from dataclasses import dataclass
from functools import cached_property

import numpy as np

from .decaimento import Configuracao, analitico, novo_gerador
from .estatistica import LN2, Z95, ajustar_lote

LIMITE_PONTOS = 2_000_000  # repetições × (passos + 1)


@dataclass
class ResultadoMonteCarlo:
    cfg: Configuracao
    repeticoes: int
    semente: int
    t: np.ndarray
    trajetorias: np.ndarray        # (repetições, passos + 1)
    analitico: np.ndarray
    lam_estimados: np.ndarray      # λ ajustado em cada repetição
    tempo_calculo: float

    @cached_property
    def media(self) -> np.ndarray:
        return self.trajetorias.mean(axis=0)

    @cached_property
    def desvio(self) -> np.ndarray:
        return self.trajetorias.std(axis=0, ddof=1)

    @cached_property
    def faixa95(self) -> tuple[np.ndarray, np.ndarray]:
        baixo, alto = np.percentile(self.trajetorias, [2.5, 97.5], axis=0)
        return baixo, alto

    @cached_property
    def meias_vidas(self) -> np.ndarray:
        lam = self.lam_estimados
        validos = np.isfinite(lam) & (lam > 0)
        return LN2 / lam[validos]

    @property
    def media_meia_vida(self) -> float:
        return float(self.meias_vidas.mean()) if self.meias_vidas.size else math.nan

    @property
    def desvio_meia_vida(self) -> float:
        return float(self.meias_vidas.std(ddof=1)) if self.meias_vidas.size > 1 else math.nan

    @property
    def erro_padrao(self) -> float:
        n = self.meias_vidas.size
        return self.desvio_meia_vida / math.sqrt(n) if n > 1 else math.nan

    @property
    def ic95(self) -> tuple[float, float]:
        m, e = self.media_meia_vida, self.erro_padrao
        return m - Z95 * e, m + Z95 * e

    def q(self, indice: int) -> float:
        """Probabilidade de um núcleo sobreviver até t[indice]."""
        return math.exp(-self.cfg.lam * self.t[indice])

    def cv_observado(self, indice: int) -> float:
        m = self.media[indice]
        return float(self.desvio[indice] / m) if m > 0 else math.nan

    def cv_teorico(self, indice: int) -> float:
        q = self.q(indice)
        return math.sqrt((1 - q) / (self.cfg.n0 * q)) if q > 0 else math.nan

    def indice_mais_proximo(self, instante: float) -> int:
        return int(np.clip(round(instante / self.cfg.dt), 0, self.cfg.passos))


def validar_tamanho(repeticoes: int, passos: int) -> None:
    if not (10 <= repeticoes <= 10_000):
        raise ValueError("Use entre 10 e 10.000 repetições.")
    if repeticoes * (passos + 1) > LIMITE_PONTOS:
        raise ValueError("Simulação grande demais para a memória: reduza as repetições "
                         "ou os passos (repetições × passos até 2 milhões).")


def monte_carlo(cfg: Configuracao, repeticoes: int) -> ResultadoMonteCarlo:
    cfg.validar()
    validar_tamanho(repeticoes, cfg.passos)
    inicio = time.perf_counter()
    rng, semente = novo_gerador(cfg.semente)
    matriz = np.empty((repeticoes, cfg.passos + 1), dtype=np.int64)
    n = np.full(repeticoes, cfg.n0, dtype=np.int64)
    matriz[:, 0] = n
    for k in range(1, cfg.passos + 1):
        n = n - rng.binomial(n, cfg.p)
        matriz[:, k] = n
    t = cfg.tempos()
    lam = ajustar_lote(t, matriz)
    return ResultadoMonteCarlo(cfg, repeticoes, semente, t, matriz,
                               analitico(cfg.n0, cfg.lam, t), lam,
                               time.perf_counter() - inicio)


@dataclass
class EscalaFlutuacao:
    n0s: np.ndarray
    cv_observado: np.ndarray
    cv_teorico: np.ndarray
    q: float
    instante: float
    inclinacao: float   # expoente ajustado em log(cv) × log(N₀); a teoria prevê −1/2


def escala_flutuacao(meia_vida: float, instante: float, repeticoes: int,
                     n0s=None, semente: int | None = None) -> EscalaFlutuacao:
    """Desvio relativo de N(t*) em função de N₀.

    Para cada N₀ sorteamos diretamente N(t*) ~ Binomial(N₀, q), com q = e^(−λt*).
    """
    if n0s is None:
        n0s = np.unique(np.round(np.logspace(1, 6, 16)).astype(np.int64))
    rng, _ = novo_gerador(semente)
    q = math.exp(-LN2 / meia_vida * instante)
    if not (0 < q < 1):
        raise ValueError("Escolha um instante maior que zero e dentro do intervalo simulado.")
    obs, teo = [], []
    for n0 in n0s:
        amostra = rng.binomial(int(n0), q, size=repeticoes)
        m = amostra.mean()
        obs.append(amostra.std(ddof=1) / m if m > 0 else np.nan)
        teo.append(math.sqrt((1 - q) / (n0 * q)))
    obs, teo = np.array(obs), np.array(teo)
    validos = np.isfinite(obs) & (obs > 0)
    inclinacao = float(np.polyfit(np.log(n0s[validos]), np.log(obs[validos]), 1)[0])
    return EscalaFlutuacao(np.asarray(n0s), obs, teo, q, instante, inclinacao)
