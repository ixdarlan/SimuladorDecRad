"""Funções de desenho. Cada uma recebe uma Figure (ou SubFigure) já limpa e devolve os eixos criados."""
from __future__ import annotations

import math

import numpy as np
from matplotlib.lines import Line2D
from matplotlib.patches import FancyArrowPatch, Rectangle

from .. import formatacao as fmt
from ..fisica import cadeias as mod_cadeias
from ..fisica.decaimento import ResultadoSimulacao, analitico
from ..fisica.estatistica import pdf_normal, pmf_binomial
from ..fisica.isotopos import MODOS, Isotopo
from ..fisica.montecarlo import EscalaFlutuacao, ResultadoMonteCarlo
from ..fisica.unidades import NOMES, SINGULAR
from .estilo import FAMILIA, KARLSRUHE, legenda, papel_milimetrado

POUCOS_PONTOS = 120


def _rotulo_tempo(unidade: str) -> str:
    return f"Tempo ({NOMES[unidade]})"


def _construcao(ax, x: float, y: float, p: dict, texto: str, cor: str | None = None) -> None:
    """Linhas de construção até os eixos, como num gráfico traçado à mão."""
    cor = cor or p["destaque"]
    x0, _ = ax.get_xlim()
    y0, _ = ax.get_ylim()
    estilo = dict(color=cor, linewidth=0.9, linestyle=(0, (2.5, 2.5)), zorder=4)
    ax.vlines(x, y0, y, **estilo)
    ax.hlines(y, x0, x, **estilo)
    ax.plot([x], [y], marker="o", markersize=5, markerfacecolor=p["papel"],
            markeredgecolor=cor, markeredgewidth=1.3, zorder=6)
    ax.annotate(texto, (x, y), xytext=(9, 7), textcoords="offset points", color=cor,
                fontsize=8.5, zorder=6,
                bbox=dict(boxstyle="square,pad=0.25", facecolor=p["papel"], edgecolor="none", alpha=0.85))


def _limites_y(ax, series, log: bool, n_ref: float, folga: float = 1.06) -> None:
    """Limites do eixo y; ``folga`` reserva espaço acima das curvas para a legenda."""
    valores = np.concatenate([np.asarray(s, float).ravel() for s in series]) if series else np.array([n_ref])
    valores = valores[np.isfinite(valores)]
    topo = max(valores.max() if valores.size else n_ref, n_ref)
    if log:
        positivos = valores[valores > 0]
        baixo = max(positivos.min() * 0.6, 0.5) if positivos.size else 0.5
        decadas = np.log10(topo / baixo) if topo > baixo else 1
        ax.set_ylim(baixo, topo * 10 ** (decadas * (folga - 1) + 0.25))
    else:
        baixo = min(0.0, valores.min() * 1.08) if valores.size else 0.0
        ax.set_ylim(baixo, topo * folga)


def _dados(ax, t, y, p, rotulo, cor=None, tamanho=3.4, alfa=1.0):
    cor = cor or p["dados"]
    if len(t) <= POUCOS_PONTOS:
        ax.plot(t, y, linestyle="none", marker="o", markersize=tamanho, color=cor,
                alpha=alfa, label=rotulo, zorder=3)
    else:
        ax.plot(t, y, color=cor, linewidth=1.1, alpha=alfa, label=rotulo, zorder=3)


# ------------------------------------------------------------------ simulação simples

