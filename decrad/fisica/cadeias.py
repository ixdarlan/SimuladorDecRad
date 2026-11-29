"""Cadeia de dois decaimentos: pai (A) → filho (B) → produto final (C).

Uma fração b dos decaimentos do pai produz o filho; o restante vai direto para C.
"""
from __future__ import annotations

import math
import time
from dataclasses import dataclass, field
from functools import cached_property

import numpy as np

from .decaimento import LIMITE_N0, LIMITE_PASSOS, novo_gerador, rk4_linear

LN2 = math.log(2)


@dataclass(frozen=True)
class ConfigCadeia:
    n0: int
    meia_vida_pai: float
    meia_vida_filho: float
    ramificacao: float
    duracao: float
    passos: int
    unidade: str = "d"
    semente: int | None = None

    @property
    def lam_a(self) -> float:
        return LN2 / self.meia_vida_pai

    @property
    def lam_b(self) -> float:
        return LN2 / self.meia_vida_filho

    @property
    def dt(self) -> float:
        return self.duracao / self.passos

    def tempos(self) -> np.ndarray:
        return np.linspace(0.0, self.duracao, self.passos + 1)

    def matriz(self) -> np.ndarray:
        la, lb, b = self.lam_a, self.lam_b, self.ramificacao
        return np.array([[-la, 0.0, 0.0],
                         [b * la, -lb, 0.0],
                         [(1 - b) * la, lb, 0.0]])

    def validar(self) -> None:
        if not (1 <= self.n0 <= LIMITE_N0):
            raise ValueError("A quantidade inicial do pai precisa estar entre 1 e 10¹² núcleos.")
        for nome, valor in (("do pai", self.meia_vida_pai), ("do filho", self.meia_vida_filho)):
            if not (valor > 0 and math.isfinite(valor)):
                raise ValueError(f"A meia-vida {nome} precisa ser um número positivo.")
        if not (0 < self.ramificacao <= 1):
            raise ValueError("A razão de ramificação precisa estar entre 0 (exclusive) e 1.")
        if not (self.duracao > 0 and math.isfinite(self.duracao)):
            raise ValueError("A duração precisa ser maior que zero.")
        if not (1 <= self.passos <= LIMITE_PASSOS):
            raise ValueError("Use entre 1 e 20.000 passos.")


def _iguais(la: float, lb: float) -> bool:
    return abs(la - lb) <= 1e-12 * max(la, lb)


def bateman(cfg: ConfigCadeia, t) -> np.ndarray:
    """Solução analítica (equações de Bateman) com N_B(0) = N_C(0) = 0. Colunas A, B, C."""
    t = np.asarray(t, float)
    la, lb, b, n0 = cfg.lam_a, cfg.lam_b, cfg.ramificacao, cfg.n0
    a = n0 * np.exp(-la * t)
    if _iguais(la, lb):
        bb = b * la * n0 * t * np.exp(-la * t)
    else:
        bb = b * la * n0 / (lb - la) * (np.exp(-la * t) - np.exp(-lb * t))
    c = n0 - a - bb
    return np.column_stack([a, bb, c])


def probabilidades_passo(cfg: ConfigCadeia) -> tuple[float, float, float, float]:
    """Probabilidades exatas de transição em um passo Δt.

    Um núcleo do pai termina o passo como pai (p_aa), como filho (p_ab) ou como produto final.
    Um núcleo do filho permanece filho com probabilidade p_bb.
    """
    la, lb, b, dt = cfg.lam_a, cfg.lam_b, cfg.ramificacao, cfg.dt
    p_aa = math.exp(-la * dt)
    if _iguais(la, lb):
        p_ab = b * la * dt * math.exp(-la * dt)
    else:
        p_ab = b * la / (lb - la) * (math.exp(-la * dt) - math.exp(-lb * dt))
    p_ab = min(max(p_ab, 0.0), 1.0 - p_aa)
    p_ac = max(0.0, 1.0 - p_aa - p_ab)
    p_bb = math.exp(-lb * dt)
    return p_aa, p_ab, p_ac, p_bb


