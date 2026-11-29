"""Componentes reutilizáveis da interface."""
from __future__ import annotations

import tkinter as tk
from tkinter import ttk
from typing import Callable

import customtkinter as ctk
from matplotlib.backends.backend_tkagg import FigureCanvasTkAgg
from matplotlib.figure import Figure

from .. import formatacao as fmt
from ..fisica.isotopos import ISOTOPOS, MODOS, NOMES_MODOS, TODOS, Isotopo, por_rotulo
from ..fisica.unidades import NOMES, ORDEM, POR_NOME
from ..graficos import estilo
from ..graficos.figuras import texto_meia_vida
from .tema import FAMILIA_MONO, cor, fonte, fonte_tk, paleta, px

LARGURA_COLUNA = 262


# ------------------------------------------------------------------ texto e botões

def rotulo(master, texto: str, tamanho: float = 13, negrito: bool = False, suave: bool = False,
           largura: int | None = None, **kwargs) -> ctk.CTkLabel:
    opcoes = dict(text=texto, font=fonte(tamanho, negrito), anchor="w", justify="left",
                  text_color=cor("tinta2") if suave else cor("tinta"))
    if largura:
        opcoes["wraplength"] = largura
    opcoes.update(kwargs)
    return ctk.CTkLabel(master, **opcoes)


def botao(master, texto: str, comando: Callable, primario: bool = False, **kwargs) -> ctk.CTkButton:
    if primario:
        estilo_botao = dict(fg_color=cor("acao"), hover_color=cor("acao_hover"), text_color=cor("acao_texto"),
                            font=fonte(13, True), height=38)
    else:
        estilo_botao = dict(fg_color="transparent", hover_color=cor("controle"), text_color=cor("tinta"),
                            border_width=1, border_color=cor("linha"), font=fonte(13), height=34)
    estilo_botao.update(corner_radius=6, command=comando)
    estilo_botao.update(kwargs)
    return ctk.CTkButton(master, text=texto, **estilo_botao)


def menu(master, valores: list[str], comando: Callable | None = None, largura: int = LARGURA_COLUNA,
         **kwargs) -> ctk.CTkOptionMenu:
    return ctk.CTkOptionMenu(
        master, values=valores, command=comando, width=largura, height=34, corner_radius=6,
        fg_color=cor("controle"), button_color=cor("controle"), button_hover_color=cor("linha"),
        text_color=cor("tinta"), font=fonte(13), dropdown_font=fonte(13),
        dropdown_fg_color=cor("papel"), dropdown_hover_color=cor("controle"),
        dropdown_text_color=cor("tinta"), dynamic_resizing=False, **kwargs)


def segmentado(master, valores: list[str], comando: Callable | None = None, **kwargs) -> ctk.CTkSegmentedButton:
    return ctk.CTkSegmentedButton(
        master, values=valores, command=comando, height=32, corner_radius=6, font=fonte(12.5),
        fg_color=cor("controle"), selected_color=cor("papel"), selected_hover_color=cor("papel"),
        unselected_color=cor("controle"), unselected_hover_color=cor("linha"),
        text_color=cor("tinta"), border_width=3, **kwargs)


def caixa(master, texto: str, variavel: tk.BooleanVar, comando: Callable | None = None) -> ctk.CTkCheckBox:
    return ctk.CTkCheckBox(
        master, text=texto, variable=variavel, command=comando, font=fonte(13), text_color=cor("tinta"),
        checkbox_width=18, checkbox_height=18, corner_radius=4, border_width=2,
        border_color=cor("tinta2"), fg_color=cor("acao"), hover_color=cor("acao_hover"),
        checkmark_color=cor("acao_texto"))


def deslizante(master, de: float, ate: float, passos: int, comando: Callable) -> ctk.CTkSlider:
    return ctk.CTkSlider(master, from_=de, to=ate, number_of_steps=passos, command=comando,
                         width=LARGURA_COLUNA, height=18, fg_color=cor("controle"), progress_color=cor("tinta2"),
                         button_color=cor("acao"), button_hover_color=cor("acao_hover"))


class Grupo(ctk.CTkFrame):
    """Bloco do painel de controles: título curto e conteúdo."""

    def __init__(self, master, titulo: str, descricao: str | None = None):
        super().__init__(master, fg_color="transparent")
        rotulo(self, titulo, 14, True).pack(fill="x")
        if descricao:
            rotulo(self, descricao, 12, suave=True, largura=LARGURA_COLUNA).pack(fill="x", pady=(2, 0))
        self.corpo = ctk.CTkFrame(self, fg_color="transparent")
        self.corpo.pack(fill="x", pady=(8, 0))


