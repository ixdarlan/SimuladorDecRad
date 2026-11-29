"""Aba Simulação: um nuclídeo, quatro métodos e o ajuste da meia-vida."""
from __future__ import annotations

import math
import tkinter as tk

import numpy as np

from ... import formatacao as fmt
from ...exportacao.relatorio import FiguraRelatorio, Secao, TabelaRelatorio
from ...fisica import decaimento
from ...fisica.decaimento import Configuracao
from ...fisica.isotopos import Isotopo
from ...fisica.unidades import NOMES, converter
from ...graficos import figuras
from ..widgets import Campo, Grupo, SeletorIsotopo, botao, caixa, rotulo, segmentado
from .base import PADX, Aba, fonte_padrao

LN2 = math.log(2)
MODOS = ["Meia-vida", "λ", "p por passo"]
METODOS = {"estocastico": "Simulação estocástica", "analitico": "Solução analítica",
           "euler": "Euler explícito", "rk4": "Runge–Kutta de 4ª ordem"}


class AbaSimulacao(Aba):
    nome = "Simulação"
    vistas = ["Curva N(t)", "Atividade", "Linearização", "Erro numérico", "Tabela"]
    arquivo_padrao = "decaimento"

    def montar(self) -> None:
        c = self.esquerda
        self.resultado: decaimento.ResultadoSimulacao | None = None

        g = Grupo(c, "Isótopo")
        g.pack(fill="x", padx=PADX, pady=(18, 0))
        self.seletor = SeletorIsotopo(g.corpo, self._isotopo_escolhido, padrao="C-14")
        self.seletor.pack(fill="x")

        g = Grupo(c, "Como definir o decaimento")
        g.pack(**self.grupo_padx())
        self.modo = segmentado(g.corpo, MODOS, self._modo_mudou)
        self.modo.set(MODOS[0])
        self.modo.pack(fill="x")
        self.campo_param = Campo(g.corpo, "Meia-vida, t½", "5730", unidade="a",
                                 dica="Tempo para metade dos núcleos decair.",
                                 ao_editar=self._parametro_editado, ao_confirmar=self.executar)
        self.campo_param.pack(fill="x", pady=(10, 0))

        g = Grupo(c, "Amostra e tempo")
        g.pack(**self.grupo_padx())
        self.campo_n0 = Campo(g.corpo, "Núcleos iniciais, N₀", "10000", dica="De 1 a 10¹² núcleos.",
                              ao_confirmar=self.executar)
        self.campo_n0.pack(fill="x")
        self.campo_duracao = Campo(g.corpo, "Duração", "28650", unidade="a", ao_editar=self._atualizar_passo,
                                   ao_confirmar=self.executar)
        self.campo_duracao.pack(fill="x", pady=(10, 0))
        self.campo_passos = Campo(g.corpo, "Número de passos", "50", ao_editar=self._atualizar_passo,
                                  ao_confirmar=self.executar)
        self.campo_passos.pack(fill="x", pady=(10, 0))
        self.info_passo = rotulo(g.corpo, "", 12, suave=True, largura=260)
        self.info_passo.pack(fill="x", pady=(6, 0))

        g = Grupo(c, "No gráfico")
        g.pack(**self.grupo_padx())
        self.vars = {chave: tk.BooleanVar(value=chave in ("estocastico", "analitico")) for chave in METODOS}
        for chave, texto in METODOS.items():
            caixa(g.corpo, texto, self.vars[chave], self.desenhar_vista).pack(anchor="w", pady=3)
        self.var_log = tk.BooleanVar(value=False)
        caixa(g.corpo, "Eixo vertical logarítmico", self.var_log, self.desenhar_vista).pack(anchor="w", pady=(10, 3))

        g = Grupo(c, "Semente aleatória", "Deixe em branco para sortear. A semente usada aparece na fonte da figura.")
        g.pack(**self.grupo_padx())
        self.campo_semente = Campo(g.corpo, "Semente", "", ao_confirmar=self.executar)
        self.campo_semente.pack(fill="x")

        botao(c, "Simular", self.executar, primario=True).pack(fill="x", padx=PADX, pady=(22, 26))
        self.acoes_padrao()
        self._atualizar_passo()
        self.folha.mensagem("Escolha um isótopo e clique em Simular.\nA curva aparece aqui.")

    # ------------------------------------------------------------ entrada
    def _isotopo_escolhido(self, iso: Isotopo | None) -> None:
        if iso is None:
            return
        self.modo.set(MODOS[0])
        self._modo_mudou(MODOS[0], converter_valor=False)
        self.campo_param.definir(fmt.entrada(iso.meia_vida))
        self.campo_param.definir_unidade(iso.unidade)
        self.campo_duracao.definir(fmt.entrada(5 * iso.meia_vida))
        self.campo_duracao.definir_unidade(iso.unidade)
        self.campo_passos.definir("50")
        self._atualizar_passo()
        self.executar()

    def _parametro_editado(self) -> None:
        iso = self.seletor.iso
        if iso is not None:
            try:
                igual = (self.modo.get() == MODOS[0] and self.campo_param.unidade == iso.unidade
                         and math.isclose(fmt.ler_numero(self.campo_param.texto), iso.meia_vida, rel_tol=1e-9))
            except ValueError:
                igual = False
            if igual:
                return
        self._atualizar_personalizado()
        self._atualizar_passo()

    def _atualizar_personalizado(self) -> None:
        try:
            unidade = self.campo_duracao.unidade
            t12 = self._meia_vida_na(unidade)
            self.seletor.personalizar(f"t½ {fmt.auto(t12, 3)} {unidade}")
        except ValueError:
            self.seletor.personalizar("")

    def _modo_mudou(self, modo: str, converter_valor: bool = True) -> None:
        anterior = getattr(self, "_modo_atual", MODOS[0])
        valor_t12 = None
        if converter_valor and anterior != modo:
            try:
                valor_t12 = self._meia_vida_na(self.campo_duracao.unidade, modo=anterior)
            except ValueError:
                valor_t12 = None
        self._modo_atual = modo
        if modo == MODOS[0]:
            self.campo_param.mudar_titulo("Meia-vida, t½")
            self.campo_param.mudar_dica("Tempo para metade dos núcleos decair.")
            self.campo_param.mostrar_unidade(True)
        elif modo == MODOS[1]:
            self.campo_param.mudar_titulo("Constante de decaimento, λ (por unidade de tempo)")
            self.campo_param.mudar_dica("Fração esperada de núcleos que decai por unidade de tempo, "
                                        "no limite de intervalos curtos.")
            self.campo_param.mostrar_unidade(True)
        else:
            self.campo_param.mudar_titulo("Probabilidade de decair em um passo, p")
            self.campo_param.mudar_dica("Chance de cada núcleo decair durante um passo Δt (entre 0 e 1).")
            self.campo_param.mostrar_unidade(False)
        if valor_t12 is not None:
            unidade = self.campo_duracao.unidade
            if modo == MODOS[0]:
                self.campo_param.definir(fmt.entrada(valor_t12))
                self.campo_param.definir_unidade(unidade)
            elif modo == MODOS[1]:
                self.campo_param.definir(fmt.entrada(LN2 / valor_t12))
                self.campo_param.definir_unidade(unidade)
            else:
                try:
                    duracao, passos = self._duracao_e_passos()
                    p = -math.expm1(-LN2 / valor_t12 * duracao / passos)
                    self.campo_param.definir(fmt.entrada(p))
                except ValueError:
                    pass
        self._atualizar_passo()

    def _duracao_e_passos(self) -> tuple[float, int]:
        duracao = self.campo_duracao.numero("duração")
        passos = self.campo_passos.numero("número de passos", inteiro=True)
        if passos < 1:
            raise ValueError("Use pelo menos 1 passo.")
        return duracao, passos

    def _meia_vida_na(self, unidade: str, modo: str | None = None) -> float:
        """Meia-vida na unidade da duração, a partir do modo escolhido."""
        modo = modo or self.modo.get()
        valor = self.campo_param.numero("do parâmetro de decaimento")
        if modo == MODOS[0]:
            if valor <= 0:
                raise ValueError("A meia-vida precisa ser maior que zero.")
            return converter(valor, self.campo_param.unidade, unidade)
        if modo == MODOS[1]:
            if valor <= 0:
                raise ValueError("A constante λ precisa ser maior que zero.")
            return converter(LN2 / valor, self.campo_param.unidade, unidade)
        if not 0 < valor < 1:
            self.campo_param.marcar_erro(True)
            raise ValueError("A probabilidade por passo precisa estar entre 0 e 1.")
        duracao, passos = self._duracao_e_passos()
        lam = -math.log1p(-valor) / (duracao / passos)
        return LN2 / lam

    def _atualizar_passo(self) -> None:
        try:
            duracao, passos = self._duracao_e_passos()
            unidade = self.campo_duracao.unidade
            dt = duracao / passos
            texto = f"Δt = {fmt.auto(dt)} {NOMES[unidade]}"
            try:
                lam_dt = LN2 / self._meia_vida_na(unidade) * dt
                texto += f", λΔt = {fmt.auto(lam_dt)}"
                if lam_dt > 1:
                    texto += ". Com λΔt > 1 o método de Euler fica instável."
            except ValueError:
                pass
            self.info_passo.configure(text=texto)
        except ValueError:
            self.info_passo.configure(text="")

    def _configuracao(self) -> Configuracao:
        n0 = self.campo_n0.numero("núcleos iniciais", inteiro=True)
        duracao, passos = self._duracao_e_passos()
        unidade = self.campo_duracao.unidade
        semente = self.campo_semente.numero("semente", inteiro=True, vazio_ok=True)
        if semente is not None and not 0 <= semente < 2**63:
            raise ValueError("A semente precisa ser um inteiro não negativo.")
        return Configuracao(n0, self._meia_vida_na(unidade), duracao, passos, unidade, semente)

    # ------------------------------------------------------------ execução
    def executar(self) -> None:
        try:
            cfg = self._configuracao()
            r = decaimento.simular(cfg)
        except ValueError as erro:
            self.app.status(str(erro), "erro")
            return
        self.resultado = r
        self._mostrar_resultados()
        self.desenhar_vista()
        self.app.status(f"Simulação concluída em {fmt.num(r.tempo_calculo * 1000, 0)} ms "
                        f"(semente {r.semente}).", "ok")

    def nome_amostra(self) -> str:
        iso = self.seletor.iso
        if iso is None:
            return "um isótopo personalizado"
        return iso.nome[0].lower() + iso.nome[1:]

    def metodos(self) -> tuple[str, ...]:
        return tuple(k for k, v in self.vars.items() if v.get())

    def _mostrar_resultados(self) -> None:
        r = self.resultado
        cfg = r.cfg
        nome = NOMES[cfg.unidade]
        linhas = [("Núcleos restantes", f"{fmt.inteiro(r.restantes)} ({fmt.pct(r.fracao_restante)})")]
        aj = r.ajuste
        if aj is not None:
            linhas += [
                ("Meia-vida estimada pelo ajuste", fmt.com_incerteza(aj.meia_vida, aj.sigma_meia_vida, nome)),
                ("Meia-vida usada na simulação", f"{fmt.auto(cfg.meia_vida)} {nome}"),
                ("Diferença relativa", fmt.pct(abs(aj.meia_vida / cfg.meia_vida - 1), 2)),
                ("Coeficiente R² do ajuste", fmt.num(aj.r2, 5)),
            ]
        else:
            linhas.append(("Ajuste", "pontos insuficientes (amostra esgotou cedo)"))
        if r.meia_vida_observada is not None:
            linhas.append(("Amostra chegou à metade em", f"{fmt.auto(r.meia_vida_observada)} {nome}"))
        linhas.append(("Atividade inicial", f"{fmt.auto(r.atividade_inicial_bq)} Bq"))
        linhas.append(("Erro final do Euler / RK4",
                       f"{fmt.pct(r.erro_euler[-1], 2)} / {fmt.sci(r.erro_rk4[-1], 2) if r.erro_rk4[-1] else '0'}"))
        self.resultados.definir(linhas)

    def _cursor(self, x, y, indice):
        unidade = self.resultado.cfg.unidade
        if self.vista == "Linearização":
            return f"t = {fmt.auto(x)} {unidade}    {'ln N' if indice == 0 else 'resíduo'} = {fmt.num(y, 3)}"
        if self.vista == "Erro numérico":
            return f"t = {fmt.auto(x)} {unidade}    erro = {fmt.auto(y, 3)}"
        if self.vista == "Atividade":
            return f"t = {fmt.auto(x)} {unidade}    A = {fmt.auto(y)}"
        return f"t = {fmt.auto(x)} {unidade}    N = {fmt.auto(y)}"

    def _desenhos(self):
        r, metodos, log = self.resultado, self.metodos(), self.var_log.get()
        amostra = self.nome_amostra()
        n0 = fmt.inteiro(r.cfg.n0)
        return {
            "Curva N(t)": (lambda fig, p: figuras.simulacao_n(fig, r, p, metodos, log),
                           f"Decaimento de {n0} núcleos de {amostra}"),
            "Atividade": (lambda fig, p: figuras.simulacao_atividade(fig, r, p, log),
                          f"Atividade da amostra de {amostra} ao longo do tempo"),
            "Linearização": (lambda fig, p: figuras.simulacao_linearizacao(fig, r, p),
                             "Logaritmo de N em função do tempo, com a reta ajustada e os resíduos"),
            "Erro numérico": (lambda fig, p: figuras.simulacao_erro(fig, r, p),
                              "Erro relativo dos métodos numéricos em relação à solução exata"),
        }

    def desenhar_vista(self) -> None:
        if self.resultado is None:
            return
        fonte = fonte_padrao(self.resultado.semente)
        if self.vista == "Tabela":
            colunas, linhas = self._tabela()
            self.folha.tabela_dados(colunas, linhas, "Valores calculados em cada passo", fonte)
            return
        desenho, titulo = self._desenhos()[self.vista]
        self.folha.figura(desenho, titulo, fonte, self._cursor)

    def _tabela(self, maximo: int | None = None):
        r = self.resultado
        u = r.cfg.unidade
        colunas = [f"t ({u})", "N estocástico", "N analítico", "N Euler", "N RK4", f"Atividade (por {u})"]
        indices = range(len(r.t)) if maximo is None else np.unique(np.linspace(0, len(r.t) - 1, maximo).astype(int))
        linhas = [[fmt.auto(r.t[i]), fmt.inteiro(r.estocastico[i]), fmt.num(r.analitico[i], 2),
                   fmt.num(r.euler[i], 2), fmt.num(r.rk4[i], 2), fmt.auto(r.atividade_teorica[i])]
                  for i in indices]
        return colunas, linhas

    # ------------------------------------------------------------ exportação
    def _parametros(self) -> list[tuple[str, str]]:
        cfg = self.resultado.cfg
        nome = NOMES[cfg.unidade]
        return [("Amostra", self.nome_amostra()), ("Núcleos iniciais, N₀", fmt.inteiro(cfg.n0)),
                ("Meia-vida, t½", f"{fmt.auto(cfg.meia_vida)} {nome}"),
                ("Constante λ", f"{fmt.auto(cfg.lam)} {cfg.unidade}⁻¹"),
                ("Duração", f"{fmt.auto(cfg.duracao)} {nome}"), ("Passos", fmt.inteiro(cfg.passos)),
                ("Δt e λΔt", f"{fmt.auto(cfg.dt)} {nome}; {fmt.auto(cfg.lam_dt)}"),
                ("Probabilidade por passo, p", fmt.auto(cfg.p)),
                ("Semente", str(self.resultado.semente))]

    def dados_csv(self):
        if self.resultado is None:
            return None
        r = self.resultado
        u = r.cfg.unidade
        cabecalho = [f"t ({NOMES[u]})", "N estocastico", "N analitico", "N Euler", "N RK4",
                     f"Atividade teorica (por {u})"]
        linhas = [[float(r.t[i]), int(r.estocastico[i]), float(r.analitico[i]), float(r.euler[i]),
                   float(r.rk4[i]), float(r.atividade_teorica[i])] for i in range(len(r.t))]
        return cabecalho, linhas, self._parametros()

    def secao_relatorio(self) -> Secao | None:
        if self.resultado is None:
            return None
        r = self.resultado
        fonte = fonte_padrao(r.semente)
        desenhos = self._desenhos()
        figs = [FiguraRelatorio(titulo, fonte, desenho) for chave, (desenho, titulo) in desenhos.items()
                if chave in ("Curva N(t)", "Linearização", "Erro numérico")]
        colunas, linhas = self._tabela(maximo=21)
        aj = r.ajuste
        texto = [
            f"Simulação do decaimento de {fmt.inteiro(r.cfg.n0)} núcleos de {self.nome_amostra()}. "
            "Em cada passo, o número de núcleos que sobrevive foi sorteado de uma distribuição binomial "
            "com probabilidade e^(−λΔt), o que reproduz exatamente o processo físico nos instantes amostrados. "
            "A curva sorteada é comparada com a solução analítica e com os métodos de Euler e Runge–Kutta."
        ]
        if aj is not None:
            texto.append(
                f"O ajuste por mínimos quadrados ponderados de ln N contra o tempo estimou a meia-vida em "
                f"{fmt.com_incerteza(aj.meia_vida, aj.sigma_meia_vida, NOMES[r.cfg.unidade])}, "
                f"diferença de {fmt.pct(abs(aj.meia_vida / r.cfg.meia_vida - 1), 2)} em relação ao valor usado.")
        return Secao("Simulação de um nuclídeo", texto, self._parametros(), self.resultados_texto(),
                     figs, [TabelaRelatorio("Valores calculados ao longo da simulação", fonte, colunas, linhas)])

    def resultados_texto(self) -> list[tuple[str, str]]:
        linhas = []
        r = self.resultado
        aj = r.ajuste
        nome = NOMES[r.cfg.unidade]
        linhas.append(("Núcleos restantes", f"{fmt.inteiro(r.restantes)} ({fmt.pct(r.fracao_restante)})"))
        if aj is not None:
            linhas += [("Meia-vida estimada", fmt.com_incerteza(aj.meia_vida, aj.sigma_meia_vida, nome)),
                       ("Constante λ estimada", f"{fmt.com_incerteza(aj.lam, aj.sigma_lam)} {r.cfg.unidade}⁻¹"),
                       ("R² do ajuste", fmt.num(aj.r2, 5))]
        linhas += [("Erro final do Euler", fmt.pct(r.erro_euler[-1], 3)),
                   ("Erro final do RK4", fmt.sci(r.erro_rk4[-1], 2) if r.erro_rk4[-1] else "0"),
                   ("Atividade inicial", f"{fmt.auto(r.atividade_inicial_bq)} Bq")]
        return linhas

    def tema_extra(self) -> None:
        self.seletor.tema_mudou()
