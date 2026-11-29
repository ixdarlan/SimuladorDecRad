"""Decaimento de um único nuclídeo: modelo estocástico, solução analítica e métodos numéricos.

Convenção: o tempo é medido na unidade escolhida pelo usuário (``Configuracao.unidade``);
λ, Δt e a duração usam essa mesma unidade.
"""
from __future__ import annotations

import math
import time
from dataclasses import dataclass, field
from functools import cached_property

import numpy as np

from .estatistica import Ajuste, ajustar_exponencial
from .unidades import SEGUNDOS

LN2 = math.log(2)
LIMITE_N0 = 10**12
LIMITE_PASSOS = 20_000


def novo_gerador(semente: int | None) -> tuple[np.random.Generator, int]:
    """Gerador PCG64. Sem semente, sorteia uma de 6 dígitos para permitir reproduzir o resultado."""
    if semente is None:
        semente = int(np.random.SeedSequence().entropy % 1_000_000)
    return np.random.default_rng(semente), semente


@dataclass(frozen=True)
class Configuracao:
    n0: int
    meia_vida: float
    duracao: float
    passos: int
    unidade: str = "a"
    semente: int | None = None

    @property
    def lam(self) -> float:
        return LN2 / self.meia_vida

    @property
    def dt(self) -> float:
        return self.duracao / self.passos

    @property
    def lam_dt(self) -> float:
        return self.lam * self.dt

    @property
    def p(self) -> float:
        """Probabilidade de um núcleo decair durante um passo: 1 − e^(−λΔt)."""
        return -math.expm1(-self.lam_dt)

    @property
    def lam_por_segundo(self) -> float:
        return LN2 / (self.meia_vida * SEGUNDOS[self.unidade])

    def tempos(self) -> np.ndarray:
        return np.linspace(0.0, self.duracao, self.passos + 1)

    def validar(self) -> None:
        if self.n0 < 1:
            raise ValueError("A amostra precisa ter pelo menos 1 núcleo.")
        if self.n0 > LIMITE_N0:
            raise ValueError("Use no máximo 10¹² núcleos.")
        if not (self.meia_vida > 0 and math.isfinite(self.meia_vida)):
            raise ValueError("A meia-vida precisa ser um número positivo.")
        if not (self.duracao > 0 and math.isfinite(self.duracao)):
            raise ValueError("A duração precisa ser maior que zero.")
        if not (1 <= self.passos <= LIMITE_PASSOS):
            raise ValueError(f"Use entre 1 e {LIMITE_PASSOS:,} passos.".replace(",", "."))


# ---------------------------------------------------------------- métodos

def estocastico(n0: int, p: float, passos: int, rng: np.random.Generator) -> np.ndarray:
    """Cada núcleo sobrevive a um passo com probabilidade 1 − p, de forma independente.

    O número de decaimentos no passo é Binomial(N, p). Como a sobrevivência ao longo de Δt é
    exatamente e^(−λΔt), a amostragem é exata para qualquer tamanho de passo.
    """
    serie = np.empty(passos + 1, dtype=np.int64)
    serie[0] = n = n0
    for k in range(1, passos + 1):
        if n:
            n -= int(rng.binomial(n, p))
        serie[k] = n
    return serie


def analitico(n0: float, lam: float, t: np.ndarray) -> np.ndarray:
    """N(t) = N₀·e^(−λt)."""
    return n0 * np.exp(-lam * np.asarray(t, float))


def euler_linear(matriz, y0, dt: float, passos: int) -> np.ndarray:
    """Euler explícito para dy/dt = M·y. Erro global O(Δt)."""
    m = np.atleast_2d(np.asarray(matriz, float))
    y = np.atleast_1d(np.asarray(y0, float)).copy()
    saida = np.empty((passos + 1, y.size))
    saida[0] = y
    for k in range(passos):
        y = y + dt * (m @ y)
        saida[k + 1] = y
    return saida


