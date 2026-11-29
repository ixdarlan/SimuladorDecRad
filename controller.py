"""Exportação de resultados (CSV e PNG)."""
from __future__ import annotations

import csv
import os

import numpy as np
from matplotlib.figure import Figure

from simulator import Resultado, simular
import tema


def salvar_csv(resultado: Resultado, caminho: str) -> None:
    # utf-8-sig + ';' abre corretamente no Excel em português
    with open(caminho, "w", newline="", encoding="utf-8-sig") as f:
        w = csv.writer(f, delimiter=";")
        w.writerow(["Ano", "Núcleos restantes (simulado)", "Núcleos restantes (teórico)"])
        for t, n, teo in zip(resultado.anos, resultado.nucleos, resultado.teorico):
            w.writerow([t, n, f"{teo:.2f}".replace(".", ",")])


def desenhar(fig: Figure, resultados: list[Resultado], escala_log: bool = False) -> None:
    fig.clear()
    fig.patch.set_facecolor(tema.PAINEL)
    ax = fig.add_subplot(111)
    ax.set_facecolor(tema.PAINEL)
    cores = tema.SERIES
    for i, r in enumerate(resultados):
        cor = cores[i % len(cores)]
        rotulo = f"Simulado (p = {r.taxa:g})" if len(resultados) > 1 else "Simulado"
        ax.plot(r.anos, r.nucleos, color=cor, lw=2.2, marker="o" if len(r.anos) <= 40 else None,
                ms=4, label=rotulo, zorder=3)
        if len(resultados) == 1:
            ax.fill_between(r.anos, r.nucleos, color=cor, alpha=0.12, zorder=2)
            ax.plot(r.anos, r.teorico, color=tema.TEXTO_SUAVE, lw=1.5, ls="--",
                    label="Teórico  N₀·(1−p)ᵗ", zorder=2)
            t12 = r.meia_vida_teorica
            if t12 <= r.anos[-1]:
                ax.axvline(t12, color=tema.DESTAQUE, lw=1, ls=":", zorder=1)
                ax.axhline(r.qtd_inicial / 2, color=tema.DESTAQUE, lw=1, ls=":", zorder=1)
                ax.annotate(f"meia-vida ≈ {t12:.2f} anos", (t12, r.qtd_inicial / 2),
                            xytext=(8, 8), textcoords="offset points",
                            color=tema.DESTAQUE, fontsize=9)
    if escala_log:
        ax.set_yscale("symlog", linthresh=1)
    ax.set_title("Decaimento radioativo", color=tema.TEXTO, fontsize=13, loc="left", pad=12)
    ax.set_xlabel("Tempo (anos)", color=tema.TEXTO_SUAVE)
    ax.set_ylabel("Núcleos restantes", color=tema.TEXTO_SUAVE)
    ax.tick_params(colors=tema.TEXTO_SUAVE)
    for lado in ("top", "right"):
        ax.spines[lado].set_visible(False)
    for lado in ("left", "bottom"):
        ax.spines[lado].set_color(tema.BORDA)
    ax.grid(True, color=tema.BORDA, alpha=0.6, lw=0.6)
    if not escala_log:
        ax.yaxis.set_major_formatter(lambda v, _: f"{v:,.0f}".replace(",", "."))
    leg = ax.legend(frameon=False, labelcolor=tema.TEXTO)
    fig.tight_layout()


def salvar_png(resultados: list[Resultado], caminho: str, escala_log: bool = False) -> None:
    fig = Figure(figsize=(9, 5.5), dpi=150)
    desenhar(fig, resultados, escala_log)
    fig.savefig(caminho, facecolor=fig.get_facecolor())


def executar_lote(qtd_inicial: int, taxa_min: float, taxa_max: float, anos: int,
                  n: int, pasta: str) -> list[Resultado]:
    if not (0 < taxa_min < taxa_max < 1):
        raise ValueError("As taxas devem respeitar 0 < mínima < máxima < 1.")
    if not (2 <= n <= 50):
        raise ValueError("A quantidade de simulações deve estar entre 2 e 50.")
    resultados = []
    for i, taxa in enumerate(np.linspace(taxa_min, taxa_max, n), start=1):
        r = simular(qtd_inicial, float(taxa), anos)
        base = os.path.join(pasta, f"sim_{i:02d}_taxa_{taxa:.3f}")
        salvar_csv(r, base + ".csv")
        salvar_png([r], base + ".png")
        resultados.append(r)
    salvar_png(resultados, os.path.join(pasta, "comparativo.png"))
    return resultados
