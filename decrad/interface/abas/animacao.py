"""Aba Animação: cada círculo é um núcleo; a cada passo, cada um decai com probabilidade p."""
from __future__ import annotations

import math
import tkinter as tk

import numpy as np
from matplotlib.backends.backend_tkagg import FigureCanvasTkAgg
from matplotlib.figure import Figure

from ... import formatacao as fmt
from ...fisica.decaimento import novo_gerador
from ...graficos import estilo
from ..tema import paleta, px
from ..widgets import Grupo, botao, caixa, deslizante, rotulo, segmentado
from .base import PADX, Aba, fonte_padrao

QUANTIDADES = {"100": 100, "400": 400, "900": 900, "2.500": 2500}


class AbaAnimacao(Aba):
    nome = "Animação"
    vistas: list[str] = []
    arquivo_padrao = "animacao"

    def montar(self) -> None:
        c = self.esquerda
        g = Grupo(c, "Núcleos na tela")
        g.pack(fill="x", padx=PADX, pady=(18, 0))
        self.quantidade = segmentado(g.corpo, list(QUANTIDADES), lambda _v: self.reiniciar())
        self.quantidade.set("400")
        self.quantidade.pack(fill="x")

        g = Grupo(c, "Probabilidade de decair em cada passo")
        g.pack(**self.grupo_padx())
        self.rotulo_p = rotulo(g.corpo, "", 13)
        self.rotulo_p.pack(fill="x")
        self.p = deslizante(g.corpo, 0.01, 0.5, 49, self._p_mudou)
        self.p.set(0.1)
        self.p.pack(fill="x", pady=(6, 0))

        g = Grupo(c, "Velocidade")
        g.pack(**self.grupo_padx())
        self.rotulo_vel = rotulo(g.corpo, "", 13)
        self.rotulo_vel.pack(fill="x")
        self.velocidade = deslizante(g.corpo, 1, 30, 29, self._vel_mudou)
        self.velocidade.set(6)
        self.velocidade.pack(fill="x", pady=(6, 0))

        g = Grupo(c, "Aparência")
        g.pack(**self.grupo_padx())
        self.var_destaque = tk.BooleanVar(value=True)
        caixa(g.corpo, "Destacar o último passo", self.var_destaque, self._redesenhar_atomos).pack(anchor="w")

        self.botao_iniciar = botao(c, "Iniciar", self.alternar, primario=True)
        self.botao_iniciar.pack(fill="x", padx=PADX, pady=(24, 0))
        botao(c, "Avançar um passo", self.um_passo).pack(fill="x", padx=PADX, pady=(8, 0))
        botao(c, "Reiniciar", self.reiniciar).pack(fill="x", padx=PADX, pady=(8, 26))
        rotulo(c, "Cada círculo é um núcleo. Os cheios ainda não decaíram; os vazados já decaíram.",
               12, suave=True, largura=262).pack(fill="x", padx=PADX, pady=(0, 20))

        botao(self.acoes, "Salvar figura do gráfico", self.salvar_figura).pack(fill="x")
        botao(self.acoes, "Exportar dados (CSV)", self.exportar_csv).pack(fill="x", pady=(8, 0))

        # folha: átomos em cima, gráfico pequeno embaixo
        self.folha.titulo.configure(text="Núcleos decaindo um a um")
        self.tela = tk.Canvas(self.folha.area, highlightthickness=0, bd=0, height=px(300))
        self.tela.pack(fill="both", expand=True)
        self.tela.bind("<Configure>", lambda _e: self._agendar_layout())
        self.fig = Figure(figsize=(6, 2.0), dpi=100)
        self.fig.subplots_adjust(left=0.08, right=0.98, bottom=0.27, top=0.95)
        self.canvas_grafico = FigureCanvasTkAgg(self.fig, master=self.folha.area)
        self.canvas_grafico.get_tk_widget().configure(highlightthickness=0, bd=0, height=px(190))
        self.canvas_grafico.get_tk_widget().pack(fill="x")
        self.folha.desenho = lambda fig, p: self._desenhar_grafico(fig, p)

        self._job = None
        self._layout_job = None
        self.rodando = False
        self._p_mudou(0.1)
        self._vel_mudou(6)
        self.reiniciar()

    # ------------------------------------------------------------ estado
    def reiniciar(self) -> None:
        self.pausar()
        self.n = QUANTIDADES[self.quantidade.get()]
        self.rng, self.semente = novo_gerador(None)
        self.vivo = np.ones(self.n, dtype=bool)
        self.recem = np.zeros(self.n, dtype=bool)
        self.historico = [self.n]
        self.passo = 0
        self.metade = None
        self._layout()
        self._atualizar_grafico(completo=True)
        self._mostrar_resultados()
        self.folha.fonte.configure(text=f"Fonte: {fonte_padrao(self.semente)}")

    def _p_mudou(self, valor) -> None:
        self.rotulo_p.configure(text=f"p = {fmt.num(float(valor), 2)}")
        if getattr(self, "historico", None) and len(self.historico) > 1:
            self.reiniciar()
            self.app.status(f"Animação reiniciada com p = {fmt.num(float(valor), 2)}.", "info")
        elif getattr(self, "historico", None):
            self._atualizar_grafico(completo=True)
            self._mostrar_resultados()

    def _vel_mudou(self, valor) -> None:
        self.rotulo_vel.configure(text=f"{int(round(float(valor)))} passos por segundo")

    @property
    def prob(self) -> float:
        return round(float(self.p.get()), 2)

    # ------------------------------------------------------------ animação
    def alternar(self) -> None:
        if self.rodando:
            self.pausar()
        else:
            if not self.vivo.any():
                self.reiniciar()
            self.rodando = True
            self.botao_iniciar.configure(text="Pausar")
            self._tique()

    def pausar(self) -> None:
        self.rodando = False
        if self._job is not None:
            self.after_cancel(self._job)
            self._job = None
        if hasattr(self, "botao_iniciar"):
            self.botao_iniciar.configure(text="Iniciar" if getattr(self, "passo", 0) == 0 else "Continuar")

    def _tique(self) -> None:
        self._job = None
        if not self.rodando:
            return
        self.um_passo()
        if self.vivo.any():
            self._job = self.after(int(1000 / max(1, round(self.velocidade.get()))), self._tique)
        else:
            self.pausar()
            self.botao_iniciar.configure(text="Iniciar de novo")
            self.app.status(f"Todos os núcleos decaíram em {self.passo} passos.", "ok")

    def um_passo(self) -> None:
        if not self.vivo.any():
            return
        sorteio = self.rng.random(self.n) < self.prob
        self.recem = self.vivo & sorteio
        self.vivo &= ~sorteio
        self.passo += 1
        restantes = int(self.vivo.sum())
        self.historico.append(restantes)
        if self.metade is None and restantes <= self.n / 2:
            self.metade = self.passo
        self._redesenhar_atomos()
        self._atualizar_grafico()
        self._mostrar_resultados()

    # ------------------------------------------------------------ desenho dos núcleos
    def _agendar_layout(self) -> None:
        if self._layout_job is not None:
            self.after_cancel(self._layout_job)
        self._layout_job = self.after(80, self._layout)

    def _layout(self) -> None:
        self._layout_job = None
        largura = max(self.tela.winfo_width(), 100)
        altura = max(self.tela.winfo_height(), 100)
        colunas = max(1, math.ceil(math.sqrt(self.n * largura / altura)))
        linhas = math.ceil(self.n / colunas)
        celula = min(largura / colunas, altura / linhas)
        raio = celula * 0.34
        x0 = (largura - colunas * celula) / 2
        y0 = (altura - linhas * celula) / 2
        self.tela.delete("all")
        self.itens = []
        for i in range(self.n):
            linha, coluna = divmod(i, colunas)
            cx = x0 + (coluna + 0.5) * celula
            cy = y0 + (linha + 0.5) * celula
            self.itens.append(self.tela.create_oval(cx - raio, cy - raio, cx + raio, cy + raio, width=1))
        self._redesenhar_atomos()

    def _redesenhar_atomos(self) -> None:
        p = paleta()
        self.tela.configure(bg=p["papel"])
        destacar = self.var_destaque.get()
        for i, item in enumerate(getattr(self, "itens", [])):
            if self.vivo[i]:
                self.tela.itemconfigure(item, fill=p["dados"], outline=p["dados"])
            elif destacar and self.recem[i]:
                self.tela.itemconfigure(item, fill=p["destaque"], outline=p["destaque"])
            else:
                self.tela.itemconfigure(item, fill="", outline=p["linha"])

    # ------------------------------------------------------------ gráfico
    def _esperado(self, passos: np.ndarray) -> np.ndarray:
        return self.n * (1 - self.prob) ** passos

    def _desenhar_grafico(self, fig, p) -> list:
        fig.clear()
        fig.set_facecolor(p["papel"])
        ax = fig.add_subplot(111)
        self.ax = ax
        limite = max(len(self.historico) + 5, int(5 * math.log(2) / -math.log1p(-self.prob)) + 1)
        k = np.arange(limite + 1)
        ax.plot(k, self._esperado(k), color=p["teoria"], linewidth=1.4, linestyle=(0, (5, 3)), label="Esperado: N₀(1 − p)ᵏ")
        self.linha, = ax.plot(range(len(self.historico)), self.historico, color=p["dados"], linewidth=1.6,
                              marker="o", markersize=2.6, label="Contagem na tela")
        ax.set_xlim(0, limite)
        ax.set_ylim(0, self.n * 1.05)
        ax.set_xlabel("Passo")
        ax.set_ylabel("Restantes")
        estilo.papel_milimetrado(ax, p)
        estilo.legenda(ax, loc="upper right")
        return [ax]

    def _atualizar_grafico(self, completo: bool = False) -> None:
        p = paleta()
        if completo or not hasattr(self, "linha") or len(self.historico) > self.ax.get_xlim()[1]:
            estilo.aplicar(p)
            self._desenhar_grafico(self.fig, p)
        else:
            self.linha.set_data(range(len(self.historico)), self.historico)
        self.canvas_grafico.get_tk_widget().configure(bg=p["papel"])
        self.canvas_grafico.draw_idle()

    def _mostrar_resultados(self) -> None:
        esperado = math.log(2) / -math.log1p(-self.prob)
        ultimo = self.historico[-2] - self.historico[-1] if len(self.historico) > 1 else 0
        restantes = self.historico[-1]
        self.resultados.definir([
            ("Passo", fmt.inteiro(self.passo)),
            ("Núcleos restantes", f"{fmt.inteiro(restantes)} ({fmt.pct(restantes / self.n)})"),
            ("Decaíram no último passo", fmt.inteiro(ultimo)),
            ("Esperado neste passo", fmt.num(self.historico[-2] * self.prob, 1) if len(self.historico) > 1 else "—"),
            ("Meia-vida esperada", f"{fmt.num(esperado, 2)} passos"),
            ("Metade atingida no passo", fmt.inteiro(self.metade) if self.metade else "ainda não"),
        ])

    # ------------------------------------------------------------ integração com a janela
    def executar(self) -> None:
        self.alternar()

    def ao_sair(self) -> None:
        self.pausar()

    def salvar_figura(self) -> None:
        from tkinter import filedialog

        caminho = filedialog.asksaveasfilename(parent=self, title="Salvar gráfico", defaultextension=".png",
                                               initialdir=self.app.pasta(), initialfile="animacao.png",
                                               filetypes=[("Imagem PNG", "*.png"), ("Vetorial SVG", "*.svg")])
        if caminho:
            self.app.lembrar_pasta(caminho)
            self.fig.savefig(caminho, dpi=200, facecolor=self.fig.get_facecolor())
            self.app.status(f"Gráfico salvo em {caminho}", "ok")

    def dados_csv(self):
        if len(self.historico) < 2:
            return None
        linhas = [[k, n, float(self._esperado(np.array(k)))] for k, n in enumerate(self.historico)]
        return ["passo", "restantes", "esperado"], linhas, [("Núcleos", str(self.n)), ("p por passo", str(self.prob)),
                                                            ("Semente", str(self.semente))]

    def tema_mudou(self) -> None:
        self._redesenhar_atomos()
        self._atualizar_grafico(completo=True)
        self.folha.tema_mudou(redesenhar=False)
