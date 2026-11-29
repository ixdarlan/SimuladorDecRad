"""Paletas "Papel" e "Lousa" e a grade de papel milimetrado dos gráficos."""
from __future__ import annotations

import math

import matplotlib as mpl
from matplotlib import ticker

from .. import formatacao as fmt
from ..recursos import registrar_fontes_matplotlib

registrar_fontes_matplotlib()

FAMILIA = "B612"
FAMILIA_MONO = "B612 Mono"
FAMILIA_TEXTO = "STIXGeneral"

PAPEL = {
    "bancada": "#D9DEE3",
    "painel": "#F4F6F8",
    "papel": "#FFFFFF",
    "campo": "#FFFFFF",
    "tinta": "#1E2329",
    "tinta2": "#59616B",
    "linha": "#C5CCD3",
    "grade_menor": "#F9E1D1",
    "grade_maior": "#F0B793",
    "dados": "#1F3C99",      # caneta azul
    "teoria": "#30353C",     # grafite
    "metodo1": "#2E7D4F",    # caneta verde
    "metodo2": "#6B3FA0",    # caneta roxa
    "destaque": "#C0392B",   # caneta vermelha (marcações)
    "filho": "#C0392B",
    "final": "#30353C",
    "controle": "#E7EBEF",
    "acao": "#1E2329",
    "acao_hover": "#3A414A",
    "acao_texto": "#FFFFFF",
    "selecao": "#DCE4F7",
    "erro": "#B03A2E",
    "ok": "#2E7D4F",
}

LOUSA = {
    "bancada": "#121916",
    "painel": "#18211D",
    "papel": "#22312A",
    "campo": "#1C2A23",
    "tinta": "#EDEBE3",
    "tinta2": "#A7B0AA",
    "linha": "#34463C",
    "grade_menor": "#2A3B32",
    "grade_maior": "#3D5347",
    "dados": "#F2D480",      # giz amarelo
    "teoria": "#EDEBE3",     # giz branco
    "metodo1": "#A3DDB2",    # giz verde
    "metodo2": "#CDB8F2",    # giz lilás
    "destaque": "#F2A3B3",   # giz rosa (marcações)
    "filho": "#F2A3B3",
    "final": "#EDEBE3",
    "controle": "#243129",
    "acao": "#EDEBE3",
    "acao_hover": "#D3D1C8",
    "acao_texto": "#18211D",
    "selecao": "#34463C",
    "erro": "#F2A3B3",
    "ok": "#A3DDB2",
}

PALETAS = {"papel": PAPEL, "lousa": LOUSA}

# Convenção da Carta de Nuclídeos de Karlsruhe
KARLSRUHE = {
    "alfa": ("#F2D33E", "#1E2329"),
    "beta-": ("#5EA8DF", "#1E2329"),
    "beta+": ("#E3667A", "#1E2329"),
    "ti": ("#FFFFFF", "#1E2329"),
    "estavel": ("#1F2124", "#FFFFFF"),
}


def rc(p: dict) -> dict:
    return {
        "figure.facecolor": p["papel"],
        "axes.facecolor": p["papel"],
        "savefig.facecolor": p["papel"],
        "axes.edgecolor": p["tinta"],
        "axes.labelcolor": p["tinta"],
        "text.color": p["tinta"],
        "xtick.color": p["tinta"],
        "ytick.color": p["tinta"],
        "axes.spines.top": False,
        "axes.spines.right": False,
        "axes.linewidth": 1.0,
        "axes.titlesize": 10,
        "axes.labelsize": 9.5,
        "axes.labelpad": 6,
        "xtick.direction": "out",
        "ytick.direction": "out",
        "xtick.major.size": 4,
        "ytick.major.size": 4,
        "xtick.minor.size": 0,
        "ytick.minor.size": 0,
        "xtick.labelsize": 8.5,
        "ytick.labelsize": 8.5,
        "font.family": [FAMILIA, "DejaVu Sans"],
        "font.size": 9,
        "mathtext.fontset": "custom",
        "mathtext.rm": FAMILIA,
        "mathtext.it": f"{FAMILIA}:italic",
        "mathtext.bf": f"{FAMILIA}:bold",
        "mathtext.sf": FAMILIA,
        "mathtext.tt": FAMILIA_MONO,
        "mathtext.cal": FAMILIA,
        "mathtext.fallback": "stixsans",
        "legend.fontsize": 8.5,
        "legend.frameon": True,
        "legend.fancybox": False,
        "legend.framealpha": 0.94,
        "legend.facecolor": p["papel"],
        "legend.edgecolor": p["linha"],
        "legend.borderpad": 0.6,
        "lines.linewidth": 1.6,
        "lines.markersize": 3.6,
        "axes.unicode_minus": True,
        "pdf.fonttype": 42,
        "svg.fonttype": "none",
    }