class Campo(ctk.CTkFrame):
    """Rótulo, caixa de texto e, opcionalmente, menu de unidade de tempo."""

    def __init__(self, master, titulo: str, valor: str = "", unidade: str | None = None,
                 dica: str | None = None, ao_editar: Callable | None = None, ao_confirmar: Callable | None = None):
        super().__init__(master, fg_color="transparent")
        self.titulo = rotulo(self, titulo, 12.5, suave=True, largura=LARGURA_COLUNA)
        self.titulo.pack(fill="x")
        linha = ctk.CTkFrame(self, fg_color="transparent")
        linha.pack(fill="x", pady=(3, 0))
        self.entrada = ctk.CTkEntry(linha, height=34, corner_radius=6, border_width=1, font=fonte(13),
                                    fg_color=cor("campo"), border_color=cor("linha"), text_color=cor("tinta"))
        self.entrada.pack(side="left", fill="x", expand=True)
        self.entrada.insert(0, valor)
        self._unidade = None
        if unidade is not None:
            self._unidade = menu(linha, [NOMES[u] for u in ORDEM], largura=104)
            self._unidade.set(NOMES[unidade])
            self._unidade.pack(side="left", padx=(6, 0))
        self.dica = rotulo(self, dica or "", 11.5, suave=True, largura=LARGURA_COLUNA)
        if dica:
            self.dica.pack(fill="x", pady=(2, 0))
        if ao_editar:
            self.entrada.bind("<KeyRelease>", lambda _e: ao_editar(), add="+")
        if ao_confirmar:
            self.entrada.bind("<Return>", lambda _e: ao_confirmar(), add="+")

    @property
    def texto(self) -> str:
        return self.entrada.get()

    def definir(self, valor: str) -> None:
        self.entrada.delete(0, "end")
        self.entrada.insert(0, valor)

    def numero(self, nome: str, inteiro: bool = False, vazio_ok: bool = False):
        if vazio_ok and not self.texto.strip():
            self.marcar_erro(False)
            return None
        try:
            valor = fmt.ler_numero(self.texto, nome, inteiro)
        except ValueError:
            self.marcar_erro(True)
            raise
        self.marcar_erro(False)
        return valor

    def marcar_erro(self, erro: bool) -> None:
        self.entrada.configure(border_color=cor("erro") if erro else cor("linha"),
                               border_width=2 if erro else 1)

    @property
    def unidade(self) -> str:
        return POR_NOME[self._unidade.get()] if self._unidade else "a"

    def definir_unidade(self, chave: str) -> None:
        if self._unidade:
            self._unidade.set(NOMES[chave])

    def mudar_titulo(self, texto: str) -> None:
        self.titulo.configure(text=texto)

    def mudar_dica(self, texto: str) -> None:
        self.dica.configure(text=texto)
        if texto and not self.dica.winfo_ismapped():
            self.dica.pack(fill="x", pady=(2, 0))

    def mostrar_unidade(self, visivel: bool) -> None:
        if not self._unidade:
            return
        if visivel and not self._unidade.winfo_ismapped():
            self._unidade.pack(side="left", padx=(6, 0))
        elif not visivel:
            self._unidade.pack_forget()


class AbasTexto(ctk.CTkFrame):
    """Abas de texto com um traço sob a ativa (navegação principal e troca de gráfico)."""

    def __init__(self, master, opcoes: list[str], comando: Callable[[str], None], tamanho: float = 13.5):
        super().__init__(master, fg_color="transparent")
        self.comando = comando
        self.itens: dict[str, tuple[ctk.CTkButton, ctk.CTkFrame]] = {}
        for opcao in opcoes:
            caixa_item = ctk.CTkFrame(self, fg_color="transparent")
            caixa_item.pack(side="left", padx=(0, 4))
            b = ctk.CTkButton(caixa_item, text=opcao, command=lambda o=opcao: self.selecionar(o, avisar=True),
                              fg_color="transparent", hover_color=cor("controle"), text_color=cor("tinta2"),
                              font=fonte(tamanho), height=32, corner_radius=6, width=20)
            b.pack()
            traco = ctk.CTkFrame(caixa_item, width=1, height=3, corner_radius=0, fg_color="transparent")
            traco.pack(fill="x", padx=10)
            self.itens[opcao] = (b, traco)
        self.atual: str | None = None

    def selecionar(self, opcao: str, avisar: bool = False) -> None:
        for nome, (b, traco) in self.itens.items():
            ativo = nome == opcao
            b.configure(text_color=cor("tinta") if ativo else cor("tinta2"))
            traco.configure(fg_color=cor("dados") if ativo else "transparent")
        self.atual = opcao
        if avisar:
            self.comando(opcao)


