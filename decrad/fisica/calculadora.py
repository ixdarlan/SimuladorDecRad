"""Cálculos diretos com a lei do decaimento, com o desenvolvimento passo a passo."""
from __future__ import annotations

import math
from dataclasses import dataclass, field

import numpy as np

from .. import formatacao as fmt
from .isotopos import Isotopo
from .unidades import NOMES, SEGUNDOS

LN2 = math.log(2)
AVOGADRO = 6.02214076e23   # mol⁻¹ (valor exato no SI desde 2019)
CURIE = 3.7e10             # Bq


@dataclass
class Calculo:
    titulo: str
    resultado: str                                  # texto principal, já formatado
    desenvolvimento: list[str]
    extras: list[tuple[str, str]] = field(default_factory=list)
    # dados para o gráfico: curva e ponto destacado
    eixo_x: str = ""
    eixo_y: str = ""
    curva_x: np.ndarray | None = None
    curva_y: np.ndarray | None = None
    ponto: tuple[float, float] | None = None
    rotulo_ponto: str = ""
    valor: float = math.nan
    incerteza: float | None = None


def _curva_fracao(meia_vida: float, ate: float) -> tuple[np.ndarray, np.ndarray]:
    x = np.linspace(0, ate, 400)
    return x, 100 * np.exp(-LN2 / meia_vida * x)


def idade(fracao_pct: float, incerteza_pct: float, meia_vida: float, unidade: str,
          incerteza_meia_vida: float = 0.0) -> Calculo:
    """Datação: tempo decorrido a partir da fração restante N/N₀."""
    if not (0 < fracao_pct < 100):
        raise ValueError("A fração restante precisa estar entre 0 e 100 %.")
    if incerteza_pct < 0 or incerteza_meia_vida < 0:
        raise ValueError("As incertezas não podem ser negativas.")
    if meia_vida <= 0:
        raise ValueError("A meia-vida precisa ser maior que zero.")
    nome = NOMES[unidade]
    f = fracao_pct / 100
    sf = incerteza_pct / 100
    lam = LN2 / meia_vida
    t = -math.log(f) / lam
    # propagação de incertezas: ∂t/∂f = −1/(λf) e ∂t/∂t½ = t/t½
    st = math.hypot(sf / (lam * f), t * incerteza_meia_vida / meia_vida)
    passos = [
        f"Constante de decaimento: λ = ln 2 / t½ = 0,6931 / {fmt.auto(meia_vida)} {nome} "
        f"= {fmt.auto(lam)} {unidade}⁻¹",
        "Da lei N = N₀·e^(−λt), isolando o tempo: t = −ln(N/N₀) / λ",
        f"t = −ln({fmt.num(f, 4)}) / {fmt.auto(lam)} = {fmt.auto(t)} {nome}",
        f"Meias-vidas decorridas: t / t½ = {fmt.num(t / meia_vida, 3)}",
    ]
    if st > 0:
        passos.append("Incerteza propagada: σt = √[(σf / λf)² + (t·σt½ / t½)²] "
                      f"= {fmt.auto(st)} {nome}")
    resultado = fmt.com_incerteza(t, st, nome) if st > 0 else f"{fmt.auto(t)} {nome}"
    x, y = _curva_fracao(meia_vida, max(1.6 * t, 3 * meia_vida))
    return Calculo("Idade da amostra", resultado, passos,
                   [("Constante λ", f"{fmt.auto(lam)} {unidade}⁻¹"),
                    ("Meias-vidas decorridas", fmt.num(t / meia_vida, 3))],
                   f"Tempo ({nome})", "Fração restante (%)", x, y, (t, fracao_pct),
                   f"{fmt.auto(t)} {nome}", t, st or None)


