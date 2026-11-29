import math
import os
import sys

import pytest

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

import controller  # noqa: E402
from simulator import simular  # noqa: E402


def test_serie_decrescente_e_tamanho():
    r = simular(1000, 0.2, 10, semente=1)
    assert len(r.anos) == len(r.nucleos) == 11
    assert r.nucleos[0] == 1000
    assert all(a >= b for a, b in zip(r.nucleos, r.nucleos[1:]))


def test_media_proxima_do_teorico():
    r = simular(1_000_000, 0.1, 20, semente=42)
    assert abs(r.restantes - r.teorico[-1]) / r.teorico[-1] < 0.02


def test_meia_vida():
    r = simular(1_000_000, 0.1, 30, semente=7)
    assert r.meia_vida_teorica == pytest.approx(math.log(2) / -math.log(0.9))
    assert abs(r.meia_vida_observada - r.meia_vida_teorica) < 0.2


def test_amostra_grande_e_rapida():
    r = simular(10**12, 0.05, 1000, semente=0)
    assert r.nucleos[0] == 10**12


@pytest.mark.parametrize("args", [(0, 0.1, 10), (10, 0, 10), (10, 1, 10), (10, 0.1, 0)])
def test_validacao(args):
    with pytest.raises(ValueError):
        simular(*args)


def test_exportacoes(tmp_path):
    rs = controller.executar_lote(500, 0.05, 0.3, 15, 3, str(tmp_path))
    assert len(rs) == 3
    nomes = sorted(os.listdir(tmp_path))
    assert "comparativo.png" in nomes and len(nomes) == 7
    texto = (tmp_path / [n for n in nomes if n.endswith(".csv")][0]).read_text(encoding="utf-8-sig")
    assert texto.startswith("Ano;")