def simulacao_n(fig, r: ResultadoSimulacao, p: dict, metodos=("estocastico", "analitico"),
                log: bool = False):
    ax = fig.add_subplot(111)
    cfg = r.cfg
    if log:
        ax.set_yscale("log", nonpositive="mask")
    denso = np.linspace(0, cfg.duracao, 600)
    poucos = len(r.t) <= 40
    mostradas = []
    if "analitico" in metodos:
        curva = analitico(cfg.n0, cfg.lam, denso)
        ax.plot(denso, curva, color=p["teoria"], linewidth=1.7, label="Solução analítica", zorder=2)
        mostradas.append(curva)
    if "euler" in metodos:
        ax.plot(r.t, r.euler, color=p["metodo1"], linestyle=(0, (6, 3)), linewidth=1.3,
                marker="s" if poucos else None, markersize=3, label="Euler explícito", zorder=3)
        mostradas.append(r.euler)
    if "rk4" in metodos:
        ax.plot(r.t, r.rk4, color=p["metodo2"], linestyle=(0, (1, 2.2)), linewidth=2.0,
                marker="^" if poucos else None, markersize=3.4, label="Runge–Kutta de 4ª ordem", zorder=3)
        mostradas.append(r.rk4)
    if "estocastico" in metodos:
        _dados(ax, r.t, r.estocastico, p, "Simulação estocástica")
        mostradas.append(r.estocastico)
    ax.set_xlim(0, cfg.duracao)
    _limites_y(ax, mostradas, log, cfg.n0)
    ax.set_xlabel(_rotulo_tempo(cfg.unidade))
    ax.set_ylabel("Núcleos remanescentes, N")
    papel_milimetrado(ax, p, logy=log)
    if cfg.meia_vida <= cfg.duracao:
        _construcao(ax, cfg.meia_vida, cfg.n0 / 2, p, f"t½ = {fmt.auto(cfg.meia_vida)} {NOMES[cfg.unidade]}")
    legenda(ax, loc="upper right")
    return [ax]


def simulacao_atividade(fig, r: ResultadoSimulacao, p: dict, log: bool = False):
    ax = fig.add_subplot(111)
    cfg = r.cfg
    if log:
        ax.set_yscale("log", nonpositive="mask")
    meio, contagem = r.atividade_empirica
    denso = np.linspace(0, cfg.duracao, 600)
    teorica = cfg.lam * analitico(cfg.n0, cfg.lam, denso)
    ax.plot(denso, teorica, color=p["teoria"], linewidth=1.7, label="A = λ·N₀·e^(−λt)", zorder=2)
    ax.plot(meio, contagem, linestyle="none", marker="o", markersize=2.8 if len(meio) > 60 else 3.6,
            color=p["dados"], label="Decaimentos contados por passo ÷ Δt", zorder=3)
    ax.set_xlim(0, cfg.duracao)
    _limites_y(ax, [teorica, contagem], log, teorica[0])
    ax.set_xlabel(_rotulo_tempo(cfg.unidade))
    ax.set_ylabel(f"Atividade (decaimentos por {SINGULAR[cfg.unidade]})")
    papel_milimetrado(ax, p, logy=log)
    legenda(ax, loc="upper right")
    return [ax]


def simulacao_linearizacao(fig, r: ResultadoSimulacao, p: dict):
    cfg = r.cfg
    grade = fig.add_gridspec(2, 1, height_ratios=[3, 1.2], hspace=0.06)
    ax = fig.add_subplot(grade[0])
    ax_res = fig.add_subplot(grade[1], sharex=ax)
    validos = r.estocastico > 0
    t, ln_n = r.t[validos], np.log(r.estocastico[validos].astype(float))
    _dados(ax, t, ln_n, p, "ln N da simulação")
    aj = r.ajuste
    if aj is not None:
        denso = np.linspace(0, cfg.duracao, 300)
        ax.plot(denso, aj.reta(denso), color=p["teoria"], linewidth=1.5, zorder=2,
                label=f"Reta ajustada: ln N = {fmt.num(aj.intercepto, 3)} − {fmt.auto(aj.lam)}·t")
        texto = (f"λ ajustado = {fmt.com_incerteza(aj.lam, aj.sigma_lam)} {cfg.unidade}⁻¹\n"
                 f"t½ = {fmt.com_incerteza(aj.meia_vida, aj.sigma_meia_vida)} {NOMES[cfg.unidade]}\n"
                 f"R² = {fmt.num(aj.r2, 5)}")
        ax.text(0.98, 0.70, texto, transform=ax.transAxes, ha="right", va="top", fontsize=8.5,
                linespacing=1.5, bbox=dict(boxstyle="square,pad=0.5", facecolor=p["papel"],
                                           edgecolor=p["linha"], linewidth=0.8))
        residuo = ln_n - aj.reta(t)
        ax_res.axhline(0, color=p["teoria"], linewidth=1.0)
        _dados(ax_res, t, residuo, p, None, tamanho=2.6)
        limite = max(abs(residuo).max() * 1.3, 1e-6)
        ax_res.set_ylim(-limite, limite)
    ax.set_xlim(0, cfg.duracao)
    ax.set_ylabel("ln N")
    ax_res.set_ylabel("Resíduo")
    ax_res.set_xlabel(_rotulo_tempo(cfg.unidade))
    for eixo in (ax, ax_res):
        papel_milimetrado(eixo, p)
    ax.tick_params(labelbottom=False)
    legenda(ax, loc="upper right")
    return [ax, ax_res]