class Resultados(ctk.CTkFrame):
    """Tabela de resultados: grandeza em cima, valor embaixo, como num relatório de laboratório."""

    def __init__(self, master, titulo: str = "Resultados"):
        super().__init__(master, fg_color="transparent")
        rotulo(self, titulo, 14, True).pack(fill="x")
        self.corpo = ctk.CTkFrame(self, fg_color="transparent")
        self.corpo.pack(fill="x", pady=(10, 0))
        self.vazio = rotulo(self.corpo, "Os valores aparecem aqui depois da primeira execução.", 12,
                            suave=True, largura=200)
        self.vazio.pack(fill="x")

    def definir(self, linhas: list[tuple[str, str]], destaque: str | None = None) -> None:
        for filho in self.corpo.winfo_children():
            filho.destroy()
        if destaque:
            rotulo(self.corpo, destaque, 21, True, largura=206).pack(fill="x", pady=(0, 12))
        for grandeza, valor in linhas:
            rotulo(self.corpo, grandeza, 12, suave=True, largura=206).pack(fill="x")
            rotulo(self.corpo, valor, 14, largura=206).pack(fill="x", pady=(0, 9))


# ------------------------------------------------------------------ célula da carta de nuclídeos

class CelulaNuclideo(tk.Canvas):
    def __init__(self, master, tamanho: int = 76):
        self.lado = px(tamanho)
        super().__init__(master, width=self.lado, height=self.lado, highlightthickness=0, bd=0)
        self.iso: Isotopo | None = None
        self.texto_personalizado = "?"
        self.desenhar()

    def definir(self, iso: Isotopo | None, meia_vida: str = "") -> None:
        self.iso = iso
        self.texto_personalizado = meia_vida or "?"
        self.desenhar()

    def desenhar(self) -> None:
        p = paleta()
        self.delete("all")
        self.configure(bg=p["painel"])
        l = self.lado
        if self.iso is None:
            self.create_rectangle(1, 1, l - 1, l - 1, outline=p["tinta2"], dash=(3, 3), width=1)
            self.create_text(l / 2, l * 0.38, text="X", fill=p["tinta2"], font=fonte_tk(19, True))
            self.create_text(l / 2, l * 0.66, text=self.texto_personalizado, fill=p["tinta2"], font=fonte_tk(10.5))
            self.create_text(l / 2, l * 0.84, text="personalizado", fill=p["tinta2"], font=fonte_tk(9.5))
            return
        fundo, texto = estilo.KARLSRUHE[self.iso.modo]
        self.create_rectangle(1, 1, l - 1, l - 1, fill=fundo, outline=p["tinta"], width=1)
        self.create_text(l / 2, l * 0.36, text=f"{self.iso.elemento} {self.iso.rotulo_massa}", fill=texto,
                         font=fonte_tk(17 if len(self.iso.elemento) < 2 else 15.5, True))
        self.create_text(l / 2, l * 0.64, text=texto_meia_vida(self.iso), fill=texto, font=fonte_tk(10.5))
        self.create_text(l / 2, l * 0.84, text=MODOS[self.iso.modo], fill=texto, font=fonte_tk(10.5))


