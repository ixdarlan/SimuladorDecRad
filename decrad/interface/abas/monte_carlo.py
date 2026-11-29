"""Aba Monte Carlo: muitas repetições do mesmo experimento e a estatística das flutuações."""
from __future__ import annotations

import math
import tkinter as tk

from ... import formatacao as fmt
from ...exportacao.relatorio import FiguraRelatorio, Secao
from ...fisica import montecarlo
from ...fisica.decaimento import Configuracao
from ...fisica.isotopos import Isotopo
from ...fisica.unidades import NOMES, converter
from ...graficos import figuras
from ..widgets import Campo, Grupo, SeletorIsotopo, botao, caixa, deslizante, rotulo
from .base import PADX, Aba, fonte_padrao


class AbaMonteCarlo(Aba):
    nome = "Monte Carlo"
    vistas = ["Trajetórias", "Meia-vida estimada", "Distribuição de N(t)", "Flutuação e N₀"]
    arquivo_padrao = "monte-carlo"

    def montar(self) -> None:
        c = self.esquerda
        self.resultado: montecarlo.ResultadoMonteCarlo | None = None
        self.escala: montecarlo.EscalaFlutuacao | None = None

        g = Grupo(c, "Isótopo")
        g.pack(fill="x", padx=PADX, pady=(18, 0))
        self.seletor = SeletorIsotopo(g.corpo, self._isotopo_escolhido, padrao="I-131")
        self.seletor.pack(fill="x")
        self.campo_t12 = Campo(g.corpo, "Meia-vida, t½", "8,0252", unidade="d",
                               ao_editar=self._meia_vida_editada, ao_confirmar=self.executar)
        self.campo_t12.pack(fill="x", pady=(12, 0))

        g = Grupo(c, "Experimento")
        g.pack(**self.grupo_padx())
        self.campo_n0 = Campo(g.corpo, "Núcleos iniciais em cada repetição, N₀", "1000", ao_confirmar=self.executar)
        self.campo_n0.pack(fill="x")
        self.campo_duracao = Campo(g.corpo, "Duração", "40", unidade="d", ao_confirmar=self.executar)
        self.campo_duracao.pack(fill="x", pady=(10, 0))
        self.campo_passos = Campo(g.corpo, "Número de passos", "80", ao_confirmar=self.executar)
        self.campo_passos.pack(fill="x", pady=(10, 0))
        self.campo_rep = Campo(g.corpo, "Repetições", "500", dica="De 10 a 10.000.", ao_confirmar=self.executar)
        self.campo_rep.pack(fill="x", pady=(10, 0))

        g = Grupo(c, "Instante analisado", "Usado na distribuição de N(t) e no estudo da flutuação com N₀.")
        g.pack(**self.grupo_padx())
        self.rotulo_instante = rotulo(g.corpo, "", 13)
        self.rotulo_instante.pack(fill="x")
        self.instante = deslizante(g.corpo, 0, 1, 100, self._instante_mudou)
        self.instante.set(0.2)
        self.instante.pack(fill="x", pady=(6, 0))

        g = Grupo(c, "No gráfico")
        g.pack(**self.grupo_padx())
        self.var_log = tk.BooleanVar(value=False)
        caixa(g.corpo, "Eixo vertical logarítmico", self.var_log, self.desenhar_vista).pack(anchor="w")

        g = Grupo(c, "Semente aleatória")
        g.pack(**self.grupo_padx())
        self.campo_semente = Campo(g.corpo, "Semente (opcional)", "", ao_confirmar=self.executar)
        self.campo_semente.pack(fill="x")

        botao(c, "Executar repetições", self.executar, primario=True).pack(fill="x", padx=PADX, pady=(22, 26))
        self.acoes_padrao()
        self.folha.mensagem("Cada repetição sorteia uma amostra nova com os mesmos parâmetros.\n"
                            "Clique em Executar repetições para ver como os resultados variam.")

    # ------------------------------------------------------------ entrada
    def _isotopo_escolhido(self, iso: Isotopo | None) -> None:
        if iso is None:
            return
        self.campo_t12.definir(fmt.entrada(iso.meia_vida))
        self.campo_t12.definir_unidade(iso.unidade)
        self.campo_duracao.definir(fmt.entrada(5 * iso.meia_vida))
        self.campo_duracao.definir_unidade(iso.unidade)
        self.executar()

    def _meia_vida_editada(self) -> None:
        iso = self.seletor.iso
        try:
            valor = fmt.ler_numero(self.campo_t12.texto)
        except ValueError:
            return
        if iso and self.campo_t12.unidade == iso.unidade and math.isclose(valor, iso.meia_vida, rel_tol=1e-9):
            return
        self.seletor.personalizar(f"t½ {fmt.auto(valor, 3)} {self.campo_t12.unidade}")

    def _configuracao(self) -> tuple[Configuracao, int]:
        unidade = self.campo_duracao.unidade
        t12 = self.campo_t12.numero("meia-vida")
        if t12 <= 0:
            raise ValueError("A meia-vida precisa ser maior que zero.")
        cfg = Configuracao(
            self.campo_n0.numero("núcleos iniciais", inteiro=True),
            converter(t12, self.campo_t12.unidade, unidade),
            self.campo_duracao.numero("duração"),
            self.campo_passos.numero("número de passos", inteiro=True),
            unidade,
            self.campo_semente.numero("semente", inteiro=True, vazio_ok=True),
        )
        return cfg, self.campo_rep.numero("repetições", inteiro=True)

    def _indice(self) -> int:
        r = self.resultado
        return int(round(self.instante.get() * r.cfg.passos)) if r else 0

    def _instante_mudou(self, _valor=None) -> None:
        if self.resultado is None:
            return
        i = max(1, self._indice())
        r = self.resultado
        self.rotulo_instante.configure(text=f"t = {fmt.auto(r.t[i])} {NOMES[r.cfg.unidade]} (passo {i})")
        self.escala = None
        self._mostrar_resultados()
        if self.vista in ("Distribuição de N(t)", "Flutuação e N₀"):
            self.desenhar_vista()

    # ------------------------------------------------------------ execução
    def executar(self) -> None:
        try:
            cfg, repeticoes = self._configuracao()
            self.app.status(f"Executando {fmt.inteiro(repeticoes)} repetições...", "info")
            self.update_idletasks()
            r = montecarlo.monte_carlo(cfg, repeticoes)
        except ValueError as erro:
            self.app.status(str(erro), "erro")
            return
        self.resultado = r
        self.escala = None
        self._instante_mudou()
        self.desenhar_vista()
        self.app.status(f"{fmt.inteiro(repeticoes)} repetições em {fmt.num(r.tempo_calculo * 1000, 0)} ms "
                        f"(semente {r.semente}).", "ok")

    def _escala(self) -> montecarlo.EscalaFlutuacao:
        if self.escala is None:
            r = self.resultado
            i = max(1, self._indice())
            self.escala = montecarlo.escala_flutuacao(r.cfg.meia_vida, float(r.t[i]),
                                                      min(r.repeticoes, 2000), semente=r.semente)
        return self.escala

    def _mostrar_resultados(self) -> None:
        r = self.resultado
        nome = NOMES[r.cfg.unidade]
        i = max(1, self._indice())
        baixo, alto = r.ic95
        contem = baixo <= r.cfg.meia_vida <= alto
        linhas = [
            ("Repetições válidas", f"{fmt.inteiro(r.meias_vidas.size)} de {fmt.inteiro(r.repeticoes)}"),
            ("Meia-vida média (± erro padrão)", fmt.com_incerteza(r.media_meia_vida, r.erro_padrao, nome)),
            ("Intervalo de 95 % da média", f"{fmt.auto(baixo)} a {fmt.auto(alto)} {nome}"),
            ("O valor verdadeiro está no intervalo?", "sim" if contem else "não (veja a seção 7 da Teoria)"),
            ("Desvio-padrão entre repetições", f"{fmt.auto(r.desvio_meia_vida)} {nome}"),
            (f"Desvio relativo de N em t = {fmt.auto(r.t[i])}",
             f"{fmt.pct(r.cv_observado(i), 2)} (teoria {fmt.pct(r.cv_teorico(i), 2)})"),
        ]
        self.resultados.definir(linhas)

    def _desenhos(self):
        r, log, i = self.resultado, self.var_log.get(), max(1, self._indice())
        nome = self.nome_amostra()
        return {
            "Trajetórias": (lambda fig, p: figuras.mc_envelope(fig, r, p, log),
                            f"{fmt.inteiro(r.repeticoes)} repetições do decaimento de {fmt.inteiro(r.cfg.n0)} "
                            f"núcleos de {nome}"),
            "Meia-vida estimada": (lambda fig, p: figuras.mc_meias_vidas(fig, r, p),
                                   "Distribuição da meia-vida estimada pelo ajuste em cada repetição"),
            "Distribuição de N(t)": (lambda fig, p: figuras.mc_distribuicao(fig, r, i, p),
                                     "Distribuição do número de núcleos restantes no instante escolhido"),
            "Flutuação e N₀": (lambda fig, p: figuras.mc_escala(fig, self._escala(), p),
                               "Desvio relativo de N(t) em função do tamanho da amostra"),
        }

    def nome_amostra(self) -> str:
        iso = self.seletor.iso
        return iso.nome[0].lower() + iso.nome[1:] if iso else "um isótopo personalizado"

    def _cursor(self, x, y, _indice):
        u = self.resultado.cfg.unidade
        if self.vista == "Trajetórias":
            return f"t = {fmt.auto(x)} {u}    N = {fmt.auto(y)}"
        if self.vista == "Meia-vida estimada":
            return f"t½ = {fmt.auto(x)} {u}"
        if self.vista == "Distribuição de N(t)":
            return f"N = {fmt.auto(x)}    probabilidade = {fmt.auto(y, 3)}"
        return f"N₀ = {fmt.auto(x)}    desvio relativo = {fmt.pct(y, 2)}"

    def desenhar_vista(self) -> None:
        if self.resultado is None:
            return
        desenho, titulo = self._desenhos()[self.vista]
        self.folha.figura(desenho, titulo, fonte_padrao(self.resultado.semente), self._cursor)

    # ------------------------------------------------------------ exportação
    def _parametros(self):
        r = self.resultado
        nome = NOMES[r.cfg.unidade]
        return [("Amostra", self.nome_amostra()), ("Núcleos iniciais por repetição", fmt.inteiro(r.cfg.n0)),
                ("Meia-vida", f"{fmt.auto(r.cfg.meia_vida)} {nome}"),
                ("Duração", f"{fmt.auto(r.cfg.duracao)} {nome}"), ("Passos", fmt.inteiro(r.cfg.passos)),
                ("Repetições", fmt.inteiro(r.repeticoes)), ("Semente", str(r.semente))]

    def dados_csv(self):
        r = self.resultado
        if r is None:
            return None
        baixo, alto = r.faixa95
        cabecalho = [f"t ({NOMES[r.cfg.unidade]})", "media", "desvio padrao", "percentil 2,5", "percentil 97,5",
                     "analitico"]
        linhas = [[float(r.t[k]), float(r.media[k]), float(r.desvio[k]), float(baixo[k]), float(alto[k]),
                   float(r.analitico[k])] for k in range(len(r.t))]
        return cabecalho, linhas, self._parametros()

    def secao_relatorio(self) -> Secao | None:
        r = self.resultado
        if r is None:
            return None
        fonte = fonte_padrao(r.semente)
        figs = [FiguraRelatorio(titulo, fonte, desenho) for desenho, titulo in self._desenhos().values()]
        texto = [
            f"O mesmo experimento foi repetido {fmt.inteiro(r.repeticoes)} vezes. Em cada repetição a meia-vida "
            "foi estimada pelo ajuste de ln N contra o tempo. A dispersão dessas estimativas mostra quanto um "
            "único experimento pode se afastar do valor verdadeiro só por causa do acaso.",
            "A última figura confirma que o desvio relativo cai com a raiz quadrada do número inicial de núcleos, "
            "como prevê o modelo binomial.",
        ]
        return Secao("Análise de Monte Carlo", texto, self._parametros(),
                     [(a, b) for a, b in self._linhas_resultado()], figs)

    def _linhas_resultado(self):
        r = self.resultado
        nome = NOMES[r.cfg.unidade]
        baixo, alto = r.ic95
        esc = self._escala()
        return [("Meia-vida média", fmt.com_incerteza(r.media_meia_vida, r.erro_padrao, nome)),
                ("Intervalo de 95 %", f"{fmt.auto(baixo)} a {fmt.auto(alto)} {nome}"),
                ("Desvio-padrão entre repetições", f"{fmt.auto(r.desvio_meia_vida)} {nome}"),
                ("Inclinação de log(desvio relativo) × log(N₀)", f"{fmt.num(esc.inclinacao, 3)} (teoria −0,5)")]

    def tema_extra(self) -> None:
        self.seletor.tema_mudou()