def simulacao_erro(fig, r: ResultadoSimulacao, p: dict):
    ax = fig.add_subplot(111)
    ax.set_yscale("log", nonpositive="mask")
    cfg = r.cfg
    todos = []
    for serie, cor, estilo, nome in ((r.erro_euler, p["metodo1"], (0, (6, 3)), "Euler explícito"),
                                     (r.erro_rk4, p["metodo2"], "-", "Runge–Kutta de 4ª ordem")):
        e = serie[1:]
        t = r.t[1:]
        ok = np.isfinite(e) & (e > 0)
        if ok.any():
            final = e[ok][-1]
            ax.plot(t[ok], e[ok], color=cor, linestyle=estilo, linewidth=1.6,
                    label=f"{nome} (erro final {fmt.pct(final, 2) if final >= 1e-4 else fmt.sci(final, 2)})")
            todos.append(e[ok])
    ax.set_xlim(0, cfg.duracao)
    if todos:
        juntos = np.concatenate(todos)
        ax.set_ylim(max(juntos.min() * 0.3, 1e-17), juntos.max() * 5)
    ax.set_xlabel(_rotulo_tempo(cfg.unidade))
    ax.set_ylabel("Erro relativo  |N − N_exato| / N_exato")
    papel_milimetrado(ax, p, logy=True)
    ax.text(0.02, 0.04, f"λΔt = {fmt.auto(cfg.lam_dt)}", transform=ax.transAxes, fontsize=8.5,
            color=p["tinta2"])
    legenda(ax, loc="lower right")
    return [ax]


# ------------------------------------------------------------------ Monte Carlo

def mc_envelope(fig, mc: ResultadoMonteCarlo, p: dict, log: bool = False, individuais: int = 30):
    ax = fig.add_subplot(111)
    if log:
        ax.set_yscale("log", nonpositive="mask")
    t = mc.t
    k = min(individuais, mc.repeticoes)
    for i, linha in enumerate(mc.trajetorias[:k]):
        ax.plot(t, linha, color=p["dados"], linewidth=0.6, alpha=0.2, zorder=1,
                label=f"Trajetórias individuais ({k} de {fmt.inteiro(mc.repeticoes)})" if i == 0 else None)
    baixo, alto = mc.faixa95
    ax.fill_between(t, baixo, alto, color=p["dados"], alpha=0.10, linewidth=0, zorder=1,
                    label="Faixa com 95 % das trajetórias")
    ax.fill_between(t, mc.media - mc.desvio, mc.media + mc.desvio, color=p["dados"], alpha=0.22,
                    linewidth=0, zorder=2, label="Média ± 1 desvio-padrão")
    ax.plot(t, mc.media, color=p["dados"], linewidth=1.7, zorder=3, label="Média das repetições")
    ax.plot(t, mc.analitico, color=p["teoria"], linewidth=1.3, linestyle=(0, (5, 3)), zorder=4,
            label="Solução analítica")
    ax.set_xlim(0, mc.cfg.duracao)
    _limites_y(ax, [alto, baixo], log, mc.cfg.n0)
    ax.set_xlabel(_rotulo_tempo(mc.cfg.unidade))
    ax.set_ylabel("Núcleos remanescentes, N")
    papel_milimetrado(ax, p, logy=log)
    legenda(ax, loc="upper right")
    return [ax]


