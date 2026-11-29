"""Catálogo de isótopos e cadeias de decaimento usados como predefinições.

As meias-vidas são valores arredondados das avaliações do ENSDF (NNDC/IAEA).
Para isótopos com mais de um modo de decaimento, guardamos o modo principal.
"""
from __future__ import annotations

from dataclasses import dataclass

from .unidades import SEGUNDOS

MODOS = {
    "alfa": "α",
    "beta-": "β⁻",
    "beta+": "β⁺/CE",
    "ti": "TI",
    "estavel": "estável",
}

NOMES_MODOS = {
    "alfa": "decaimento alfa",
    "beta-": "decaimento beta menos",
    "beta+": "decaimento beta mais / captura eletrônica",
    "ti": "transição isomérica",
    "estavel": "estável",
}


@dataclass(frozen=True)
class Isotopo:
    chave: str            # identificador, por exemplo "C-14"
    nome: str             # "Carbono-14"
    elemento: str         # símbolo químico, "C"
    massa: int            # número de massa, 14
    meia_vida: float      # na unidade abaixo (math.inf para estável)
    unidade: str          # "s", "min", "h", "d" ou "a"
    modo: str             # chave de MODOS
    produto: str          # chave do produto, "N-14"
    uso: str = ""         # contexto curto, mostrado na interface
    metaestavel: bool = False

    @property
    def meia_vida_s(self) -> float:
        return self.meia_vida * SEGUNDOS[self.unidade]

    @property
    def estavel(self) -> bool:
        return self.modo == "estavel"

    @property
    def rotulo_massa(self) -> str:
        return f"{self.massa}{'m' if self.metaestavel else ''}"

    @property
    def rotulo(self) -> str:
        return f"{self.nome} ({self.elemento}-{self.rotulo_massa})"


def _i(*args, **kwargs) -> Isotopo:
    return Isotopo(*args, **kwargs)


_LISTA = [
    _i("F-18", "Flúor-18", "F", 18, 109.77, "min", "beta+", "O-18", "Radiofármaco do exame PET (FDG)"),
    _i("Tc-99m", "Tecnécio-99m", "Tc", 99, 6.0067, "h", "ti", "Tc-99",
       "Exames de imagem em medicina nuclear", metaestavel=True),
    _i("Y-90", "Ítrio-90", "Y", 90, 64.05, "h", "beta-", "Zr-90", "Radioterapia interna"),
    _i("Mo-99", "Molibdênio-99", "Mo", 99, 65.976, "h", "beta-", "Tc-99m",
       "Gerador de tecnécio-99m nos hospitais"),
    _i("Rn-222", "Radônio-222", "Rn", 222, 3.8235, "d", "alfa", "Po-218",
       "Gás natural que se acumula em ambientes fechados"),
    _i("Bi-210", "Bismuto-210", "Bi", 210, 5.012, "d", "beta-", "Po-210", "Membro da série do urânio-238"),
    _i("I-131", "Iodo-131", "I", 131, 8.0252, "d", "beta-", "Xe-131", "Tratamento de doenças da tireoide"),
    _i("Po-210", "Polônio-210", "Po", 210, 138.376, "d", "alfa", "Pb-206", "Emissor alfa da série do urânio-238"),
    _i("Co-60", "Cobalto-60", "Co", 60, 5.2714, "a", "beta-", "Ni-60", "Radioterapia e esterilização"),
    _i("H-3", "Trítio (hidrogênio-3)", "H", 3, 12.32, "a", "beta-", "He-3", "Sinalização luminosa e pesquisa em fusão"),
    _i("Sr-90", "Estrôncio-90", "Sr", 90, 28.91, "a", "beta-", "Y-90", "Produto de fissão em reatores"),
    _i("Cs-137", "Césio-137", "Cs", 137, 30.08, "a", "beta-", "Ba-137m",
       "Material do acidente radiológico de Goiânia (1987)"),
    _i("Am-241", "Amerício-241", "Am", 241, 432.6, "a", "alfa", "Np-237", "Detectores de fumaça"),
    _i("Ra-226", "Rádio-226", "Ra", 226, 1600.0, "a", "alfa", "Rn-222", "Descoberto pelo casal Curie em 1898"),
    _i("C-14", "Carbono-14", "C", 14, 5730.0, "a", "beta-", "N-14", "Datação de materiais orgânicos"),
    _i("Pu-239", "Plutônio-239", "Pu", 239, 24110.0, "a", "alfa", "U-235", "Combustível nuclear"),
    _i("U-235", "Urânio-235", "U", 235, 7.04e8, "a", "alfa", "Th-231", "Combustível de reatores"),
    _i("K-40", "Potássio-40", "K", 40, 1.248e9, "a", "beta-", "Ca-40", "Datação de rochas (método K–Ar)"),
    _i("U-238", "Urânio-238", "U", 238, 4.468e9, "a", "alfa", "Th-234", "Datação geológica e idade da Terra"),
]

# Produtos que aparecem nas cadeias (não entram na lista de escolha da simulação simples)
_PRODUTOS = [
    _i("Zr-90", "Zircônio-90", "Zr", 90, float("inf"), "a", "estavel", "", "Estável"),
    _i("Tc-99", "Tecnécio-99", "Tc", 99, 2.111e5, "a", "beta-", "Ru-99", "Meia-vida longa: praticamente estável na escala da cadeia"),
    _i("Pb-206", "Chumbo-206", "Pb", 206, float("inf"), "a", "estavel", "", "Estável, fim da série do urânio-238"),
]

ISOTOPOS: dict[str, Isotopo] = {i.chave: i for i in _LISTA}
TODOS: dict[str, Isotopo] = {i.chave: i for i in _LISTA + _PRODUTOS}


def por_rotulo(rotulo: str) -> Isotopo | None:
    for iso in ISOTOPOS.values():
        if iso.rotulo == rotulo:
            return iso
    return None


@dataclass(frozen=True)
class Cadeia:
    chave: str
    pai: str
    filho: str
    final: str
    ramificacao: float     # fração dos decaimentos do pai que produz o filho
    unidade: str           # unidade de tempo sugerida
    duracao: float
    passos: int
    descricao: str

    @property
    def rotulo(self) -> str:
        p, f, c = TODOS[self.pai], TODOS[self.filho], TODOS[self.final]
        return f"{p.elemento}-{p.rotulo_massa} → {f.elemento}-{f.rotulo_massa} → {c.elemento}-{c.rotulo_massa}"


CADEIAS: dict[str, Cadeia] = {
    c.chave: c
    for c in [
        Cadeia("Sr-90", "Sr-90", "Y-90", "Zr-90", 1.0, "d", 25.0, 500,
               "O pai vive muito mais que o filho. Depois de alguns dias o ítrio-90 "
               "passa a decair no mesmo ritmo em que é produzido: equilíbrio secular."),
        Cadeia("Mo-99", "Mo-99", "Tc-99m", "Tc-99", 0.876, "h", 120.0, 480,
               "Gerador usado em hospitais. Cerca de 88 % dos decaimentos do molibdênio "
               "produzem tecnécio-99m, que entra em equilíbrio transiente com o pai."),
        Cadeia("Bi-210", "Bi-210", "Po-210", "Pb-206", 1.0, "d", 300.0, 600,
               "O filho vive mais que o pai, então não há equilíbrio: o polônio-210 "
               "se acumula e depois decai no próprio ritmo."),
    ]
}
