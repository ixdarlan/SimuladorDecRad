import math

import numpy as np
import pytest

from decrad.fisica import calculadora, cadeias, decaimento, isotopos, montecarlo, unidades
from decrad.fisica.decaimento import Configuracao
from decrad.fisica.estatistica import ajustar_exponencial, ajustar_lote, pmf_binomial

LN2 = math.log(2)


# ---------------------------------------------------------------- unidades e catálogo

def test_conversao_de_unidades():
    assert unidades.converter(1, "d", "h") == pytest.approx(24)
    assert unidades.converter(1, "a", "d") == pytest.approx(365.25)
    assert unidades.unidade_adequada(7200) == "h"


def test_catalogo_coerente():
    for iso in isotopos.ISOTOPOS.values():
        assert iso.meia_vida > 0 and iso.unidade in unidades.SEGUNDOS
        assert iso.modo in isotopos.MODOS
    for cadeia in isotopos.CADEIAS.values():
        assert {cadeia.pai, cadeia.filho, cadeia.final} <= set(isotopos.TODOS)
        assert 0 < cadeia.ramificacao <= 1


# ---------------------------------------------------------------- decaimento simples

def test_estocastico_e_monotono_e_reprodutivel():
    cfg = Configuracao(1000, 5.0, 30.0, 60, semente=123)
    a, b = decaimento.simular(cfg), decaimento.simular(cfg)
    assert a.semente == 123
    assert np.array_equal(a.estocastico, b.estocastico)
    assert a.estocastico[0] == 1000
    assert np.all(np.diff(a.estocastico) <= 0)


def test_media_e_variancia_do_modelo_binomial():
    cfg = Configuracao(10_000, 2.0, 2.0, 4, semente=7)
    mc = montecarlo.monte_carlo(cfg, 4000)
    q = 0.5  # depois de uma meia-vida
    assert mc.media[-1] == pytest.approx(10_000 * q, rel=0.01)
    assert mc.desvio[-1] ** 2 == pytest.approx(10_000 * q * (1 - q), rel=0.1)


def test_amostra_enorme_e_rapida():
    r = decaimento.simular(Configuracao(10**12, 1.0, 10.0, 1000, semente=1))
    assert r.restantes == pytest.approx(10**12 * 2**-10, rel=1e-3)
    assert r.tempo_calculo < 2


def test_meia_vida_observada_proxima_da_teorica():
    r = decaimento.simular(Configuracao(1_000_000, 6.0, 30.0, 300, semente=5))
    assert r.meia_vida_observada == pytest.approx(6.0, rel=0.01)
    assert r.ajuste.meia_vida == pytest.approx(6.0, rel=0.01)


def test_ordem_de_convergencia_euler_e_rk4():
    """Dividir Δt por 2 divide o erro por ~2 no Euler e por ~16 no RK4."""
    def erro_final(metodo, passos):
        cfg = Configuracao(1000, 1.0, 5.0, passos, semente=0)
        r = decaimento.simular(cfg)
        return abs(getattr(r, metodo)[-1] - r.analitico[-1])

    assert erro_final("euler", 100) / erro_final("euler", 200) == pytest.approx(2, rel=0.05)
    assert erro_final("rk4", 20) / erro_final("rk4", 40) == pytest.approx(16, rel=0.1)


def test_euler_instavel_com_passo_grande():
    r = decaimento.simular(Configuracao(1000, 1.0, 20.0, 5, semente=0))  # λΔt ≈ 2,8
    assert r.euler_instavel
    assert r.euler.min() < 0


@pytest.mark.parametrize("cfg, mensagem", [
    (Configuracao(0, 1, 1, 10), "pelo menos 1"),
    (Configuracao(10, 0, 1, 10), "meia-vida"),
    (Configuracao(10, 1, 0, 10), "duração"),
    (Configuracao(10, 1, 1, 0), "passos"),
])
def test_validacao(cfg, mensagem):
    with pytest.raises(ValueError, match=mensagem):
        decaimento.simular(cfg)


# ---------------------------------------------------------------- ajuste e Monte Carlo

def test_ajuste_recupera_lambda_em_dados_exatos():
    t = np.linspace(0, 10, 50)
    ajuste = ajustar_exponencial(t, 1e6 * np.exp(-0.3 * t))
    assert ajuste.lam == pytest.approx(0.3, rel=1e-9)
    assert ajuste.r2 == pytest.approx(1.0)
    assert ajuste.n0 == pytest.approx(1e6)


