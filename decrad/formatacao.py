"""Leitura e formatação de números no padrão brasileiro (vírgula decimal, ponto de milhar)."""
from __future__ import annotations

import math
import re

_SOBRESCRITO = str.maketrans("0123456789-+", "⁰¹²³⁴⁵⁶⁷⁸⁹⁻⁺")
_MILHAR_PONTO = re.compile(r"^[+-]?\d{1,3}(\.\d{3})+$")


def sobrescrito(texto: str) -> str:
    return texto.translate(_SOBRESCRITO)


def _agrupar(parte_inteira: str) -> str:
    sinal = "−" if parte_inteira.startswith("-") else ""
    digitos = parte_inteira.lstrip("-")
    grupos = []
    while len(digitos) > 3:
        grupos.insert(0, digitos[-3:])
        digitos = digitos[:-3]
    grupos.insert(0, digitos)
    return sinal + ".".join(grupos)


def num(x: float, casas: int = 2) -> str:
    """1234.5 -> '1.234,50'."""
    if x is None or (isinstance(x, float) and math.isnan(x)):
        return "—"
    if math.isinf(x):
        return "∞" if x > 0 else "−∞"
    texto = f"{x:.{casas}f}"
    if "." in texto:
        inteiro, decimal = texto.split(".")
        return f"{_agrupar(inteiro)},{decimal}"
    return _agrupar(texto)


def inteiro(n: float) -> str:
    return num(round(n), 0)


def sci(x: float, significativos: int = 3) -> str:
    """0.000121 -> '1,21 × 10⁻⁴'."""
    if x == 0:
        return "0"
    expoente = math.floor(math.log10(abs(x)))
    mantissa = x / 10**expoente
    if round(abs(mantissa), significativos - 1) >= 10:
        mantissa /= 10
        expoente += 1
    return f"{num(mantissa, significativos - 1)} × 10{sobrescrito(str(expoente))}"


def auto(x: float, significativos: int = 4) -> str:
    """Escolhe entre notação comum e científica conforme a ordem de grandeza."""
    if x is None or (isinstance(x, float) and (math.isnan(x) or math.isinf(x))):
        return num(x)
    if x == 0:
        return "0"
    ordem = math.floor(math.log10(abs(x)))
    if ordem >= 7 or ordem <= -4:
        return sci(x, significativos)
    if float(x).is_integer() and abs(x) >= 1:
        return inteiro(x)
    casas = max(0, significativos - 1 - ordem)
    return num(x, min(casas, 6))


def pct(fracao: float, casas: int = 1) -> str:
    return f"{num(fracao * 100, casas)} %"


def com_incerteza(valor: float, incerteza: float, unidade: str = "") -> str:
    """Arredonda a incerteza para 2 algarismos e o valor na mesma casa decimal."""
    sufixo = f" {unidade}" if unidade else ""
    if incerteza is None or not math.isfinite(incerteza) or incerteza <= 0:
        return f"{auto(valor)}{sufixo}"
    ordem = math.floor(math.log10(incerteza))
    casas = max(0, 1 - ordem)
    if abs(valor) >= 1e7 or abs(valor) < 1e-3:
        expoente = math.floor(math.log10(abs(valor))) if valor else 0
        escala = 10**expoente
        casas_m = max(0, 1 - math.floor(math.log10(incerteza / escala)))
        return (f"({num(valor / escala, casas_m)} ± {num(incerteza / escala, casas_m)})"
                f" × 10{sobrescrito(str(expoente))}{sufixo}")
    return f"{num(valor, casas)} ± {num(incerteza, casas)}{sufixo}"


def ler_numero(texto: str, nome: str = "valor", inteiro: bool = False) -> float:
    """Aceita '10000', '10.000', '1e6', '0,25', '1.234,5' e '6,02e23'."""
    bruto = (texto or "").strip().replace(" ", "").replace("_", "").replace(" ", "")
    if not bruto:
        raise ValueError(f"Preencha o campo {nome}.")
    if "," in bruto and "." in bruto:
        bruto = bruto.replace(".", "").replace(",", ".")
    elif "," in bruto:
        bruto = bruto.replace(",", ".")
    elif _MILHAR_PONTO.match(bruto):
        bruto = bruto.replace(".", "")
    try:
        valor = float(bruto)
    except ValueError:
        raise ValueError(f"O campo {nome} precisa ser um número (exemplos: 0,25 ou 1e6).") from None
    if not math.isfinite(valor):
        raise ValueError(f"O campo {nome} precisa ser um número finito.")
    if inteiro:
        if abs(valor - round(valor)) > 1e-9:
            raise ValueError(f"O campo {nome} precisa ser um número inteiro.")
        return int(round(valor))
    return valor


def entrada(x: float) -> str:
    """Formato para caixas de texto: sem separador de milhar, vírgula decimal e 'e' no expoente."""
    if x == 0:
        return "0"
    if 1e-4 <= abs(x) < 1e7:
        texto = f"{x:.6g}"
        if "e" in texto:
            texto = f"{x:.8f}".rstrip("0").rstrip(".")
        return texto.replace(".", ",")
    mantissa, expoente = f"{x:.5e}".split("e")
    mantissa = mantissa.rstrip("0").rstrip(".")
    return f"{mantissa.replace('.', ',')}e{int(expoente)}"
