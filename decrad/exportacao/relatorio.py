"""Relatório em PDF: folha A4, margens e legendas no padrão ABNT, figuras vetoriais."""
from __future__ import annotations

import io
import textwrap
from dataclasses import dataclass, field
from datetime import datetime
from typing import Callable

import matplotlib as mpl
import matplotlib.image as mpimg
from matplotlib.backends.backend_pdf import PdfPages
from matplotlib.figure import Figure
from matplotlib.lines import Line2D

from .. import NOME, __version__
from ..graficos.estilo import FAMILIA, FAMILIA_MONO, FAMILIA_TEXTO, PAPEL, rc

LARGURA, ALTURA = 21.0, 29.7          # cm
ESQ, DIR, TOPO, BASE = 3.0, 2.0, 3.0, 2.0
UTIL = LARGURA - ESQ - DIR
TITULO_TRABALHO = "Aplicação de Programação no Estudo do Decaimento Radioativo: uma abordagem visual"

MESES = ["janeiro", "fevereiro", "março", "abril", "maio", "junho", "julho", "agosto", "setembro",
         "outubro", "novembro", "dezembro"]


def data_extenso(momento: datetime | None = None) -> str:
    m = momento or datetime.now()
    return f"{m.day} de {MESES[m.month - 1]} de {m.year}, {m:%H:%M}"


@dataclass
class FiguraRelatorio:
    titulo: str
    fonte: str
    desenhar: Callable          # (figure_ou_subfigure, paleta) -> eixos
    altura: float = 9.5         # cm


@dataclass
class TabelaRelatorio:
    titulo: str
    fonte: str
    colunas: list[str]
    linhas: list[list[str]]


@dataclass
class Secao:
    titulo: str
    texto: list[str] = field(default_factory=list)
    parametros: list[tuple[str, str]] = field(default_factory=list)
    resultados: list[tuple[str, str]] = field(default_factory=list)
    figuras: list[FiguraRelatorio] = field(default_factory=list)
    tabelas: list[TabelaRelatorio] = field(default_factory=list)


def _cm(pt: float) -> float:
    return pt / 72 * 2.54


class _Paginador:
    def __init__(self, pdf: PdfPages):
        self.pdf = pdf
        self.p = PAPEL
        self.fig: Figure | None = None
        self.pagina = 0
        self.y = TOPO
        self.n_figura = 0
        self.n_tabela = 0

    # coordenadas em cm a partir do canto superior esquerdo
    @staticmethod
    def fx(x: float) -> float:
        return x / LARGURA

    @staticmethod
    def fy(y: float) -> float:
        return 1 - y / ALTURA

    def nova_pagina(self, numerar: bool = True) -> None:
        self.fechar()
        self.pagina += 1
        self.fig = Figure(figsize=(LARGURA / 2.54, ALTURA / 2.54))
        self.fig.patch.set_facecolor("white")
        self.fig.subplotpars.update(left=0.13, right=0.97, bottom=0.14, top=0.96)
        self.y = TOPO
        if numerar:
            self.fig.text(self.fx(LARGURA - DIR), self.fy(2.0), str(self.pagina), ha="right", va="top",
                          fontsize=10, family=FAMILIA, color=self.p["tinta2"])

    def fechar(self) -> None:
        if self.fig is not None:
            self.pdf.savefig(self.fig)
            self.fig = None

    def caber(self, altura: float) -> None:
        if self.fig is None or self.y + altura > ALTURA - BASE:
            self.nova_pagina()

    def texto(self, conteudo: str, tamanho: float = 11.5, familia: str = FAMILIA_TEXTO, negrito: bool = False,
              cor: str | None = None, recuo: float = 0.0, entrelinha: float = 1.5, depois: float = 0.25) -> None:
        caracteres = int((UTIL - recuo) / _cm(tamanho * 0.47))
        altura = _cm(tamanho * entrelinha)
        for linha in textwrap.wrap(conteudo, caracteres) or [""]:
            self.caber(altura)
            self.fig.text(self.fx(ESQ + recuo), self.fy(self.y + altura * 0.78), linha, fontsize=tamanho,
                          family=[familia, FAMILIA, "DejaVu Sans"], fontweight="bold" if negrito else "normal",
                          color=cor or self.p["tinta"])
            self.y += altura
        self.y += depois

    def titulo_secao(self, numero: int, titulo: str) -> None:
        self.caber(2.0)
        self.y += 0.4
        self.texto(f"{numero} {titulo}", 13, FAMILIA, negrito=True, depois=0.35)

    def _regua(self, y: float, espessura: float = 0.8) -> None:
        self.fig.add_artist(Line2D([self.fx(ESQ), self.fx(LARGURA - DIR)], [self.fy(y), self.fy(y)],
                                   color=self.p["tinta"], linewidth=espessura))

    def tabela(self, titulo: str, colunas: list[str], linhas: list[list[str]], fonte: str,
               alinhamentos: list[str] | None = None) -> None:
        """Tabela aberta nas laterais, com fios só acima e abaixo do cabeçalho e no fim (IBGE/ABNT)."""
        alt = 0.52
        alinhamentos = alinhamentos or ["right"] * len(colunas)
        restantes = list(linhas)
        primeira = True
        while restantes or primeira:
            espaco_livre = ALTURA - BASE - self.y - 2.4
            if espaco_livre < alt * 4:
                self.nova_pagina()
                espaco_livre = ALTURA - BASE - self.y - 2.4
            cabem = max(1, int(espaco_livre / alt) - 1)
            bloco, restantes = restantes[:cabem], restantes[cabem:]
            if primeira:
                self.n_tabela += 1
            rotulo = f"Tabela {self.n_tabela} – {titulo}" + ("" if primeira else " (continuação)")
            self.texto(rotulo, 10, FAMILIA, depois=0.1)
            largura_col = UTIL / len(colunas)
            self._regua(self.y)
            y = self.y + alt * 0.72
            for j, c in enumerate(colunas):
                self._celula(j, largura_col, y, c, alinhamentos[j], negrito=True)
            self.y += alt
            self._regua(self.y, 0.5)
            for linha in bloco:
                y = self.y + alt * 0.72
                for j, valor in enumerate(linha):
                    self._celula(j, largura_col, y, valor, alinhamentos[j], mono=True)
                self.y += alt
            self._regua(self.y)
            self.y += 0.15
            if not restantes:
                self.texto(f"Fonte: {fonte}", 9, FAMILIA, cor=self.p["tinta2"], depois=0.5)
            primeira = False

    def _celula(self, j, largura_col, y, valor, alinhamento, negrito=False, mono=False):
        if alinhamento == "left":
            x, ha = ESQ + j * largura_col + 0.1, "left"
        else:
            x, ha = ESQ + (j + 1) * largura_col - 0.1, "right"
        self.fig.text(self.fx(x), self.fy(y), str(valor), ha=ha, fontsize=8.5 if mono else 9,
                      family=FAMILIA_MONO if mono else FAMILIA, fontweight="bold" if negrito else "normal",
                      color=self.p["tinta"])

    def figura(self, f: FiguraRelatorio) -> None:
        self.caber(f.altura + 1.7)
        self.n_figura += 1
        self.texto(f"Figura {self.n_figura} – {f.titulo}", 10, FAMILIA, depois=0.1)
        # a figura é desenhada à parte (com layout automático) e colocada na página em 300 dpi
        with mpl.rc_context(rc(self.p)):
            separada = Figure(figsize=(UTIL / 2.54, f.altura / 2.54), dpi=300, layout="constrained")
            separada.set_facecolor(self.p["papel"])
            f.desenhar(separada, self.p)
            buffer = io.BytesIO()
            separada.savefig(buffer, format="png", dpi=300, facecolor=self.p["papel"])
        buffer.seek(0)
        imagem = mpimg.imread(buffer)
        eixo = self.fig.add_axes([self.fx(ESQ), self.fy(self.y + f.altura), UTIL / LARGURA, f.altura / ALTURA])
        eixo.imshow(imagem, interpolation="lanczos")
        eixo.axis("off")
        self.y += f.altura + 0.15
        self.texto(f"Fonte: {f.fonte}", 9, FAMILIA, cor=self.p["tinta2"], depois=0.6)


