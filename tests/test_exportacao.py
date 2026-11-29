import csv

from decrad.exportacao import relatorio, tabelas
from decrad.fisica import decaimento
from decrad.fisica.decaimento import Configuracao
from decrad.graficos import figuras


def test_csv_abre_no_excel_brasileiro(tmp_path):
    caminho = tmp_path / "dados.csv"
    tabelas.salvar_csv(caminho, ["t", "N"], [[0.5, 10], [1.25, 7]], [("Semente", "42")])
    texto = caminho.read_text(encoding="utf-8-sig")
    linhas = list(csv.reader(texto.splitlines(), delimiter=";"))
    assert linhas[0] == ["Semente", "42"]
    assert linhas[-1] == ["1,25", "7"]


def test_relatorio_pdf_tem_paginas(tmp_path):
    r = decaimento.simular(Configuracao(1000, 5.0, 25.0, 50, "d", semente=1))
    secao = relatorio.Secao(
        "Teste", ["Parágrafo com λ e N₀ para testar as fontes."], [("N₀", "1.000")], [("t½", "5 dias")],
        [relatorio.FiguraRelatorio("Curva", "teste.", lambda fig, p: figuras.simulacao_n(fig, r, p))],
        [relatorio.TabelaRelatorio("Dados", "teste.", ["t", "N"], [["0", "1000"]] * 60)])
    caminho = tmp_path / "relatorio.pdf"
    paginas = relatorio.gerar(str(caminho), [secao])
    assert paginas >= 3
    assert caminho.read_bytes().startswith(b"%PDF")
