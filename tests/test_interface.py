"""Teste de fumaça da interface. Roda só com DECRAD_TESTE_GUI=1 (precisa de tela)."""
import os

import pytest

pytestmark = pytest.mark.skipif(os.environ.get("DECRAD_TESTE_GUI") != "1", reason="precisa de tela")


def test_todas_as_abas_abrem_executam_e_trocam_de_tema(tmp_path, monkeypatch):
    monkeypatch.setenv("APPDATA", str(tmp_path))
    from decrad.interface.app import ABAS, App

    app = App()
    erros = []
    app.report_callback_exception = lambda *a: erros.append(a)
    try:
        for nome, *_ in ABAS:
            app.mostrar(nome)
            aba = app.aba_atual
            aba.executar()
            for vista in aba.vistas:
                aba.seletor_vista.selecionar(vista, avisar=True)
            app.update()
        app._trocar_tema("Lousa")
        app._trocar_tema("Papel")
        app.update()
        assert not erros
    finally:
        app.destroy()