def mc_meias_vidas(fig, mc: ResultadoMonteCarlo, p: dict):
    ax = fig.add_subplot(111)
    mv = mc.meias_vidas
    nome = NOMES[mc.cfg.unidade]
    if mv.size < 2:
        ax.text(0.5, 0.5, "Poucas repetições válidas para o histograma.", ha="center", transform=ax.transAxes)
        return [ax]
    caixas = int(np.clip(np.sqrt(mv.size), 10, 45))
    ax.hist(mv, bins=caixas, density=True, color=p["dados"], alpha=0.25, edgecolor=p["dados"],
            linewidth=0.7, label=f"Meias-vidas estimadas ({fmt.inteiro(mv.size)} ajustes)", zorder=2)
    x = np.linspace(mv.min(), mv.max(), 300)
    ax.plot(x, pdf_normal(x, mv.mean(), mv.std(ddof=1)), color=p["teoria"], linewidth=1.5, zorder=3,
            label="Normal com a mesma média e desvio")
    ax.axvline(mc.cfg.meia_vida, color=p["destaque"], linewidth=1.5, zorder=4,
               label=f"Valor verdadeiro: {fmt.auto(mc.cfg.meia_vida)} {nome}")
    ax.axvline(mc.media_meia_vida, color=p["dados"], linewidth=1.3, linestyle=(0, (5, 3)), zorder=4,
               label=f"Média: {fmt.com_incerteza(mc.media_meia_vida, mc.erro_padrao)} {nome}")
    ax.set_xlabel(f"Meia-vida estimada pelo ajuste ({nome})")
    ax.set_ylabel("Densidade de probabilidade")
    papel_milimetrado(ax, p)
    legenda(ax, loc="upper right")
    return [ax]


def mc_distribuicao(fig, mc: ResultadoMonteCarlo, indice: int, p: dict):
    ax = fig.add_subplot(111)
    valores = mc.trajetorias[:, indice]
    n0, q = mc.cfg.n0, mc.q(indice)
    media, desvio = n0 * q, math.sqrt(n0 * q * (1 - q))
    instante = f"{fmt.auto(mc.t[indice])} {NOMES[mc.cfg.unidade]}"
    if desvio < 12:
        k = np.arange(max(0, valores.min() - 2), valores.max() + 3)
        ax.hist(valores, bins=np.arange(k[0] - 0.5, k[-1] + 1.5), density=True, color=p["dados"],
                alpha=0.25, edgecolor=p["dados"], linewidth=0.7, label="Simulação", zorder=2)
        pmf = pmf_binomial(n0, q, k)
        ax.vlines(k, 0, pmf, color=p["teoria"], linewidth=1.2, zorder=3)
        ax.plot(k, pmf, linestyle="none", marker="o", markersize=4, color=p["teoria"], zorder=3,
                label="Binomial(N₀, q), exata")
    else:
        ax.hist(valores, bins=int(np.clip(np.sqrt(valores.size), 12, 45)), density=True, color=p["dados"],
                alpha=0.25, edgecolor=p["dados"], linewidth=0.7, label="Simulação", zorder=2)
        x = np.linspace(media - 4.5 * desvio, media + 4.5 * desvio, 300)
        ax.plot(x, pdf_normal(x, media, desvio), color=p["teoria"], linewidth=1.6, zorder=3,
                label="Aproximação normal da binomial")
    ax.axvline(media, color=p["destaque"], linewidth=1.2, linestyle=(0, (5, 3)),
               label=f"N₀·q = {fmt.auto(media)}")
    ax.set_xlabel(f"Núcleos remanescentes em t = {instante}")
    ax.set_ylabel("Probabilidade")
    papel_milimetrado(ax, p)
    legenda(ax, loc="upper right")
    return [ax]


def mc_escala(fig, esc: EscalaFlutuacao, p: dict):
    ax = fig.add_subplot(111)
    ax.set_xscale("log")
    ax.set_yscale("log")
    ax.plot(esc.n0s, esc.cv_teorico, color=p["teoria"], linewidth=1.6, zorder=2,
            label="Teoria: √[(1 − q) / (N₀·q)]")
    ax.plot(esc.n0s, esc.cv_observado, linestyle="none", marker="o", markersize=5, color=p["dados"],
            zorder=3, label="Simulação")
    ax.text(0.03, 0.06, f"Inclinação ajustada: {fmt.num(esc.inclinacao, 3)}  (teoria: −0,5)",
            transform=ax.transAxes, fontsize=8.5, color=p["tinta2"])
    ax.set_xlabel("Quantidade inicial de núcleos, N₀")
    ax.set_ylabel("Desvio relativo de N(t)  (desvio ÷ média)")
    papel_milimetrado(ax, p, logx=True, logy=True)
    legenda(ax, loc="upper right")
    return [ax]


