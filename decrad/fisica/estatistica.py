"""Ajuste exponencial por mínimos quadrados ponderados e distribuições de probabilidade."""
from __future__ import annotations

import math
from dataclasses import dataclass

import numpy as np

LN2 = math.log(2)
Z95 = 1.959963984540054  # quantil 97,5 % da normal padrão


@dataclass(frozen=True)
class Ajuste:
    """Reta ln N = a − λ·t ajustada aos pontos de uma trajetória."""

    lam: float
    sigma_lam: float
    intercepto: float
    r2: float
    pontos: int

    @property
    def meia_vida(self) -> float:
        return LN2 / self.lam if self.lam > 0 else math.inf

    @property
    def sigma_meia_vida(self) -> float:
        return LN2 * self.sigma_lam / self.lam**2 if self.lam > 0 else math.inf

    @property
    def n0(self) -> float:
        return math.exp(self.intercepto)

    def reta(self, t: np.ndarray) -> np.ndarray:
        return self.intercepto - self.lam * np.asarray(t, float)


def ajustar_exponencial(t, n) -> Ajuste | None:
    """Mínimos quadrados em ln N com peso N (a variância de ln N cai como 1/N).

    Pontos com N = 0 são descartados. Devolve None se sobrarem menos de 3 pontos.
    """
    t = np.asarray(t, float)
    n = np.asarray(n, float)
    validos = n > 0
    if validos.sum() < 3:
        return None
    x, y, w = t[validos], np.log(n[validos]), n[validos]
    soma_w = w.sum()
    xm = (w * x).sum() / soma_w
    ym = (w * y).sum() / soma_w
    sxx = (w * (x - xm) ** 2).sum()
    if sxx <= 0:
        return None
    sxy = (w * (x - xm) * (y - ym)).sum()
    inclinacao = sxy / sxx
    intercepto = ym - inclinacao * xm
    residuos = y - (intercepto + inclinacao * x)
    k = len(x)
    s2 = (w * residuos**2).sum() / (k - 2) if k > 2 else 0.0
    sigma = math.sqrt(s2 / sxx) if s2 > 0 else 0.0
    syy = (w * (y - ym) ** 2).sum()
    r2 = 1 - (w * residuos**2).sum() / syy if syy > 0 else 1.0
    return Ajuste(-inclinacao, sigma, intercepto, r2, k)


def ajustar_lote(t, matriz) -> np.ndarray:
    """Mesmo ajuste de ``ajustar_exponencial`` para cada linha da matriz (vetorizado).

    Devolve um vetor de λ; linhas sem pontos suficientes recebem NaN.
    """
    t = np.asarray(t, float)
    n = np.asarray(matriz, float)
    w = n
    y = np.log(np.where(n > 0, n, 1.0))
    soma_w = w.sum(axis=1)
    contagem = (n > 0).sum(axis=1)
    with np.errstate(invalid="ignore", divide="ignore"):
        xm = (w * t).sum(axis=1) / soma_w
        ym = (w * y).sum(axis=1) / soma_w
        dx = t[None, :] - xm[:, None]
        sxx = (w * dx**2).sum(axis=1)
        sxy = (w * dx * (y - ym[:, None])).sum(axis=1)
        lam = -sxy / sxx
    lam[(contagem < 3) | ~(sxx > 0)] = np.nan
    return lam


def pmf_binomial(n: int, q: float, k: np.ndarray) -> np.ndarray:
    """P(X = k) para X ~ Binomial(n, q), calculada em escala logarítmica."""
    k = np.asarray(k, dtype=np.int64)
    if q <= 0:
        return (k == 0).astype(float)
    if q >= 1:
        return (k == n).astype(float)
    lgamma = np.frompyfunc(math.lgamma, 1, 1)
    log_comb = (math.lgamma(n + 1) - lgamma(k + 1).astype(float) - lgamma(n - k + 1).astype(float))
    return np.exp(log_comb + k * math.log(q) + (n - k) * math.log1p(-q))


def pdf_normal(x: np.ndarray, media: float, desvio: float) -> np.ndarray:
    x = np.asarray(x, float)
    return np.exp(-0.5 * ((x - media) / desvio) ** 2) / (desvio * math.sqrt(2 * math.pi))