def gerar(caminho: str, secoes: list[Secao], momento: datetime | None = None) -> int:
    """Grava o relatório e devolve o número de páginas."""
    momento = momento or datetime.now()
    with mpl.rc_context(rc(PAPEL)), PdfPages(caminho, metadata={
        "Title": "Relatório de simulação do DecRad", "Creator": f"{NOME} {__version__}",
        "Subject": TITULO_TRABALHO,
    }) as pdf:
        pag = _Paginador(pdf)
        _capa(pag, secoes, momento)
        for i, secao in enumerate(secoes, start=1):
            if i == 1:
                pag.nova_pagina()
            pag.titulo_secao(i, secao.titulo)
            for paragrafo in secao.texto:
                pag.texto(paragrafo)
            if secao.parametros:
                pag.tabela("Parâmetros usados", ["Parâmetro", "Valor"], [list(x) for x in secao.parametros],
                           f"configuração escolhida no {NOME}.", ["left", "right"])
            if secao.resultados:
                pag.tabela("Resultados obtidos", ["Grandeza", "Valor"], [list(x) for x in secao.resultados],
                           f"calculado pelo {NOME}.", ["left", "right"])
            for figura in secao.figuras:
                pag.figura(figura)
            for tabela in secao.tabelas:
                pag.tabela(tabela.titulo, tabela.colunas, tabela.linhas, tabela.fonte)
        pag.fechar()
        return pag.pagina


def _capa(pag: _Paginador, secoes: list[Secao], momento: datetime) -> None:
    pag.nova_pagina(numerar=False)
    fig, p = pag.fig, pag.p
    fig.text(0.5, 0.80, NOME, ha="center", fontsize=30, family=FAMILIA, fontweight="bold", color=p["tinta"])
    fig.text(0.5, 0.765, "Relatório de simulação", ha="center", fontsize=15, family=FAMILIA, color=p["tinta2"])
    for i, linha in enumerate(textwrap.wrap(TITULO_TRABALHO, 52)):
        fig.text(0.5, 0.64 - i * 0.025, linha, ha="center", fontsize=14, family=FAMILIA_TEXTO,
                 style="italic", color=p["tinta"])
    fig.text(0.5, 0.50, "Conteúdo", ha="center", fontsize=11, family=FAMILIA, fontweight="bold", color=p["tinta"])
    for i, secao in enumerate(secoes, start=1):
        fig.text(0.5, 0.475 - i * 0.022, f"{i} {secao.titulo}", ha="center", fontsize=11, family=FAMILIA_TEXTO,
                 color=p["tinta"])
    fig.text(0.5, 0.12, f"Gerado em {data_extenso(momento)}", ha="center", fontsize=10, family=FAMILIA,
             color=p["tinta2"])
    fig.text(0.5, 0.10, f"{NOME} {__version__}", ha="center", fontsize=10, family=FAMILIA, color=p["tinta2"])