def test_ajuste_em_lote_igual_ao_individual():
    rng = np.random.default_rng(0)
    t = np.linspace(0, 10, 30)
    matriz = rng.poisson(1000 * np.exp(-0.2 * t), size=(5, 30))
    lote = ajustar_lote(t, matriz)
    individual = [ajustar_exponencial(t, linha).lam for linha in matriz]
    assert np.allclose(lote, individual)


def test_intervalo_de_confianca_contem_valor_verdadeiro():
    mc = montecarlo.monte_carlo(Configuracao(5000, 3.0, 15.0, 60, semente=11), 800)
    baixo, alto = mc.ic95
    assert baixo < 3.0 < alto
    assert mc.cv_observado(20) == pytest.approx(mc.cv_teorico(20), rel=0.15)


def test_flutuacao_cai_com_raiz_de_n0():
    escala = montecarlo.escala_flutuacao(1.0, 1.0, 400, semente=3)
    assert escala.inclinacao == pytest.approx(-0.5, abs=0.06)


def test_limite_de_memoria_do_monte_carlo():
    with pytest.raises(ValueError, match="grande demais"):
        montecarlo.monte_carlo(Configuracao(100, 1, 1, 5000), 1000)


def test_pmf_binomial_soma_um():
    k = np.arange(0, 51)
    assert pmf_binomial(50, 0.3, k).sum() == pytest.approx(1.0)


# ---------------------------------------------------------------- cadeias

def _cadeia(**kw):
    base = dict(n0=100_000, meia_vida_pai=10.0, meia_vida_filho=1.0, ramificacao=1.0,
                duracao=30.0, passos=300, unidade="d", semente=2)
    base.update(kw)
    return cadeias.ConfigCadeia(**base)


def test_bateman_conserva_nucleos_e_bate_com_rk4():
    r = cadeias.simular_cadeia(_cadeia())
    assert np.allclose(r.analitico.sum(axis=1), 100_000)
    assert np.all(r.estocastico.sum(axis=1) == 100_000)
    assert r.erro_rk4_max < 1e-6


def test_tempo_do_maximo_do_filho():
    r = cadeias.simular_cadeia(_cadeia())
    densa = cadeias.bateman(r.cfg, np.linspace(0, 30, 300_001))
    t_numerico = np.linspace(0, 30, 300_001)[densa[:, 1].argmax()]
    assert r.t_max == pytest.approx(t_numerico, abs=1e-3)


def test_estocastico_da_cadeia_segue_a_media():
    cfg = _cadeia(n0=10**9, ramificacao=0.876)
    r = cadeias.simular_cadeia(cfg)
    assert np.allclose(r.estocastico[:, :2], r.analitico[:, :2], rtol=1e-3, atol=200)


def test_classificacao_dos_equilibrios():
    assert cadeias.classificar(28.91 * 365.25, 64.05 / 24) == "secular"
    assert cadeias.classificar(65.976, 6.0067) == "transiente"
    assert cadeias.classificar(5.012, 138.376) == "sem_equilibrio"


def test_razao_no_equilibrio_transiente():
    cfg = _cadeia(ramificacao=0.876, duracao=200.0, passos=2000)
    r = cadeias.simular_cadeia(cfg)
    ativ = r.atividades(r.analitico)
    assert ativ[-1, 1] / ativ[-1, 0] == pytest.approx(r.razao_equilibrio, rel=1e-4)


# ---------------------------------------------------------------- calculadora

def test_datacao_com_carbono14():
    c = calculadora.idade(25.0, 0.0, 5730.0, "a")
    assert c.valor == pytest.approx(2 * 5730.0)


def test_incerteza_da_datacao():
    c = calculadora.idade(50.0, 1.0, 5730.0, "a")
    lam = LN2 / 5730
    assert c.incerteza == pytest.approx(0.01 / (lam * 0.5))


def test_atividade_de_um_grama_de_radio_e_quase_um_curie():
    c = calculadora.atividade(1.0, isotopos.ISOTOPOS["Ra-226"])
    assert c.valor / calculadora.CURIE == pytest.approx(0.989, abs=0.002)


def test_restante_e_meia_vida_sao_inversos():
    r = calculadora.restante(1000, 3, "d", 1.5, "d")
    assert r.valor == pytest.approx(250)
    m = calculadora.meia_vida(1000, 250, 3, "d")
    assert m.valor == pytest.approx(1.5)


@pytest.mark.parametrize("args", [(0, 1, 5730, "a"), (100, 1, 5730, "a"), (50, -1, 5730, "a")])
def test_datacao_rejeita_entradas_invalidas(args):
    with pytest.raises(ValueError):
        calculadora.idade(*args)
