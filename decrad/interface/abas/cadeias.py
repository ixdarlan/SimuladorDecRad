"""Aba Cadeias: pai → filho → produto final, com equações de Bateman, sorteio exato e RK4."""
from __future__ import annotations

import math
import tkinter as tk

import numpy as np

from ... import formatacao as fmt
from ...exportacao.relatorio import FiguraRelatorio, Secao, TabelaRelatorio
from ...fisica import cadeias
from ...fisica.isotopos import CADEIAS, MODOS, TODOS
from ...fisica.unidades import NOMES, converter
from ...graficos import estilo, figuras
from ..tema import fonte_tk, paleta, px
from ..widgets import LARGURA_COLUNA, Campo, Grupo, botao, caixa, menu, rotulo
from .base import PADX, Aba, fonte_padrao

PERSONALIZADA = "Personalizada"


class DiagramaCadeia(tk.Canvas):
    """Três células da carta de nuclídeos ligadas por setas."""

    def __init__(self, master):
        self.largura, self.altura = px(LARGURA_COLUNA), px(96)
        super().__init__(master, width=self.largura, height=self.altura, highlightthickness=0, bd=0)
        self.isos = None
        self.ramificacao = 1.0

    def definir(self, isos, ramificacao: float) -> None:
        self.isos, self.ramificacao = isos, ramificacao
        self.desenhar()

    def desenhar(self) -> None:
        p = paleta()
        self.delete("all")
        self.configure(bg=p["painel"])
        lado = px(64)
        xs = [0, (self.largura - lado) / 2, self.largura - lado - 1]
        y0 = px(24)
        for i, x in enumerate(xs):
            iso = self.isos[i] if self.isos else None
            if iso is None:
                self.create_rectangle(x + 1, y0, x + lado, y0 + lado, outline=p["tinta2"], dash=(3, 3))
                self.create_text(x + lado / 2, y0 + lado / 2, text=("Pai", "Filho", "Final")[i],
                                 fill=p["tinta2"], font=fonte_tk(11.5, True))
                continue
            fundo, texto = estilo.KARLSRUHE[iso.modo]
            self.create_rectangle(x + 1, y0, x + lado, y0 + lado, fill=fundo, outline=p["tinta"])
            self.create_text(x + lado / 2, y0 + lado * 0.36, text=f"{iso.elemento} {iso.rotulo_massa}", fill=texto,
                             font=fonte_tk(13, True))
            self.create_text(x + lado / 2, y0 + lado * 0.70, text=figuras.texto_meia_vida(iso), fill=texto,
                             font=fonte_tk(9.5))
        for i in range(2):
            x1, x2 = xs[i] + lado + px(5), xs[i + 1] - px(5)
            ym = y0 + lado / 2
            self.create_line(x1, ym, x2, ym, arrow="last", fill=p["tinta"], width=1.4, arrowshape=(8, 9, 3))
            rotulo_seta = MODOS[self.isos[i].modo] if self.isos else ""
            if i == 0 and self.ramificacao < 1:
                rotulo_seta = f"{rotulo_seta} {fmt.num(self.ramificacao * 100, 1)}%".strip()
            self.create_text((x1 + x2) / 2, y0 - px(10), text=rotulo_seta, fill=p["tinta"], font=fonte_tk(11))


