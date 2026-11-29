"""Janela principal: cabeçalho com as abas, área de trabalho e barra de status."""
from __future__ import annotations

import importlib
import os
import sys
import tkinter as tk
import webbrowser
from pathlib import Path
from tkinter import filedialog

import customtkinter as ctk

from .. import NOME, REPOSITORIO, __autor__, __version__, recursos
from ..exportacao import relatorio
from ..graficos import estilo
from . import preferencias, tema
from .tema import cor, fonte
from .widgets import AbasTexto, botao, rotulo, segmentado

ABAS = [
    ("Simulação", "simulacao", "AbaSimulacao"),
    ("Monte Carlo", "monte_carlo", "AbaMonteCarlo"),
    ("Cadeias", "cadeias", "AbaCadeias"),
    ("Animação", "animacao", "AbaAnimacao"),
    ("Calculadora", "calculadora", "AbaCalculadora"),
    ("Teoria", "teoria", "AbaTeoria"),
]
TEMAS = {"Papel": "light", "Lousa": "dark"}


class App(ctk.CTk):
    def __init__(self):
        for arquivo in recursos.arquivos_fonte():
            ctk.FontManager.load_font(os.fspath(arquivo))
        self.prefs = preferencias.carregar()
        ctk.set_appearance_mode("dark" if self.prefs.get("tema") == "Lousa" else "light")
        super().__init__(fg_color=cor("bancada"))
        tema.ESCALA = ctk.ScalingTracker.get_window_scaling(self)
        tema.configurar_ttk(self)
        estilo.aplicar(tema.paleta())

        self.title(f"{NOME}, simulador de decaimento radioativo")
        self._icone()
        self._geometria()
        self.grid_columnconfigure(0, weight=1)
        self.grid_rowconfigure(1, weight=1)
        self._cabecalho()
        self.corpo = ctk.CTkFrame(self, fg_color=cor("bancada"), corner_radius=0)
        self.corpo.grid(row=1, column=0, sticky="nsew")
        self.corpo.grid_rowconfigure(0, weight=1)
        self.corpo.grid_columnconfigure(0, weight=1)
        self._rodape()

        self.abas: dict[str, ctk.CTkFrame] = {}
        self.aba_atual = None
        self.mostrar(ABAS[0][0])
        self._atalhos()
        self.after(200, self._primeira_execucao)

    # ------------------------------------------------------------ montagem
    def _icone(self) -> None:
        try:
            if sys.platform.startswith("win"):
                import ctypes

                ctypes.windll.shell32.SetCurrentProcessExplicitAppUserModelID("DecRad.Simulador")
                self.iconbitmap(os.fspath(recursos.caminho("icone.ico")))
            else:
                self._icone_png = tk.PhotoImage(file=os.fspath(recursos.caminho("icone.png")))
                self.iconphoto(True, self._icone_png)
        except Exception:
            pass

    def _geometria(self) -> None:
        largura = self.winfo_screenwidth() / tema.ESCALA
        altura = self.winfo_screenheight() / tema.ESCALA
        self.minsize(1080, 660)
        if largura < 1380 or altura < 880:
            self.geometry(f"{int(min(largura, 1320))}x{int(min(altura - 80, 840))}+0+0")
            try:
                self.state("zoomed") if sys.platform.startswith("win") else self.attributes("-zoomed", True)
            except tk.TclError:
                pass
        else:
            self.geometry(f"1320x840+{int((largura - 1320) / 2)}+{int((altura - 860) / 2)}")

    def _cabecalho(self) -> None:
        topo = ctk.CTkFrame(self, fg_color=cor("painel"), corner_radius=0, height=60)
        topo.grid(row=0, column=0, sticky="ew")
        topo.grid_propagate(False)
        topo.grid_columnconfigure(1, weight=1)
        topo.grid_rowconfigure(0, weight=1)
        rotulo(topo, NOME, 20, True).grid(row=0, column=0, padx=(24, 30), sticky="w")
        self.navegacao = AbasTexto(topo, [nome for nome, *_ in ABAS], self.mostrar, tamanho=14)
        self.navegacao.grid(row=0, column=1, sticky="w", pady=(10, 0))
        direita = ctk.CTkFrame(topo, fg_color="transparent")
        direita.grid(row=0, column=2, padx=(10, 20))
        self.seletor_tema = segmentado(direita, list(TEMAS), self._trocar_tema, width=150)
        self.seletor_tema.set("Lousa" if ctk.get_appearance_mode() == "Dark" else "Papel")
        self.seletor_tema.pack(side="left")
        botao(direita, "Gerar relatório PDF", self.gerar_relatorio).pack(side="left", padx=(12, 0))
        botao(direita, "Sobre", self.sobre, border_width=0, width=60).pack(side="left", padx=(6, 0))
        ctk.CTkFrame(self, height=1, corner_radius=0, fg_color=cor("linha")).grid(row=0, column=0, sticky="sew")

    def _rodape(self) -> None:
        base = ctk.CTkFrame(self, fg_color=cor("painel"), corner_radius=0, height=30)
        base.grid(row=2, column=0, sticky="ew")
        base.grid_propagate(False)
        base.grid_columnconfigure(0, weight=1)
        base.grid_rowconfigure(0, weight=1)
        self.mensagem = rotulo(base, "Pronto.", 12, suave=True)
        self.mensagem.grid(row=0, column=0, sticky="w", padx=24)
        rotulo(base, "Ctrl+Enter executa a aba atual    Ctrl+S salva a figura    F1 abre a teoria", 12,
               suave=True).grid(row=0, column=1, sticky="e", padx=24)

    def _atalhos(self) -> None:
        def ligar(sequencia, funcao):
            self.bind(sequencia, lambda _e: (funcao(), "break")[1])

        ligar("<Control-Return>", lambda: self.aba_atual.executar())
        ligar("<F5>", lambda: self.aba_atual.executar())
        ligar("<Control-s>", lambda: self.aba_atual.salvar_figura())
        ligar("<Control-e>", lambda: self.aba_atual.exportar_csv())
        ligar("<Control-p>", self.gerar_relatorio)
        ligar("<F1>", lambda: self.mostrar("Teoria"))
        for i, (nome, *_r) in enumerate(ABAS, start=1):
            ligar(f"<Control-Key-{i}>", lambda n=nome: self.mostrar(n))

    def _primeira_execucao(self) -> None:
        self.abas[ABAS[0][0]].executar()

    # ------------------------------------------------------------ navegação
    def criar_aba(self, nome: str):
        if nome not in self.abas:
            _, modulo, classe = next(a for a in ABAS if a[0] == nome)
            mod = importlib.import_module(f".abas.{modulo}", __package__)
            self.config(cursor="watch")
            self.update_idletasks()
            self.abas[nome] = getattr(mod, classe)(self.corpo, self)
            self.config(cursor="")
        return self.abas[nome]

    def mostrar(self, nome: str) -> None:
        aba = self.criar_aba(nome)
        if self.aba_atual is aba:
            return
        if self.aba_atual is not None:
            self.aba_atual.ao_sair()
            self.aba_atual.grid_remove()
        aba.grid(row=0, column=0, sticky="nsew")
        self.aba_atual = aba
        self.navegacao.selecionar(nome)
        aba.ao_entrar()

    # ------------------------------------------------------------ serviços para as abas
    def status(self, texto: str, tipo: str = "info") -> None:
        cores = {"erro": cor("erro"), "ok": cor("tinta"), "info": cor("tinta2")}
        self.mensagem.configure(text=texto, text_color=cores.get(tipo, cor("tinta2")))

    def pasta(self) -> str:
        pasta = self.prefs.get("pasta")
        return pasta if pasta and Path(pasta).is_dir() else str(Path.home())

    def lembrar_pasta(self, caminho: str) -> None:
        self.prefs["pasta"] = str(Path(caminho).parent)
        preferencias.salvar(self.prefs)

    # ------------------------------------------------------------ ações globais
    def _trocar_tema(self, nome: str) -> None:
        ctk.set_appearance_mode(TEMAS[nome])
        tema.configurar_ttk(self)
        estilo.aplicar(tema.paleta())
        for aba in self.abas.values():
            aba.tema_mudou()
        self.prefs["tema"] = nome
        preferencias.salvar(self.prefs)

    def gerar_relatorio(self) -> None:
        secoes = []
        for nome, *_r in ABAS:
            if nome in self.abas:
                secao = self.abas[nome].secao_relatorio()
                if secao is not None:
                    secoes.append(secao)
        if not secoes:
            self.status("Execute pelo menos uma simulação antes de gerar o relatório.", "erro")
            return
        caminho = filedialog.asksaveasfilename(
            parent=self, title="Gerar relatório PDF", defaultextension=".pdf", initialdir=self.pasta(),
            initialfile="relatorio-decrad.pdf", filetypes=[("Documento PDF", "*.pdf")])
        if not caminho:
            return
        self.lembrar_pasta(caminho)
        self.status("Gerando o relatório...", "info")
        self.update_idletasks()
        paginas = relatorio.gerar(caminho, secoes)
        estilo.aplicar(tema.paleta())
        self.status(f"Relatório com {paginas} páginas salvo em {caminho}", "ok")
        if sys.platform.startswith("win"):
            try:
                os.startfile(caminho)
            except OSError:
                pass

    def sobre(self) -> None:
        janela = ctk.CTkToplevel(self, fg_color=cor("painel"))
        janela.title(f"Sobre o {NOME}")
        janela.geometry("520x470")
        janela.resizable(False, False)
        janela.transient(self)
        janela.after(250, lambda: (janela.grab_set(), janela.focus_force()))
        if sys.platform.startswith("win"):
            janela.after(220, lambda: janela.iconbitmap(os.fspath(recursos.caminho("icone.ico"))))
        corpo = ctk.CTkFrame(janela, fg_color="transparent")
        corpo.pack(fill="both", expand=True, padx=30, pady=26)
        rotulo(corpo, NOME, 24, True).pack(fill="x")
        rotulo(corpo, f"Versão {__version__}", 12.5, suave=True).pack(fill="x", pady=(2, 14))
        texto = ("Simulador de decaimento radioativo feito como trabalho de Ciência da Computação. "
                 "Compara o sorteio estocástico com a solução analítica e com métodos numéricos, "
                 "analisa as flutuações estatísticas e simula cadeias de decaimento.")
        rotulo(corpo, texto, 13, largura=450).pack(fill="x")
        linhas = [
            ("Autor", __autor__),
            ("Tecnologias", "Python, NumPy, Matplotlib e CustomTkinter"),
            ("Tipografia", "B612 (Airbus, Intactile, ENAC) e STIX, licença SIL OFL"),
            ("Licença", "MIT"),
        ]
        grade = ctk.CTkFrame(corpo, fg_color="transparent")
        grade.pack(fill="x", pady=(18, 0))
        for i, (chave, valor) in enumerate(linhas):
            rotulo(grade, chave, 12.5, suave=True).grid(row=i, column=0, sticky="nw", pady=3)
            rotulo(grade, valor, 12.5, largura=330).grid(row=i, column=1, sticky="nw", padx=(14, 0), pady=3)
        rotulo(corpo, "Atalhos: Ctrl+1 a Ctrl+6 trocam de aba, Ctrl+Enter executa, Ctrl+S salva a figura, "
                      "Ctrl+E exporta os dados e Ctrl+P gera o relatório.", 12, suave=True,
               largura=450).pack(fill="x", pady=(16, 0))
        acoes = ctk.CTkFrame(corpo, fg_color="transparent")
        acoes.pack(fill="x", side="bottom")
        botao(acoes, "Abrir o repositório", lambda: webbrowser.open(REPOSITORIO)).pack(side="left")
        botao(acoes, "Fechar", janela.destroy, primario=True, width=110).pack(side="right")


def main() -> None:
    app = App()
    try:
        import pyi_splash  # disponível só no executável

        pyi_splash.close()
    except ImportError:
        pass
    app.mainloop()