def rk4_linear(matriz, y0, dt: float, passos: int) -> np.ndarray:
    """Runge–Kutta clássico de 4ª ordem para dy/dt = M·y. Erro global O(Δt⁴)."""
    m = np.atleast_2d(np.asarray(matriz, float))
    y = np.atleast_1d(np.asarray(y0, float)).copy()
    saida = np.empty((passos + 1, y.size))
    saida[0] = y
    meio = dt / 2
    for k in range(passos):
        k1 = m @ y
        k2 = m @ (y + meio * k1)
        k3 = m @ (y + meio * k2)
        k4 = m @ (y + dt * k3)
        y = y + dt / 6 * (k1 + 2 * k2 + 2 * k3 + k4)
        saida[k + 1] = y
    return saida


# ---------------------------------------------------------------- resultado

@dataclass
class ResultadoSimulacao:
    cfg: Configuracao
    semente: int
    t: np.ndarray
    estocastico: np.ndarray
    analitico: np.ndarray
    euler: np.ndarray
    rk4: np.ndarray
    ajuste: Ajuste | None
    tempo_calculo: float = field(default=0.0)

    @property
    def restantes(self) -> int:
        return int(self.estocastico[-1])

    @property
    def fracao_restante(self) -> float:
        return self.restantes / self.cfg.n0

    @cached_property
    def meia_vida_observada(self) -> float | None:
        """Instante, interpolado linearmente, em que a amostra simulada chegou à metade."""
        alvo = self.cfg.n0 / 2
        n = self.estocastico
        abaixo = np.nonzero(n <= alvo)[0]
        if not len(abaixo):
            return None
        i = int(abaixo[0])
        if i == 0:
            return 0.0
        a, b = float(n[i - 1]), float(n[i])
        if a == b:
            return float(self.t[i])
        return float(self.t[i - 1] + (a - alvo) / (a - b) * self.cfg.dt)

    @property
    def atividade_teorica(self) -> np.ndarray:
        """λ·N(t), em decaimentos por unidade de tempo."""
        return self.cfg.lam * self.analitico

    @property
    def atividade_empirica(self) -> tuple[np.ndarray, np.ndarray]:
        """Decaimentos contados em cada passo divididos por Δt, no meio do intervalo."""
        meio = self.t[:-1] + self.cfg.dt / 2
        return meio, -np.diff(self.estocastico).astype(float) / self.cfg.dt

    @property
    def atividade_inicial_bq(self) -> float:
        return self.cfg.lam_por_segundo * self.cfg.n0

    def _erro_relativo(self, serie: np.ndarray) -> np.ndarray:
        with np.errstate(divide="ignore", invalid="ignore"):
            return np.abs(serie - self.analitico) / self.analitico

    @property
    def erro_euler(self) -> np.ndarray:
        return self._erro_relativo(self.euler)

    @property
    def erro_rk4(self) -> np.ndarray:
        return self._erro_relativo(self.rk4)

    @property
    def euler_instavel(self) -> bool:
        """Com λΔt > 1 o fator (1 − λΔt) fica negativo e o Euler gera populações negativas."""
        return self.cfg.lam_dt > 1


def simular(cfg: Configuracao) -> ResultadoSimulacao:
    cfg.validar()
    inicio = time.perf_counter()
    rng, semente = novo_gerador(cfg.semente)
    t = cfg.tempos()
    serie = estocastico(cfg.n0, cfg.p, cfg.passos, rng)
    exata = analitico(cfg.n0, cfg.lam, t)
    matriz = [[-cfg.lam]]
    euler = euler_linear(matriz, [cfg.n0], cfg.dt, cfg.passos)[:, 0]
    rk4 = rk4_linear(matriz, [cfg.n0], cfg.dt, cfg.passos)[:, 0]
    ajuste = ajustar_exponencial(t, serie)
    return ResultadoSimulacao(cfg, semente, t, serie, exata, euler, rk4, ajuste,
                              time.perf_counter() - inicio)