class AbaCadeias(Aba):
    nome = "Cadeias"
    vistas = ["Atividades", "Populações", "Razão das atividades", "Tabela"]
    arquivo_padrao = "cadeia"

    def montar(self) -> None:
        c = self.esquerda
        self.resultado: cadeias.ResultadoCadeia | None = None
        self.preset = None

        g = Grupo(c, "Cadeia")
        g.pack(fill="x", padx=PADX, pady=(18, 0))
        self.menu = menu(g.corpo, [cad.rotulo for cad in CADEIAS.values()] + [PERSONALIZADA], self._cadeia_escolhida)
        self.menu.pack(fill="x")
        self.diagrama = DiagramaCadeia(g.corpo)
        self.diagrama.pack(fill="x", pady=(12, 0))
        self.descricao = rotulo(g.corpo, "", 12, suave=True, largura=LARGURA_COLUNA)
        self.descricao.pack(fill="x", pady=(8, 0))

        g = Grupo(c, "Meias-vidas")
        g.pack(**self.grupo_padx())
        self.campo_pai = Campo(g.corpo, "Pai", "", unidade="a", ao_editar=self._editado, ao_confirmar=self.executar)
        self.campo_pai.pack(fill="x")
        self.campo_filho = Campo(g.corpo, "Filho", "", unidade="h", ao_editar=self._editado,
                                 ao_confirmar=self.executar)
        self.campo_filho.pack(fill="x", pady=(10, 0))
        self.campo_b = Campo(g.corpo, "Razão de ramificação, b", "1",
                             dica="Fração dos decaimentos do pai que produz o filho. O restante vai direto "
                                  "para o produto final.", ao_editar=self._editado, ao_confirmar=self.executar)
        self.campo_b.pack(fill="x", pady=(10, 0))

        g = Grupo(c, "Amostra e tempo")
        g.pack(**self.grupo_padx())
        self.campo_n0 = Campo(g.corpo, "Núcleos iniciais do pai", "100000", ao_confirmar=self.executar)
        self.campo_n0.pack(fill="x")
        self.campo_duracao = Campo(g.corpo, "Duração", "", unidade="d", ao_confirmar=self.executar)
        self.campo_duracao.pack(fill="x", pady=(10, 0))
        self.campo_passos = Campo(g.corpo, "Número de passos", "", ao_confirmar=self.executar)
        self.campo_passos.pack(fill="x", pady=(10, 0))

        g = Grupo(c, "No gráfico", "A solução de Bateman aparece sempre, em linha contínua.")
        g.pack(**self.grupo_padx())
        self.var_est = tk.BooleanVar(value=True)
        self.var_rk4 = tk.BooleanVar(value=False)
        self.var_log = tk.BooleanVar(value=False)
        caixa(g.corpo, "Simulação estocástica (pontos)", self.var_est, self.desenhar_vista).pack(anchor="w", pady=3)
        caixa(g.corpo, "Runge–Kutta de 4ª ordem (pontilhado)", self.var_rk4, self.desenhar_vista).pack(anchor="w", pady=3)
        caixa(g.corpo, "Eixo vertical logarítmico", self.var_log, self.desenhar_vista).pack(anchor="w", pady=(10, 3))

        g = Grupo(c, "Semente aleatória")
        g.pack(**self.grupo_padx())
        self.campo_semente = Campo(g.corpo, "Semente (opcional)", "", ao_confirmar=self.executar)
        self.campo_semente.pack(fill="x")

        botao(c, "Simular cadeia", self.executar, primario=True).pack(fill="x", padx=PADX, pady=(22, 26))
        self.acoes_padrao()
        primeira = next(iter(CADEIAS.values()))
        self.menu.set(primeira.rotulo)
        self._cadeia_escolhida(primeira.rotulo, executar=False)

    # ------------------------------------------------------------ entrada
    def _cadeia_escolhida(self, rotulo_menu: str, executar: bool = True) -> None:
        cad = next((c for c in CADEIAS.values() if c.rotulo == rotulo_menu), None)
        self.preset = cad
        if cad is None:
            self.diagrama.definir(None, self._b_seguro())
            self.descricao.configure(text="Defina as meias-vidas do pai e do filho. O programa classifica "
                                          "o equilíbrio automaticamente.")
            return
        pai, filho = TODOS[cad.pai], TODOS[cad.filho]
        self.campo_pai.definir(fmt.entrada(pai.meia_vida))
        self.campo_pai.definir_unidade(pai.unidade)
        self.campo_filho.definir(fmt.entrada(filho.meia_vida))
        self.campo_filho.definir_unidade(filho.unidade)
        self.campo_b.definir(fmt.entrada(cad.ramificacao))
        self.campo_duracao.definir(fmt.entrada(cad.duracao))
        self.campo_duracao.definir_unidade(cad.unidade)
        self.campo_passos.definir(str(cad.passos))
        self.diagrama.definir([pai, filho, TODOS[cad.final]], cad.ramificacao)
        self.descricao.configure(text=cad.descricao)
        if executar:
            self.executar()

    def _b_seguro(self) -> float:
        try:
            return min(1.0, max(0.0, fmt.ler_numero(self.campo_b.texto)))
        except ValueError:
            return 1.0

    def _editado(self) -> None:
        cad = self.preset
        if cad is None:
            self.diagrama.definir(None, self._b_seguro())
            return
        pai, filho = TODOS[cad.pai], TODOS[cad.filho]
        try:
            igual = (math.isclose(fmt.ler_numero(self.campo_pai.texto), pai.meia_vida)
                     and self.campo_pai.unidade == pai.unidade
                     and math.isclose(fmt.ler_numero(self.campo_filho.texto), filho.meia_vida)
                     and self.campo_filho.unidade == filho.unidade
                     and math.isclose(fmt.ler_numero(self.campo_b.texto), cad.ramificacao))
        except ValueError:
            igual = False
        if not igual:
            self.preset = None
            self.menu.set(PERSONALIZADA)
            self.diagrama.definir(None, self._b_seguro())
            self.descricao.configure(text="Cadeia personalizada.")

    def _configuracao(self) -> cadeias.ConfigCadeia:
        unidade = self.campo_duracao.unidade
        t_pai = self.campo_pai.numero("meia-vida do pai")
        t_filho = self.campo_filho.numero("meia-vida do filho")
        if t_pai <= 0 or t_filho <= 0:
            raise ValueError("As meias-vidas precisam ser maiores que zero.")
        return cadeias.ConfigCadeia(
            self.campo_n0.numero("núcleos iniciais", inteiro=True),
            converter(t_pai, self.campo_pai.unidade, unidade),
            converter(t_filho, self.campo_filho.unidade, unidade),
            self.campo_b.numero("razão de ramificação"),
            self.campo_duracao.numero("duração"),
            self.campo_passos.numero("número de passos", inteiro=True),
            unidade,
            self.campo_semente.numero("semente", inteiro=True, vazio_ok=True),
        )

    # ------------------------------------------------------------ execução
    def executar(self) -> None:
        try:
            r = cadeias.simular_cadeia(self._configuracao())
        except ValueError as erro:
            self.app.status(str(erro), "erro")
            return
        self.resultado = r
        self._mostrar_resultados()
        self.desenhar_vista()
        self.app.status(f"Cadeia simulada em {fmt.num(r.tempo_calculo * 1000, 0)} ms (semente {r.semente}).", "ok")

    def nomes(self) -> list[str]:
        if self.preset is None:
            return ["pai", "filho", "produto final"]
        return [f"{TODOS[k].elemento}-{TODOS[k].rotulo_massa}" for k in
                (self.preset.pai, self.preset.filho, self.preset.final)]

    def _linhas_resultado(self) -> list[tuple[str, str]]:
        r = self.resultado
        nome = NOMES[r.cfg.unidade]
        ativ_final = r.atividades(r.analitico)[-1]
        linhas = [
            ("Tipo de equilíbrio", cadeias.CLASSIFICACOES[r.classificacao]),
            ("Máximo do filho", f"{fmt.auto(r.t_max)} {nome}"),
            ("Núcleos do filho no máximo", fmt.auto(r.nb_max)),
            ("Razão das atividades no equilíbrio",
             fmt.num(r.razao_equilibrio, 4) if r.razao_equilibrio is not None else "não se aplica"),
            ("Razão das atividades no fim", fmt.num(ativ_final[1] / ativ_final[0], 4) if ativ_final[0] > 0 else "—"),
            ("Maior erro relativo do RK4", fmt.sci(r.erro_rk4_max, 2) if r.erro_rk4_max else "0"),
        ]
        return linhas

    def _mostrar_resultados(self) -> None:
        self.resultados.definir(self._linhas_resultado())

    def _desenhos(self):
        r, nomes, log = self.resultado, self.nomes(), self.var_log.get()
        metodos = ["analitico"] + (["estocastico"] if self.var_est.get() else []) + (["rk4"] if self.var_rk4.get() else [])
        cadeia_txt = " → ".join(nomes)
        return {
            "Populações": (lambda fig, p: figuras.cadeia_populacoes(fig, r, p, nomes, metodos, log),
                           f"Número de núcleos na cadeia {cadeia_txt}"),
            "Atividades": (lambda fig, p: figuras.cadeia_atividades(fig, r, p, nomes, metodos, log),
                           f"Atividade do pai e do filho na cadeia {cadeia_txt}"),
            "Razão das atividades": (lambda fig, p: figuras.cadeia_razao(fig, r, p, nomes),
                                     "Razão entre a atividade do filho e a do pai"),
        }

    def _cursor(self, x, y, _i):
        u = self.resultado.cfg.unidade
        rotulo_y = {"Populações": "N", "Atividades": "A", "Razão das atividades": "razão"}[self.vista]
        return f"t = {fmt.auto(x)} {u}    {rotulo_y} = {fmt.auto(y)}"

    def desenhar_vista(self) -> None:
        if self.resultado is None:
            return
        fonte = fonte_padrao(self.resultado.semente)
        if self.vista == "Tabela":
            colunas, linhas = self._tabela()
            self.folha.tabela_dados(colunas, linhas, "Populações calculadas pela solução de Bateman e pelo sorteio",
                                    fonte)
            return
        desenho, titulo = self._desenhos()[self.vista]
        self.folha.figura(desenho, titulo, fonte, self._cursor)

    def _tabela(self, maximo: int | None = None):
        r = self.resultado
        a, b, c = self.nomes()
        colunas = [f"t ({r.cfg.unidade})", f"{a} exato", f"{b} exato", f"{c} exato",
                   f"{a} sorteio", f"{b} sorteio", f"{c} sorteio"]
        indices = range(len(r.t)) if maximo is None else np.unique(np.linspace(0, len(r.t) - 1, maximo).astype(int))
        linhas = [[fmt.auto(r.t[i])] + [fmt.num(v, 1) for v in r.analitico[i]] + [fmt.inteiro(v) for v in r.estocastico[i]]
                  for i in indices]
        return colunas, linhas

    # ------------------------------------------------------------ exportação
    def _parametros(self):
        r = self.resultado
        cfg = r.cfg
        nome = NOMES[cfg.unidade]
        a, b, _ = self.nomes()
        return [("Cadeia", " → ".join(self.nomes())), (f"Meia-vida de {a}", f"{fmt.auto(cfg.meia_vida_pai)} {nome}"),
                (f"Meia-vida de {b}", f"{fmt.auto(cfg.meia_vida_filho)} {nome}"),
                ("Razão de ramificação", fmt.num(cfg.ramificacao, 3)), ("Núcleos iniciais do pai", fmt.inteiro(cfg.n0)),
                ("Duração", f"{fmt.auto(cfg.duracao)} {nome}"), ("Passos", fmt.inteiro(cfg.passos)),
                ("Semente", str(r.semente))]

    def dados_csv(self):
        r = self.resultado
        if r is None:
            return None
        a, b, c = self.nomes()
        cabecalho = [f"t ({NOMES[r.cfg.unidade]})", f"{a} Bateman", f"{b} Bateman", f"{c} Bateman",
                     f"{a} sorteio", f"{b} sorteio", f"{c} sorteio", f"{a} RK4", f"{b} RK4", f"{c} RK4"]
        linhas = [[float(r.t[i])] + [float(v) for v in r.analitico[i]] + [int(v) for v in r.estocastico[i]]
                  + [float(v) for v in r.rk4[i]] for i in range(len(r.t))]
        return cabecalho, linhas, self._parametros()

    def secao_relatorio(self) -> Secao | None:
        r = self.resultado
        if r is None:
            return None
        fonte = fonte_padrao(r.semente)
        figs = [FiguraRelatorio(t, fonte, d) for d, t in self._desenhos().values()]
        colunas, linhas = self._tabela(maximo=16)
        texto = [f"Cadeia {' → '.join(self.nomes())}. As populações foram calculadas pelas equações de Bateman, "
                 "por um sorteio exato da cadeia de Markov a cada passo (multinomial para o pai e binomial para o "
                 "filho) e pelo método de Runge–Kutta de 4ª ordem.",
                 f"Classificação: {cadeias.CLASSIFICACOES[r.classificacao].lower()}."]
        return Secao("Cadeia de decaimento", texto, self._parametros(), self._linhas_resultado(), figs,
                     [TabelaRelatorio("Populações da cadeia em instantes selecionados", fonte, colunas, linhas)])

    def tema_extra(self) -> None:
        self.diagrama.desenhar()
