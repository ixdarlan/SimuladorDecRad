# ☢ DecRad — Simulador de Decaimento Radioativo

Aplicativo de desktop que simula o decaimento radioativo de uma amostra de núcleos atômicos e compara o resultado aleatório com a curva teórica, para ajudar a entender **meia-vida** e **decaimento exponencial**.

![Tela do DecRad](docs/screenshot.png)

## ▶ Como usar (Windows)

1. Clique em **Code → Download ZIP** e extraia a pasta.
2. Dê dois cliques em **`DecRad.exe`**.

Não precisa instalar Python nem nenhuma outra coisa.
> Na primeira vez, o Windows pode mostrar "O Windows protegeu o computador". Clique em **Mais informações → Executar assim mesmo** (acontece com programas sem assinatura digital).

## 🧩 Funcionalidades

- Interface moderna em tema escuro
- Indicadores: núcleos restantes, meia-vida teórica e meia-vida observada na simulação
- Gráfico com curva simulada × curva teórica `N₀·(1−p)ᵗ` e marcação da meia-vida
- Escala logarítmica opcional
- Tabela ano a ano
- Exportação do gráfico (PNG) e dos dados (CSV pronto para o Excel)
- Simulações em lote com várias taxas e um gráfico comparativo
- Suporta amostras enormes (até 10¹² núcleos) instantaneamente

## 🔬 Como funciona

A cada ano, cada núcleo tem probabilidade `p` de decair. O número de decaimentos no ano segue uma distribuição binomial, sorteada com NumPy. A meia-vida teórica é

```
t½ = ln 2 / λ,   com λ = −ln(1 − p)
```

## 💻 Rodando pelo código

```bash
pip install -r requirements.txt
python main.py
pytest -q tests   # testes
```

O `DecRad.exe` é gerado automaticamente pelo GitHub Actions (`.github/workflows/build-exe.yml`) a cada alteração no código.
