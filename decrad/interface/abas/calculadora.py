"""Aba Calculadora: datação, quantidade restante, meia-vida e atividade de uma massa."""
from __future__ import annotations

import tkinter as tk

import customtkinter as ctk

from ... import formatacao as fmt
from ...exportacao.relatorio import FiguraRelatorio, Secao
from ...fisica import calculadora
from ...fisica.isotopos import ISOTOPOS, Isotopo
from ...fisica.unidades import NOMES
from ...graficos import figuras
from ..tema import cor, fonte
from ..widgets import Campo, Grupo, SeletorIsotopo, botao, rotulo
from .base import PADX, Aba, fonte_padrao

MODOS = {
    "idade": "Idade de uma amostra (datação)",
    "restante": "Quantidade restante após um tempo",
    "meia_vida": "Meia-vida a partir de duas medidas",
    "atividade": "Atividade de uma massa do isótopo",
}


class AbaCalculadora(Aba):
    nome = "Calculadora"
    vistas: list[str] = []
    arquivo_padrao = "calculo"

    def montar(self) -> None:
        c = self.esquerda
        self.calculo: calculadora.Calculo | None = None
        self.modo = tk.StringVar(value="idade")

        g = Grupo(c, "O que calcular")
        g.pack(fill="x", padx=PADX, pady=(18, 0))
        for chave, texto in MODOS.items():
            ctk.CTkRadioButton(g.corpo, text=texto, value=chave, variable=self.modo, command=self._modo_mudou,
                               font=fonte(13), text_color=cor("tinta"), radiobutton_width=18, radiobutton_height=18,
                               border_width_unchecked=2, border_width_checked=6, fg_color=cor("acao"),
                               border_color=cor("tinta2"), hover_color=cor("acao_hover")).pack(anchor="w", pady=4)

        self.grupo_iso = Grupo(c, "Isótopo")
        self.grupo_iso.pack(**self.grupo_padx())
        self.seletor = SeletorIsotopo(self.grupo_iso.corpo, self._isotopo_escolhido, padrao="C-14")
        self.seletor.pack(fill="x")

        self.grupo_dados = Grupo(c, "Dados")
        self.grupo_dados.pack(**self.grupo_padx())
        self.campos: dict[str, Campo] = {}

        self.botao_calcular = botao(c, "Calcular", self.executar, primario=True)
        self.botao_calcular.pack(fill="x", padx=PADX, pady=(22, 26))

        botao(self.acoes, "Salvar figura", self.salvar_figura).pack(fill="x")
        botao(self.acoes, "Copiar desenvolvimento", self.copiar).pack(fill="x", pady=(8, 0))
        self.resultados.vazio.configure(text="O resultado aparece aqui.")
        self._modo_mudou()

    # ------------------------------------------------------------ campos de cada modo
    def _campo(self, chave: str, *args, **kwargs) -> Campo:
        campo = Campo(self.grupo_dados.corpo, *args, ao_confirmar=self.executar, **kwargs)
        campo.pack(fill="x", pady=(0, 10))
        self.campos[chave] = campo
        return campo

    def _modo_mudou(self) -> None:
        for filho in self.grupo_dados.corpo.winfo_children():
            filho.destroy()
        self.campos.clear()
        modo = self.modo.get()
        iso = self.seletor.iso or ISOTOPOS["C-14"]
        if modo == "meia_vida":
            self.grupo_iso.pack_forget()
        elif not self.grupo_iso.winfo_ismapped():
            self.grupo_iso.pack(before=self.grupo_dados, **self.grupo_padx())
        if modo == "idade":
            self._campo("fracao", "Fração restante do isótopo (%)", "25",
                        dica="Quanto ainda resta em relação a uma amostra atual (N/N₀ × 100).")
            self._campo("sigma_f", "Incerteza da fração (pontos percentuais)", "0,5")
            self._campo("t12", "Meia-vida", fmt.entrada(iso.meia_vida), unidade=iso.unidade)
            self._campo("sigma_t12", "Incerteza da meia-vida", "40" if iso.chave == "C-14" else "0",
                        dica="Para o carbono-14, 5.730 ± 40 anos.")
        elif modo == "restante":
            self._campo("n0", "Quantidade inicial", "100", dica="Em qualquer unidade: gramas, núcleos, becquerels.")
            self._campo("tempo", "Tempo decorrido", fmt.entrada(2 * iso.meia_vida), unidade=iso.unidade)
            self._campo("t12", "Meia-vida", fmt.entrada(iso.meia_vida), unidade=iso.unidade)
        elif modo == "meia_vida":
            self._campo("n0", "Quantidade medida no início", "1000")
            self._campo("n", "Quantidade medida depois", "250")
            self._campo("tempo", "Tempo entre as medidas", "16", unidade="d")
        else:
            self._campo("massa", "Massa da amostra (g)", "1",
                        dica="A massa molar é aproximada pelo número de massa do isótopo.")
            if self.seletor.iso is None:
                self.seletor.selecionar(ISOTOPOS["Ra-226"])
        self.executar()

    def _isotopo_escolhido(self, iso: Isotopo | None) -> None:
        if iso is None:
            if self.modo.get() == "atividade":
                self.app.status("Para calcular a atividade de uma massa, escolha um isótopo da lista.", "erro")
            return
        for chave in ("t12",):
            if chave in self.campos:
                self.campos[chave].definir(fmt.entrada(iso.meia_vida))
                self.campos[chave].definir_unidade(iso.unidade)
        if "sigma_t12" in self.campos:
            self.campos["sigma_t12"].definir("40" if iso.chave == "C-14" else "0")
        if "tempo" in self.campos and self.modo.get() == "restante":
            self.campos["tempo"].definir(fmt.entrada(2 * iso.meia_vida))
            self.campos["tempo"].definir_unidade(iso.unidade)
        self.executar()

    def _num(self, chave: str, nome: str) -> float:
        return self.campos[chave].numero(nome)

    # ------------------------------------------------------------ cálculo
    def executar(self) -> None:
        modo = self.modo.get()
        try:
            if modo == "idade":
                t12 = self.campos["t12"]
                c = calculadora.idade(self._num("fracao", "fração restante"), self._num("sigma_f", "incerteza"),
                                      self._num("t12", "meia-vida"), t12.unidade,
                                      self._num("sigma_t12", "incerteza da meia-vida"))
            elif modo == "restante":
                c = calculadora.restante(self._num("n0", "quantidade inicial"), self._num("tempo", "tempo"),
                                         self.campos["tempo"].unidade, self._num("t12", "meia-vida"),
                                         self.campos["t12"].unidade)
            elif modo == "meia_vida":
                c = calculadora.meia_vida(self._num("n0", "quantidade inicial"), self._num("n", "quantidade final"),
                                          self._num("tempo", "tempo"), self.campos["tempo"].unidade)
            else:
                iso = self.seletor.iso
                if iso is None:
                    raise ValueError("Escolha um isótopo da lista para calcular a atividade.")
                c = calculadora.atividade(self._num("massa", "massa"), iso)
        except ValueError as erro:
            self.app.status(str(erro), "erro")
            return
        self.calculo = c
        self.resultados.definir(c.extras, destaque=c.resultado)
        self.desenhar_vista()
        self.app.status(f"{c.titulo}: {c.resultado}", "ok")

    def desenhar_vista(self) -> None:
        c = self.calculo
        if c is None:
            return
        self.folha.figura(lambda fig, p: figuras.calculo(fig, c, p), self._titulo(), fonte_padrao(),
                          lambda x, y, _i: f"x = {fmt.auto(x)}    y = {fmt.auto(y)}")
        self.folha.texto_extra(c.desenvolvimento, altura=len(c.desenvolvimento) + 1)

    def _titulo(self) -> str:
        c = self.calculo
        iso = self.seletor.iso
        modo = self.modo.get()
        if modo == "meia_vida":
            return "Curva de decaimento compatível com as duas medidas"
        nome = iso.nome[0].lower() + iso.nome[1:] if iso else "isótopo personalizado"
        if modo == "atividade":
            return f"Atividade de {fmt.auto(self._num('massa', 'massa'))} g de {nome} ao longo do tempo"
        return f"Fração restante de {nome} em função do tempo"

    def copiar(self) -> None:
        if self.calculo is None:
            return
        texto = f"{self.calculo.titulo}: {self.calculo.resultado}\n" + "\n".join(
            f"{i}. {linha}" for i, linha in enumerate(self.calculo.desenvolvimento, start=1))
        self.clipboard_clear()
        self.clipboard_append(texto)
        self.app.status("Desenvolvimento copiado para a área de transferência.", "ok")

    def secao_relatorio(self) -> Secao | None:
        c = self.calculo
        if c is None:
            return None
        titulo = self._titulo()
        return Secao(f"Calculadora: {c.titulo.lower()}", [f"{i}. {l}" for i, l in enumerate(c.desenvolvimento, 1)],
                     [], [("Resultado", c.resultado)] + list(c.extras),
                     [FiguraRelatorio(titulo, fonte_padrao(), lambda fig, p: figuras.calculo(fig, c, p), 8.5)])

    def tema_extra(self) -> None:
        self.seletor.tema_mudou()