def estocastico_cadeia(cfg: ConfigCadeia, rng: np.random.Generator) -> np.ndarray:
    """Cadeia de Markov exata amostrada a cada Δt (multinomial para o pai, binomial para o filho)."""
    p_aa, p_ab, p_ac, p_bb = probabilidades_passo(cfg)
    saida = np.empty((cfg.passos + 1, 3), dtype=np.int64)
    a, b, c = cfg.n0, 0, 0
    saida[0] = (a, b, c)
    pvals = [p_aa, p_ab, p_ac]
    for k in range(1, cfg.passos + 1):
        fica_a, vira_b, vira_c = rng.multinomial(a, pvals) if a else (0, 0, 0)
        fica_b = int(rng.binomial(b, p_bb)) if b else 0
        c += int(vira_c) + (b - fica_b)
        a, b = int(fica_a), int(vira_b) + fica_b
        saida[k] = (a, b, c)
    return saida


CLASSIFICACOES = {
    "secular": "Equilíbrio secular",
    "transiente": "Equilíbrio transiente",
    "sem_equilibrio": "Sem equilíbrio",
}


def classificar(meia_vida_pai: float, meia_vida_filho: float) -> str:
    """Secular se o pai vive 100 vezes mais que o filho; transiente se vive mais; senão, sem equilíbrio."""
    if meia_vida_pai <= meia_vida_filho:
        return "sem_equilibrio"
    if meia_vida_pai / meia_vida_filho >= 100:
        return "secular"
    return "transiente"


@dataclass
class ResultadoCadeia:
    cfg: ConfigCadeia
    semente: int
    t: np.ndarray
    analitico: np.ndarray
    estocastico: np.ndarray
    rk4: np.ndarray
    tempo_calculo: float = field(default=0.0)

    @property
    def classificacao(self) -> str:
        return classificar(self.cfg.meia_vida_pai, self.cfg.meia_vida_filho)

    @cached_property
    def t_max(self) -> float:
        """Instante em que a população do filho é máxima: ln(λB/λA)/(λB − λA)."""
        la, lb = self.cfg.lam_a, self.cfg.lam_b
        if _iguais(la, lb):
            return 1 / la
        return math.log(lb / la) / (lb - la)

    @property
    def nb_max(self) -> float:
        return float(bateman(self.cfg, [self.t_max])[0, 1])

    @property
    def razao_equilibrio(self) -> float | None:
        """Razão A_B/A_A para t grande, quando há equilíbrio: b·λB/(λB − λA)."""
        la, lb = self.cfg.lam_a, self.cfg.lam_b
        if lb <= la:
            return None
        return self.cfg.ramificacao * lb / (lb - la)

    def atividades(self, populacoes: np.ndarray) -> np.ndarray:
        """Atividade do pai e do filho, em decaimentos por unidade de tempo."""
        return np.column_stack([self.cfg.lam_a * populacoes[:, 0], self.cfg.lam_b * populacoes[:, 1]])

    @property
    def erro_rk4_max(self) -> float:
        referencia = self.analitico[:, :2]
        relevante = referencia > 1e-9 * self.cfg.n0
        erro = np.abs(self.rk4[:, :2] - referencia)[relevante] / referencia[relevante]
        return float(erro.max()) if erro.size else 0.0


def simular_cadeia(cfg: ConfigCadeia) -> ResultadoCadeia:
    cfg.validar()
    inicio = time.perf_counter()
    rng, semente = novo_gerador(cfg.semente)
    t = cfg.tempos()
    exata = bateman(cfg, t)
    sorteio = estocastico_cadeia(cfg, rng)
    numerico = rk4_linear(cfg.matriz(), [cfg.n0, 0.0, 0.0], cfg.dt, cfg.passos)
    return ResultadoCadeia(cfg, semente, t, exata, sorteio, numerico, time.perf_counter() - inicio)
