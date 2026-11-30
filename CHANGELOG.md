# Histórico de versões

## 3.0.0 (29/11/2026)

- Programa reescrito em C# (.NET Framework 4.8 e Windows Forms), sem bibliotecas externas. O executável caiu de 43 MB para menos de 1 MB e abre na hora.
- O executável do PyInstaller era bloqueado pelo Controle Inteligente de Aplicativos do Windows 11; o novo usa só o .NET que já vem no sistema.
- Mesmas seis abas, temas, figuras, CSV e relatório PDF da versão 2. Gráficos, PDF e fórmulas agora são desenhados por código próprio.
- Compilação com o `csc.exe` do Windows (`build.ps1`), 35 testes automáticos e modo `--capturas`, que a CI usa para abrir todas as abas.

## 2.0.0 (29/11/2026)

- Seis abas: Simulação, Monte Carlo, Cadeias, Animação, Calculadora e Teoria.
- 19 isótopos reais com meias-vidas do ENSDF e células coloridas pela Carta de Nuclídeos de Karlsruhe.
- Parâmetro de decaimento por meia-vida, constante λ ou probabilidade por passo, com unidades de segundos a anos.
- Sorteio binomial exato; comparação com a solução analítica, Euler explícito e Runge–Kutta de 4ª ordem.
- Ajuste de ln N por mínimos quadrados ponderados, com incerteza e R².
- Monte Carlo com intervalo de confiança, distribuição de N(t) e lei da raiz de N₀.
- Cadeias pai → filho → final com equações de Bateman, ramificação, sorteio multinomial e RK4.
- Calculadora com desenvolvimento passo a passo: datação com propagação de incertezas, quantidade restante, meia-vida e atividade de uma massa.
- Temas Papel (papel milimetrado) e Lousa; tipografia B612 e STIX.
- Exportação de figuras (PNG, SVG, PDF), dados (CSV) e relatório PDF com legendas no padrão ABNT.
- 45 testes automáticos, inclusive da interface; EXE gerado e testado no Windows pelo GitHub Actions.

## 1.0.0 (2025)

- Primeira versão: simulação por sorteio átomo a átomo, gráfico, CSV e simulações em lote.
