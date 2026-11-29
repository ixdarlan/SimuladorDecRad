"""Estrutura comum às abas: controles à esquerda, folha no centro e resultados à direita."""
from __future__ import annotations

from datetime import datetime
from tkinter import filedialog

import customtkinter as ctk

from ... import NOME
from ...exportacao import tabelas
from ...exportacao.relatorio import Secao
from ..tema import cor
from ..widgets import LARGURA_COLUNA, AbasTexto, Folha, Resultados, botao

PADX = 18


def fonte_padrao(semente: int | None = None) -> str:
    texto = f"elaborado no {NOME} em {datetime.now():%d/%m/%Y}"
    if semente is not None:
        texto += f", semente {semente}"
    return texto + "."


class Aba(ctk.CTkFrame):
    nome = ""
    vistas: list[str] = []
    com_resultados = True
    arquivo_padrao = "decrad"

    def __init__(self, master, app):
        super().__init__(master, fg_color=cor("bancada"), corner_radius=0)
        self.app = app
        self.grid_rowconfigure(0, weight=1)
        self.grid_columnconfigure(1, weight=1)

        self.esquerda = ctk.CTkScrollableFrame(
            self, width=LARGURA_COLUNA + 2 * PADX, fg_color=cor("painel"), corner_radius=0,
            scrollbar_button_color=cor("linha"), scrollbar_button_hover_color=cor("tinta2"))
        self.esquerda.grid(row=0, column=0, sticky="ns")

        self.centro = ctk.CTkFrame(self, fg_color="transparent")
        self.centro.grid(row=0, column=1, sticky="nsew", padx=18, pady=(10, 18))
        self.vista = self.vistas[0] if self.vistas else ""
        if self.vistas:
            self.seletor_vista = AbasTexto(self.centro, self.vistas, self._trocar_vista, tamanho=13)
            self.seletor_vista.pack(anchor="w", pady=(0, 6))
            self.seletor_vista.selecionar(self.vista)
        self.folha = Folha(self.centro)
        self.folha.pack(fill="both", expand=True)

        if self.com_resultados:
            self.direita = ctk.CTkFrame(self, width=246, fg_color=cor("painel"), corner_radius=0)
            self.direita.grid(row=0, column=2, sticky="ns")
            self.direita.pack_propagate(False)
            self.acoes = ctk.CTkFrame(self.direita, fg_color="transparent")
            self.acoes.pack(side="bottom", fill="x", padx=20, pady=20)
            self.resultados = Resultados(self.direita)
            self.resultados.pack(fill="x", padx=20, pady=(20, 0))
        self.montar()

    # ------------------------------------------------------------ a implementar nas abas
    def montar(self) -> None:
        raise NotImplementedError

    def executar(self) -> None:
        pass

    def desenhar_vista(self) -> None:
        pass

    def dados_csv(self):
        """(cabeçalho, linhas, metadados) ou None."""
        return None

    def secao_relatorio(self) -> Secao | None:
        return None

    def tema_extra(self) -> None:
        pass

    def ao_entrar(self) -> None:
        pass

    def ao_sair(self) -> None:
        pass

    # ------------------------------------------------------------ comum
    def grupo_padx(self) -> dict:
        return dict(fill="x", padx=PADX, pady=(20, 0))

    def _trocar_vista(self, vista: str) -> None:
        self.vista = vista
        self.desenhar_vista()

    def acoes_padrao(self, csv: bool = True) -> None:
        botao(self.acoes, "Salvar figura", self.salvar_figura).pack(fill="x")
        if csv:
            botao(self.acoes, "Exportar dados (CSV)", self.exportar_csv).pack(fill="x", pady=(8, 0))

    def salvar_figura(self) -> None:
        if self.folha.modo != "figura":
            self.app.status("Abra uma vista com gráfico para salvar a figura.", "erro")
            return
        caminho = filedialog.asksaveasfilename(
            parent=self, title="Salvar figura", defaultextension=".png",
            initialdir=self.app.pasta(), initialfile=f"{self.arquivo_padrao}.png",
            filetypes=[("Imagem PNG", "*.png"), ("Vetorial SVG", "*.svg"), ("Documento PDF", "*.pdf")])
        if not caminho:
            return
        self.app.lembrar_pasta(caminho)
        self.folha.salvar(caminho)
        self.app.status(f"Figura salva em {caminho}", "ok")

    def exportar_csv(self) -> None:
        dados = self.dados_csv()
        if dados is None:
            self.app.status("Execute a simulação antes de exportar os dados.", "erro")
            return
        caminho = filedialog.asksaveasfilename(
            parent=self, title="Exportar dados", defaultextension=".csv", initialdir=self.app.pasta(),
            initialfile=f"{self.arquivo_padrao}.csv", filetypes=[("Planilha CSV", "*.csv")])
        if not caminho:
            return
        self.app.lembrar_pasta(caminho)
        cabecalho, linhas, metadados = dados
        tabelas.salvar_csv(caminho, cabecalho, linhas, metadados)
        self.app.status(f"Dados exportados para {caminho}", "ok")

    def tema_mudou(self) -> None:
        self.folha.tema_mudou()
        self.tema_extra()
