import pytest

from decrad import formatacao as fmt


@pytest.mark.parametrize("texto, inteiro, esperado", [
    ("10000", True, 10000),
    ("10.000", True, 10000),
    ("1e6", True, 1_000_000),
    ("0,25", False, 0.25),
    ("1.234,5", False, 1234.5),
    ("6,02e23", False, 6.02e23),
    (" 12 ", True, 12),
])
def test_leitura_de_numeros(texto, inteiro, esperado):
    assert fmt.ler_numero(texto, inteiro=inteiro) == esperado


@pytest.mark.parametrize("texto", ["", "abc", "1,5"])
def test_leitura_rejeita_texto_invalido(texto):
    with pytest.raises(ValueError):
        fmt.ler_numero(texto, "quantidade", inteiro=True)


def test_formatacao_brasileira():
    assert fmt.num(1234.5, 2) == "1.234,50"
    assert fmt.inteiro(10000) == "10.000"
    assert fmt.num(-1234.5, 1) == "−1.234,5"
    assert fmt.sci(0.000121, 3) == "1,21 × 10⁻⁴"
    assert fmt.auto(0.1054) == "0,1054"
    assert fmt.auto(3.7e10) == "3,700 × 10¹⁰"
    assert fmt.pct(0.0417) == "4,2 %"


def test_valor_com_incerteza():
    assert fmt.com_incerteza(6.5734, 0.0812, "a") == "6,573 ± 0,081 a"
    assert fmt.com_incerteza(11460.0, 165.0) == "11460 ± 165".replace("11460", "11.460")