class SeletorIsotopo(ctk.CTkFrame):
    """Menu de isótopos com a célula colorida pelo modo de decaimento."""

    PERSONALIZADO = "Personalizado"

    def __init__(self, master, ao_escolher: Callable[[Isotopo | None], None], padrao: str = "C-14",
                 permitir_personalizado: bool = True):
        super().__init__(master, fg_color="transparent")
        self.ao_escolher = ao_escolher
        valores = ([self.PERSONALIZADO] if permitir_personalizado else []) + [i.rotulo for i in ISOTOPOS.values()]
        self.menu = menu(self, valores, self._escolheu)
        self.menu.pack(fill="x")
        linha = ctk.CTkFrame(self, fg_color="transparent")
        linha.pack(fill="x", pady=(10, 0))
        self.celula = CelulaNuclideo(linha)
        self.celula.pack(side="left", anchor="n")
        texto = ctk.CTkFrame(linha, fg_color="transparent")
        texto.pack(side="left", fill="x", expand=True, padx=(12, 0))
        self.nome = rotulo(texto, "", 13, True, largura=LARGURA_COLUNA - 92)
        self.nome.pack(fill="x")
        self.detalhe = rotulo(texto, "", 12, suave=True, largura=LARGURA_COLUNA - 92)
        self.detalhe.pack(fill="x", pady=(2, 0))
        self.iso: Isotopo | None = None
        self.selecionar(ISOTOPOS.get(padrao))

    def _escolheu(self, valor: str) -> None:
        self.selecionar(por_rotulo(valor))
        self.ao_escolher(self.iso)

    def selecionar(self, iso: Isotopo | None, meia_vida_texto: str = "") -> None:
        self.iso = iso
        if iso is None:
            self.menu.set(self.PERSONALIZADO)
            self.celula.definir(None, meia_vida_texto)
            self.nome.configure(text="Isótopo personalizado")
            self.detalhe.configure(text="Defina a meia-vida, a constante λ ou a probabilidade por passo.")
            return
        self.menu.set(iso.rotulo)
        self.celula.definir(iso)
        produto = TODOS.get(iso.produto)
        destino = f"{produto.elemento}-{produto.rotulo_massa}" if produto else iso.produto
        self.nome.configure(text=iso.nome)
        self.detalhe.configure(text=f"{NOMES_MODOS[iso.modo].capitalize()}, gera {destino}. {iso.uso}.")

    def personalizar(self, meia_vida_texto: str = "") -> None:
        if self.iso is not None or meia_vida_texto != self.celula.texto_personalizado:
            self.selecionar(None, meia_vida_texto)

    def tema_mudou(self) -> None:
        self.celula.desenhar()


# ------------------------------------------------------------------ folha com figura

class TabelaDados(tk.Frame):
    LIMITE = 5000

    def __init__(self, master):
        super().__init__(master, bd=0, highlightthickness=0)
        self.arvore = ttk.Treeview(self, style="DecRad.Treeview", show="headings")
        barra = ctk.CTkScrollbar(self, command=self.arvore.yview, button_color=cor("linha"),
                                 button_hover_color=cor("tinta2"), fg_color="transparent")
        self.arvore.configure(yscrollcommand=barra.set)
        barra.pack(side="right", fill="y")
        self.arvore.pack(side="left", fill="both", expand=True)
        self.tema_mudou()

    def preencher(self, colunas: list[str], linhas: list[list[str]]) -> None:
        self.arvore.delete(*self.arvore.get_children())
        ids = [f"c{i}" for i in range(len(colunas))]
        self.arvore.configure(columns=ids)
        for i, titulo in zip(ids, colunas):
            self.arvore.heading(i, text=titulo, anchor="e")
            self.arvore.column(i, anchor="e", width=px(120), stretch=True)
        for linha in linhas[: self.LIMITE]:
            self.arvore.insert("", "end", values=linha)

    def tema_mudou(self) -> None:
        self.configure(bg=paleta()["papel"])