def aplicar(p: dict) -> None:
    mpl.rcParams.update(rc(p))


class FormatadorBR(ticker.Formatter):
    """Rótulos dos eixos com vírgula decimal, ponto de milhar e multiplicador '× 10ⁿ'."""

    def __init__(self, limite_superior: int = 6, limite_inferior: int = -4):
        self.limites = (limite_inferior, limite_superior)
        self.expoente = 0
        self.casas = 0

    def set_locs(self, locs):
        super().set_locs(locs)
        valores = [float(v) for v in locs if math.isfinite(v)]
        nao_nulos = [abs(v) for v in valores if v != 0]
        if not nao_nulos:
            self.expoente, self.casas = 0, 0
            return
        ordem = math.floor(math.log10(max(nao_nulos)))
        self.expoente = ordem if (ordem >= self.limites[1] or ordem <= self.limites[0]) else 0
        escala = 10.0**self.expoente
        escalados = [v / escala for v in valores]
        for casas in range(0, 8):
            if all(abs(round(v, casas) - v) <= 1e-9 * max(1.0, abs(v)) for v in escalados):
                break
        self.casas = casas

    def __call__(self, x, pos=None):
        v = x / 10.0**self.expoente
        if abs(v) < 1e-12:
            v = 0.0
        return fmt.num(v, self.casas)

    def get_offset(self):
        if not self.expoente:
            return ""
        return "× 10" + fmt.sobrescrito(str(self.expoente))


def papel_milimetrado(ax, p: dict, logx: bool = False, logy: bool = False) -> None:
    """Grade de papel milimetrado (ou monolog, se o eixo y for logarítmico)."""
    ax.set_axisbelow(True)
    for eixo, log in ((ax.xaxis, logx), (ax.yaxis, logy)):
        if log:
            eixo.set_major_locator(ticker.LogLocator(base=10, numticks=12))
            eixo.set_minor_locator(ticker.LogLocator(base=10, subs=range(2, 10), numticks=12))
            eixo.set_minor_formatter(ticker.NullFormatter())
        else:
            eixo.set_major_locator(ticker.MaxNLocator(nbins=8, steps=[1, 2, 2.5, 5, 10]))
            eixo.set_minor_locator(ticker.AutoMinorLocator(5))
            eixo.set_major_formatter(FormatadorBR())
    ax.grid(True, which="minor", color=p["grade_menor"], linewidth=0.45)
    ax.grid(True, which="major", color=p["grade_maior"], linewidth=0.8)
    for lado in ("left", "bottom"):
        ax.spines[lado].set_color(p["tinta"])
    ax.tick_params(which="major", color=p["tinta"], labelcolor=p["tinta"])
    ax.yaxis.get_offset_text().set_color(p["tinta2"])
    ax.xaxis.get_offset_text().set_color(p["tinta2"])


def legenda(ax, **kwargs):
    leg = ax.legend(**kwargs)
    if leg:
        leg.get_frame().set_linewidth(0.8)
    return leg