# ------------------------------------------------------------------ cadeias

def _cores_cadeia(p):
    return [p["dados"], p["filho"], p["final"]]


def _legenda_metodos(ax, p, nomes, metodos):
    cores = _cores_cadeia(p)
    alcas = [Line2D([], [], color=c, linewidth=2.2, label=n) for c, n in zip(cores, nomes)]
    alcas.append(Line2D([], [], color=p["tinta2"], linewidth=1.6, label="Bateman (analítica)"))
    if "estocastico" in metodos:
        alcas.append(Line2D([], [], color=p["tinta2"], linestyle="none", marker="o", markersize=3.5,
                            label="Simulação estocástica"))
    if "rk4" in metodos:
        alcas.append(Line2D([], [], color=p["tinta2"], linestyle=(0, (1, 2)), linewidth=2,
                            label="Runge–Kutta de 4ª ordem"))
    legenda(ax, handles=alcas, loc="upper center", ncol=3, columnspacing=1.6)


def _amostrar(t, y, maximo=160):
    passo = max(1, len(t) // maximo)
    return t[::passo], y[::passo]


def cadeia_populacoes(fig, r, p: dict, nomes, metodos=("estocastico", "analitico"), log: bool = False):
    ax = fig.add_subplot(111)
    if log:
        ax.set_yscale("log", nonpositive="mask")
    cfg = r.cfg
    denso = np.linspace(0, cfg.duracao, 800)
    exata = mod_cadeias.bateman(cfg, denso)
    cores = _cores_cadeia(p)
    for i in range(3):
        ax.plot(denso, exata[:, i], color=cores[i], linewidth=1.6, zorder=4)
        if "estocastico" in metodos:
            ts, ys = _amostrar(r.t, r.estocastico[:, i], 110)
            ax.plot(ts, ys, linestyle="none", marker="o", markersize=2.4, color=cores[i], alpha=0.55, zorder=3)
        if "rk4" in metodos:
            ax.plot(r.t, r.rk4[:, i], color=cores[i], linestyle=(0, (1, 2.4)), linewidth=2.2, alpha=0.9, zorder=5)
    ax.set_xlim(0, cfg.duracao)
    _limites_y(ax, [exata], log, cfg.n0, folga=1.32)
    ax.set_xlabel(_rotulo_tempo(cfg.unidade))
    ax.set_ylabel("Número de núcleos")
    papel_milimetrado(ax, p, logy=log)
    if r.t_max <= cfg.duracao:
        _construcao(ax, r.t_max, r.nb_max, p,
                    f"máximo do filho em {fmt.auto(r.t_max)} {NOMES[cfg.unidade]}", cor=p["filho"])
    _legenda_metodos(ax, p, nomes, metodos)
    return [ax]


def cadeia_atividades(fig, r, p: dict, nomes, metodos=("estocastico", "analitico"), log: bool = False):
    ax = fig.add_subplot(111)
    if log:
        ax.set_yscale("log", nonpositive="mask")
    cfg = r.cfg
    denso = np.linspace(0, cfg.duracao, 800)
    ativ = r.atividades(mod_cadeias.bateman(cfg, denso))
    sorteio = r.atividades(r.estocastico.astype(float))
    cores = _cores_cadeia(p)
    for i in range(2):
        ax.plot(denso, ativ[:, i], color=cores[i], linewidth=1.7, zorder=4, label=f"Atividade de {nomes[i]}")
        if "estocastico" in metodos:
            ts, ys = _amostrar(r.t, sorteio[:, i], 110)
            ax.plot(ts, ys, linestyle="none", marker="o", markersize=2.4, color=cores[i], alpha=0.55, zorder=3)
    ax.set_xlim(0, cfg.duracao)
    _limites_y(ax, [ativ], log, ativ.max())
    ax.set_xlabel(_rotulo_tempo(cfg.unidade))
    ax.set_ylabel(f"Atividade (decaimentos por {SINGULAR[cfg.unidade]})")
    papel_milimetrado(ax, p, logy=log)
    legenda(ax, loc="upper right")
    return [ax]


def cadeia_razao(fig, r, p: dict, nomes):
    ax = fig.add_subplot(111)
    cfg = r.cfg
    denso = np.linspace(0, cfg.duracao, 800)[1:]
    ativ = r.atividades(mod_cadeias.bateman(cfg, denso))
    razao = ativ[:, 1] / ativ[:, 0]
    ax.plot(denso, razao, color=p["filho"], linewidth=1.8, label=f"A({nomes[1]}) ÷ A({nomes[0]})")
    if r.razao_equilibrio is not None:
        ax.axhline(r.razao_equilibrio, color=p["teoria"], linewidth=1.2, linestyle=(0, (5, 3)),
                   label=f"Valor de equilíbrio: b·λB/(λB − λA) = {fmt.num(r.razao_equilibrio, 4)}")
    ax.set_xlim(0, cfg.duracao)
    ax.set_ylim(0, max(razao.max(), r.razao_equilibrio or 0) * 1.12)
    ax.set_xlabel(_rotulo_tempo(cfg.unidade))
    ax.set_ylabel("Razão entre as atividades")
    papel_milimetrado(ax, p)
    legenda(ax, loc="lower right")
    return [ax]


# ------------------------------------------------------------------ calculadora

def calculo(fig, c, p: dict):
    ax = fig.add_subplot(111)
    ax.plot(c.curva_x, c.curva_y, color=p["teoria"], linewidth=1.8, zorder=2)
    ax.set_xlim(0, c.curva_x.max())
    ax.set_ylim(0, c.curva_y.max() * 1.06)
    ax.set_xlabel(c.eixo_x)
    ax.set_ylabel(c.eixo_y)
    papel_milimetrado(ax, p)
    if c.ponto is not None:
        _construcao(ax, c.ponto[0], c.ponto[1], p, c.rotulo_ponto)
    return [ax]


# ------------------------------------------------------------------ células da carta de nuclídeos

def texto_meia_vida(iso: Isotopo) -> str:
    if iso.estavel:
        return "estável"
    return f"{fmt.auto(iso.meia_vida, 3)} {iso.unidade}"


def celula(ax, x: float, y: float, lado: float, iso: Isotopo, p: dict) -> None:
    """Desenha a célula do isótopo como na Carta de Nuclídeos de Karlsruhe."""
    fundo, texto = KARLSRUHE[iso.modo]
    ax.add_patch(Rectangle((x, y), lado, lado, facecolor=fundo, edgecolor=p["tinta"], linewidth=0.9, zorder=2))
    ax.text(x + 0.5 * lado, y + 0.64 * lado, f"{iso.elemento} {iso.rotulo_massa}", ha="center", va="center",
            fontsize=13, fontweight="bold", color=texto, family=FAMILIA, zorder=3)
    ax.text(x + 0.5 * lado, y + 0.36 * lado, texto_meia_vida(iso), ha="center", va="center",
            fontsize=8, color=texto, family=FAMILIA, zorder=3)
    ax.text(x + 0.5 * lado, y + 0.15 * lado, MODOS[iso.modo], ha="center", va="center",
            fontsize=8, color=texto, family=FAMILIA, zorder=3)


def diagrama_cadeia(fig, isos: list[Isotopo], ramificacao: float, p: dict):
    ax = fig.add_subplot(111)
    ax.set_xlim(0, 10)
    ax.set_ylim(0, 2.4)
    ax.set_aspect("equal")
    ax.axis("off")
    lado, xs = 1.8, [0.4, 4.1, 7.8]
    for x, iso in zip(xs, isos):
        celula(ax, x, 0.3, lado, iso, p)
    for i in range(2):
        seta = FancyArrowPatch((xs[i] + lado + 0.12, 1.2), (xs[i + 1] - 0.12, 1.2), arrowstyle="-|>",
                               mutation_scale=14, color=p["tinta"], linewidth=1.2)
        ax.add_patch(seta)
        rotulo = MODOS[isos[i].modo]
        if i == 0 and ramificacao < 1:
            rotulo += f"  ({fmt.pct(ramificacao, 1)})"
        ax.text((xs[i] + lado + xs[i + 1]) / 2, 1.45, rotulo, ha="center", fontsize=9, color=p["tinta"])
    return [ax]