def restante(quantidade: float, tempo: float, unidade_tempo: str,
             meia_vida: float, unidade_meia_vida: str) -> Calculo:
    if quantidade <= 0:
        raise ValueError("A quantidade inicial precisa ser maior que zero.")
    if tempo < 0:
        raise ValueError("O tempo decorrido não pode ser negativo.")
    if meia_vida <= 0:
        raise ValueError("A meia-vida precisa ser maior que zero.")
    t_mv = tempo * SEGUNDOS[unidade_tempo] / SEGUNDOS[unidade_meia_vida]
    nome = NOMES[unidade_meia_vida]
    razao = t_mv / meia_vida
    n = quantidade * 2 ** (-razao)
    passos = [
        f"Tempo na unidade da meia-vida: t = {fmt.auto(t_mv)} {nome}",
        f"Meias-vidas decorridas: t / t½ = {fmt.auto(t_mv)} / {fmt.auto(meia_vida)} = {fmt.num(razao, 4)}",
        "Lei do decaimento escrita com a meia-vida: N = N₀ · 2^(−t/t½)",
        f"N = {fmt.auto(quantidade)} × 2^(−{fmt.num(razao, 4)}) = {fmt.auto(n)}",
    ]
    x, y = _curva_fracao(meia_vida, max(1.6 * t_mv, 3 * meia_vida))
    return Calculo("Quantidade restante", fmt.auto(n), passos,
                   [("Fração restante", fmt.pct(n / quantidade, 2)),
                    ("Já decaiu", fmt.auto(quantidade - n)),
                    ("Meias-vidas decorridas", fmt.num(razao, 3))],
                   f"Tempo ({nome})", "Fração restante (%)", x, y, (t_mv, 100 * n / quantidade),
                   fmt.pct(n / quantidade, 1), n)


def meia_vida(n0: float, n: float, tempo: float, unidade: str) -> Calculo:
    if n0 <= 0 or n <= 0:
        raise ValueError("As quantidades precisam ser maiores que zero.")
    if n >= n0:
        raise ValueError("A quantidade final precisa ser menor que a inicial.")
    if tempo <= 0:
        raise ValueError("O tempo decorrido precisa ser maior que zero.")
    nome = NOMES[unidade]
    lam = math.log(n0 / n) / tempo
    t12 = LN2 / lam
    passos = [
        "Da lei N = N₀·e^(−λt): λ = ln(N₀/N) / t",
        f"λ = ln({fmt.auto(n0)} / {fmt.auto(n)}) / {fmt.auto(tempo)} = {fmt.auto(lam)} {unidade}⁻¹",
        f"Meia-vida: t½ = ln 2 / λ = 0,6931 / {fmt.auto(lam)} = {fmt.auto(t12)} {nome}",
        f"Vida média: τ = 1/λ = {fmt.auto(1 / lam)} {nome}",
    ]
    x, y = _curva_fracao(t12, max(1.6 * tempo, 3 * t12))
    return Calculo("Meia-vida", f"{fmt.auto(t12)} {nome}", passos,
                   [("Constante λ", f"{fmt.auto(lam)} {unidade}⁻¹"),
                    ("Vida média τ", f"{fmt.auto(1 / lam)} {nome}")],
                   f"Tempo ({nome})", "Fração restante (%)", x, y, (tempo, 100 * n / n0),
                   f"{fmt.auto(tempo)} {nome}", t12)


def atividade(massa_g: float, iso: Isotopo) -> Calculo:
    """Atividade de uma massa pura do isótopo. Massa molar aproximada pelo número de massa."""
    if massa_g <= 0:
        raise ValueError("A massa precisa ser maior que zero.")
    n = massa_g * AVOGADRO / iso.massa
    lam_s = LN2 / iso.meia_vida_s
    a_bq = lam_s * n
    nome = NOMES[iso.unidade]
    passos = [
        f"Número de núcleos: N = m·Nₐ / M = {fmt.auto(massa_g)} g × 6,022 × 10²³ mol⁻¹ / {iso.massa} g/mol "
        f"= {fmt.auto(n)}",
        f"Meia-vida em segundos: t½ = {fmt.auto(iso.meia_vida)} {nome} = {fmt.auto(iso.meia_vida_s)} s",
        f"Constante de decaimento: λ = ln 2 / t½ = {fmt.auto(lam_s)} s⁻¹",
        f"Atividade: A = λ·N = {fmt.auto(a_bq)} Bq",
        f"Em curies (1 Ci = 3,7 × 10¹⁰ Bq): A = {fmt.auto(a_bq / CURIE)} Ci",
    ]
    lam_u = LN2 / iso.meia_vida
    x = np.linspace(0, 5 * iso.meia_vida, 400)
    y = a_bq * np.exp(-lam_u * x)
    return Calculo("Atividade de uma massa", f"{fmt.auto(a_bq)} Bq", passos,
                   [("Em curies", f"{fmt.auto(a_bq / CURIE)} Ci"),
                    ("Núcleos na amostra", fmt.auto(n)),
                    ("Atividade específica", f"{fmt.auto(a_bq / massa_g)} Bq/g")],
                   f"Tempo ({nome})", "Atividade (Bq)", x, y, (iso.meia_vida, a_bq / 2),
                   "metade da atividade", a_bq)
