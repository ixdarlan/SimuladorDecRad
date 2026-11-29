# DecRad

Simulador de decaimento radioativo para desktop. Mostra o sorteio aleatório de cada núcleo lado a lado com a lei exponencial, mede o erro de métodos numéricos, analisa as flutuações estatísticas e simula cadeias como a do gerador de molibdênio-99 dos hospitais.

Começou como trabalho de faculdade com o título *Aplicação de Programação no Estudo do Decaimento Radioativo: uma abordagem visual*. Esta é a versão 2, reescrita do zero.

![Aba Simulação no tema Papel](docs/img/simulacao-papel.png)

## Como usar no Windows

1. Clique em **Code → Download ZIP** e extraia a pasta.
2. Abra o **`DecRad.exe`**.

Não precisa instalar Python nem nenhuma outra coisa. Na primeira vez, o Windows pode mostrar "O Windows protegeu o computador". Isso acontece com qualquer programa sem assinatura digital paga; clique em **Mais informações** e depois em **Executar assim mesmo**.

## O que dá para fazer

**Simulação.** Escolha um dos 19 isótopos (do flúor-18, com 110 minutos, ao urânio-238, com 4,5 bilhões de anos) ou defina o seu pela meia-vida, pela constante λ ou pela probabilidade por passo. O programa sorteia o decaimento, desenha a solução analítica e, se você quiser, os métodos de Euler e Runge–Kutta. Há quatro gráficos: N(t), atividade, linearização de ln N com a reta ajustada e erro dos métodos numéricos.

**Monte Carlo.** Repete o mesmo experimento até 10 mil vezes e mostra a faixa onde caem as trajetórias, a distribuição da meia-vida estimada, a distribuição de N num instante comparada com a binomial exata e a queda do desvio relativo com a raiz de N₀.

**Cadeias.** Pai → filho → produto final, com razão de ramificação. Vem com três exemplos, um de cada tipo de equilíbrio: estrôncio-90/ítrio-90 (secular), molibdênio-99/tecnécio-99m (transiente) e bismuto-210/polônio-210 (sem equilíbrio).

**Animação.** Uma grade de até 2.500 núcleos decaindo passo a passo, com a contagem comparada à curva esperada.

**Calculadora.** Idade de uma amostra por datação (com propagação de incertezas), quantidade restante, meia-vida a partir de duas medidas e atividade de uma massa. Mostra o desenvolvimento passo a passo, pronto para copiar.

**Teoria.** O texto de fundamentação, com as fórmulas e as referências.

Todas as figuras podem ser salvas em PNG, SVG ou PDF, os dados vão para CSV (abre direto no Excel em português) e o botão **Gerar relatório PDF** junta tudo o que foi executado num documento A4 com legendas no padrão ABNT.

| Monte Carlo | Cadeias (tema Lousa) |
|---|---|
| ![Monte Carlo](docs/img/monte-carlo.png) | ![Cadeias](docs/img/cadeias.png) |
| **Calculadora** | **Teoria (tema Lousa)** |
| ![Calculadora](docs/img/calculadora.png) | ![Teoria](docs/img/teoria.png) |

## Como funciona

Cada núcleo sobrevive a um intervalo Δt com probabilidade e^(−λΔt), sem depender dos outros nem do passado. Por isso o número de sobreviventes em cada passo é sorteado de uma distribuição binomial, o que torna a simulação exata nos instantes amostrados, qualquer que seja o tamanho do passo. Nas cadeias, o mesmo raciocínio vira um sorteio multinomial. A explicação completa, com os resultados obtidos, está no [relatório técnico](docs/relatorio-tecnico.md).

O visual também tem justificativa: a área dos gráficos imita o papel milimetrado e o monolog usados nas aulas de Física Experimental, e as células dos isótopos usam as cores da Carta de Nuclídeos de Karlsruhe. As decisões estão registradas em [identidade visual](docs/identidade-visual.md).

## Rodar a partir do código

Requer Python 3.10 ou mais novo.

```bash
pip install -r requirements.txt
python main.py
```

Para os testes e para gerar o executável:

```bash
pip install -r requirements-dev.txt
pytest -q tests                              # 45 testes; o da interface só roda com DECRAD_TESTE_GUI=1
pyinstaller empacotamento/DecRad.spec        # gera dist/DecRad.exe
```

A cada alteração no código, o GitHub Actions roda os testes no Windows, gera o `DecRad.exe`, abre o executável para conferir que ele inicia e o publica na raiz do repositório.

## Estrutura

```
decrad/
  fisica/        modelos (sem interface): decaimento, cadeias, Monte Carlo, ajuste, calculadora, isótopos
  graficos/      estilo papel milimetrado/lousa e as funções que desenham cada figura
  exportacao/    CSV e relatório PDF
  interface/     janela, componentes e uma classe por aba
  assets/        fontes, ícone e tela de abertura
tests/           testes automáticos
docs/            relatório técnico, identidade visual e capturas de tela
empacotamento/   receita do PyInstaller
```

## Créditos

Feito por Darlan Alencar. Código sob a licença MIT. A fonte B612 (Airbus, Intactile e ENAC) é distribuída sob a SIL Open Font License; a STIX vem com o Matplotlib. As meias-vidas são valores arredondados das avaliações do ENSDF, disponíveis no NuDat do National Nuclear Data Center.
