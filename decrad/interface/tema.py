"""Cores, fontes e escala da interface, nos dois temas (Papel e Lousa)."""
from __future__ import annotations

from tkinter import ttk

import customtkinter as ctk

from ..graficos.estilo import FAMILIA, FAMILIA_MONO, FAMILIA_TEXTO, PALETAS, PAPEL, LOUSA

ESCALA = 1.0
_fontes: dict[tuple, ctk.CTkFont] = {}


def cor(nome: str) -> tuple[str, str]:
    """Par (tema claro, tema escuro) para os widgets do CustomTkinter."""
    return PAPEL[nome], LOUSA[nome]


def modo() -> str:
    return "lousa" if ctk.get_appearance_mode() == "Dark" else "papel"


def paleta() -> dict:
    return PALETAS[modo()]


def fonte(tamanho: float = 13, negrito: bool = False, familia: str = FAMILIA) -> ctk.CTkFont:
    chave = (tamanho, negrito, familia)
    if chave not in _fontes:
        _fontes[chave] = ctk.CTkFont(family=familia, size=int(round(tamanho)),
                                     weight="bold" if negrito else "normal")
    return _fontes[chave]


def fonte_tk(tamanho: float = 13, negrito: bool = False, familia: str = FAMILIA,
             italico: bool = False) -> tuple:
    """Fonte para widgets Tk puros (Text, Canvas, Treeview), em pixels e já escalada."""
    estilos = []
    if negrito:
        estilos.append("bold")
    if italico:
        estilos.append("italic")
    return (familia, -px(tamanho), *estilos)


def px(valor: float) -> int:
    return int(round(valor * ESCALA))


def configurar_ttk(raiz) -> None:
    p = paleta()
    estilo = ttk.Style(raiz)
    if estilo.theme_use() != "clam":
        estilo.theme_use("clam")
    estilo.configure("DecRad.Treeview", background=p["papel"], fieldbackground=p["papel"],
                     foreground=p["tinta"], rowheight=px(25), borderwidth=0, relief="flat",
                     font=fonte_tk(12, familia=FAMILIA_MONO))
    estilo.configure("DecRad.Treeview.Heading", background=p["painel"], foreground=p["tinta"],
                     relief="flat", borderwidth=0, font=fonte_tk(12, True), padding=(6, px(6)))
    estilo.map("DecRad.Treeview", background=[("selected", p["selecao"])],
               foreground=[("selected", p["tinta"])])
    estilo.map("DecRad.Treeview.Heading", background=[("active", p["controle"])])
    estilo.layout("DecRad.Treeview", [("Treeview.treearea", {"sticky": "nswe"})])


__all__ = ["cor", "modo", "paleta", "fonte", "fonte_tk", "px", "configurar_ttk",
           "FAMILIA", "FAMILIA_MONO", "FAMILIA_TEXTO"]