class Folha(ctk.CTkFrame):
    """Folha onde fica a figura: título acima, fonte abaixo (como pede a ABNT) e leitura do cursor."""

    def __init__(self, master, altura_figura: float = 4.6):
        super().__init__(master, fg_color=cor("papel"), corner_radius=4, border_width=1, border_color=cor("linha"))
        self.titulo = rotulo(self, "", 14, True)
        self.titulo.pack(side="top", fill="x", padx=22, pady=(16, 0))
        rodape = ctk.CTkFrame(self, fg_color="transparent")
        rodape.pack(side="bottom", fill="x", padx=22, pady=(2, 14))
        self.rodape = rodape
        self.area = tk.Frame(self, bd=0, highlightthickness=0, width=200, height=200)
        self.area.pack(side="top", fill="both", expand=True, padx=12, pady=(6, 0))
        self.fonte = rotulo(rodape, "", 12, suave=True)
        self.fonte.pack(side="left", fill="x", expand=True)
        self.cursor = rotulo(rodape, "", 12, suave=True, anchor="e")
        self.cursor.pack(side="right")

        self.fig = Figure(figsize=(4, 3), dpi=100, layout="constrained")
        self.canvas = FigureCanvasTkAgg(self.fig, master=self.area)
        self.widget_canvas = self.canvas.get_tk_widget()
        self.widget_canvas.configure(highlightthickness=0, bd=0, width=200, height=150)
        self.canvas.mpl_connect("motion_notify_event", self._mover)
        self.canvas.mpl_connect("figure_leave_event", lambda _e: self.cursor.configure(text=""))
        self.tabela = TabelaDados(self.area)
        self.aviso = rotulo(self.area, "", 13, suave=True, largura=460, anchor="center", justify="center")
        self.extra: tk.Text | None = None

        self.modo = None
        self.desenho: Callable | None = None
        self.eixos: list = []
        self.formato_cursor: Callable | None = None
        self.titulo_atual, self.fonte_atual = "", ""
        self.tema_mudou(redesenhar=False)

    def _mostrar(self, modo: str) -> None:
        if modo == self.modo:
            return
        for w in (self.widget_canvas, self.tabela, self.aviso):
            w.pack_forget()
        if modo == "figura":
            self.widget_canvas.pack(fill="both", expand=True)
        elif modo == "tabela":
            self.tabela.pack(fill="both", expand=True, pady=(4, 4))
        else:
            self.aviso.pack(expand=True)
        self.modo = modo

    def _cabecalho(self, titulo: str, fonte_texto: str) -> None:
        self.titulo_atual, self.fonte_atual = titulo, fonte_texto
        self.titulo.configure(text=titulo)
        self.fonte.configure(text=f"Fonte: {fonte_texto}" if fonte_texto else "")

    def figura(self, desenho: Callable, titulo: str, fonte_texto: str,
               formato_cursor: Callable | None = None) -> None:
        self._cabecalho(titulo, fonte_texto)
        self.desenho = desenho
        self.formato_cursor = formato_cursor
        self._mostrar("figura")
        self.redesenhar()

    def redesenhar(self) -> None:
        if self.desenho is None:
            return
        p = paleta()
        estilo.aplicar(p)
        self.fig.clear()
        self.fig.set_facecolor(p["papel"])
        self.eixos = self.desenho(self.fig, p) or []
        self.canvas.draw_idle()

    def desenhar_em(self, fig: Figure, p: dict) -> list:
        """Reaproveita o desenho atual em outra figura (exportação e relatório)."""
        return self.desenho(fig, p) if self.desenho else []

    def tabela_dados(self, colunas, linhas, titulo: str, fonte_texto: str) -> None:
        self._cabecalho(titulo, fonte_texto)
        self.tabela.preencher(colunas, linhas)
        self._mostrar("tabela")

    def mensagem(self, texto: str, titulo: str = "") -> None:
        self._cabecalho(titulo, "")
        self.aviso.configure(text=texto)
        self._mostrar("aviso")

    def salvar(self, caminho: str) -> None:
        self.fig.savefig(caminho, dpi=200, facecolor=self.fig.get_facecolor())

    def texto_extra(self, linhas: list[str] | None, altura: int = 7) -> None:
        """Bloco de texto abaixo da figura (usado no desenvolvimento da calculadora)."""
        if linhas is None:
            if self.extra:
                self.extra.pack_forget()
            return
        if self.extra is None:
            self.extra = tk.Text(self, height=altura, wrap="word", relief="flat", bd=0, highlightthickness=0,
                                 font=fonte_tk(13), padx=px(4), pady=px(6), spacing1=px(3), spacing3=px(3),
                                 cursor="arrow")
            self.extra.tag_configure("titulo", font=fonte_tk(13, True))
        self.extra.configure(state="normal")
        self.extra.delete("1.0", "end")
        self.extra.insert("end", "Desenvolvimento\n", "titulo")
        for i, linha in enumerate(linhas, start=1):
            self.extra.insert("end", f"{i}. {linha}\n")
        self.extra.configure(state="disabled")
        if not self.extra.winfo_ismapped():
            self.extra.pack(side="bottom", fill="x", padx=22, pady=(0, 4), before=self.rodape)
        self._cores_extra()

    def _cores_extra(self) -> None:
        if self.extra is not None:
            p = paleta()
            self.extra.configure(bg=p["papel"], fg=p["tinta"], selectbackground=p["selecao"])

    def _mover(self, evento) -> None:
        if evento.inaxes is None or evento.inaxes not in self.eixos or self.formato_cursor is None:
            self.cursor.configure(text="")
            return
        try:
            texto = self.formato_cursor(evento.xdata, evento.ydata, self.eixos.index(evento.inaxes))
        except Exception:
            texto = ""
        self.cursor.configure(text=texto or "")

    def tema_mudou(self, redesenhar: bool = True) -> None:
        p = paleta()
        for w in (self.area, self.widget_canvas):
            w.configure(bg=p["papel"])
        self.tabela.tema_mudou()
        self._cores_extra()
        if redesenhar and self.modo == "figura":
            self.redesenhar()
