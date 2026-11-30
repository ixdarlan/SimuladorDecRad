# DecRad

Simulador de decaimento radioativo para desktop. Mostra o sorteio aleatório de cada núcleo lado a lado com a lei exponencial, mede o erro de métodos numéricos, analisa as flutuações estatísticas e simula cadeias como a do gerador de molibdênio-99 dos hospitais.

Começou como trabalho de faculdade com o título *Aplicação de Programação no Estudo do Decaimento Radioativo: uma abordagem visual*. A versão 3 é a mesma do 2.0, reescrita em C#: o executável tem menos de 1 MB, abre na hora e não depende de nada além do Windows.

![Aba Simulação no tema Papel](docs/img/simulacao-papel.png)

## Como usar no Windows

1. Baixe o **`DecRad.exe`** da [versão mais recente](https://github.com/ixdarlan/SimuladorDecRad/releases/latest) (ou clique em **Code → Download ZIP** e extraia a pasta).
2. Abra o **`DecRad.exe`**.

Funciona no Windows 10 e 11 sem instalar nada (usa o .NET Framework 4.8, que já vem no sistema).

**Assinatura digital.** O executável passa a ser assinado pela SignPath Foundation, como descrito na [Code signing policy](CODE_SIGNING_POLICY.md). Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

**Se o Windows bloquear o programa.** Enquanto um executável não estiver assinado, o Windows pode desconfiar dele:

- Com a tela azul "O Windows protegeu o computador" (SmartScreen), clique em **Mais informações** e depois em **Executar assim mesmo**.
- Com a mensagem "Uma política de Controle de Aplicativo bloqueou este arquivo", quem bloqueia é o **Controle Inteligente de Aplicativos** (Smart App Control), ligado em algumas instalações novas do Windows 11. Ele consulta a Microsoft a cada executável novo e não oferece a opção de executar assim mesmo. Nesse caso, compile o programa no próprio computador (veja abaixo) ou desligue o recurso em **Segurança do Windows → Controle de aplicativos e navegador → Configurações do Controle Inteligente de Aplicativos**.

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

Cada núcleo sobrevive a um intervalo Δt com probabilidade e^(−λΔt), sem depender dos outros nem do passado. Por isso o número de sobreviventes em cada passo é sorteado de uma distribuição binomial (algoritmo BTPE, o mesmo do NumPy), o que torna a simulação exata nos instantes amostrados, qualquer que seja o tamanho do passo. Nas cadeias, o mesmo raciocínio vira um sorteio multinomial. A explicação completa, com os resultados obtidos, está no [relatório técnico](docs/relatorio-tecnico.md).

O visual também tem justificativa: a área dos gráficos imita o papel milimetrado e o monolog usados nas aulas de Física Experimental, e as células dos isótopos usam as cores da Carta de Nuclídeos de Karlsruhe. As decisões estão registradas em [identidade visual](docs/identidade-visual.md).

## Compilar a partir do código

Não precisa de Visual Studio: o script usa o compilador C# que já vem no Windows.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1           # gera DecRad.exe
powershell -ExecutionPolicy Bypass -File build.ps1 -Testes   # também roda os 35 testes
.\DecRad.exe --capturas verificacao                          # abre cada aba e salva capturas, relatório e CSV
```

A cada alteração no código, o GitHub Actions compila, roda os testes, abre o executável passando por todas as abas e publica o `DecRad.exe` na raiz do repositório.

A versão anterior, em Python (Matplotlib e CustomTkinter), continua disponível na tag [`v2.0.0-python`](https://github.com/ixdarlan/SimuladorDecRad/tree/v2.0.0-python).

## Estrutura

```
src/
  Fisica/        modelos (sem interface): decaimento, cadeias, Monte Carlo, ajuste, calculadora, isótopos, sorteio binomial
  Graficos/      paletas Papel e Lousa, motor de gráficos (papel milimetrado, escala log, legendas) e cada figura
  Exportacao/    CSV, figuras em PNG/SVG/PDF e relatório PDF (gerador próprio, com a fonte embutida)
  Interface/     janela, componentes, fórmulas da Teoria e uma classe por aba
assets/          fontes B612 e ícone (embutidos no executável)
testes/          testes automáticos
docs/            relatório técnico, identidade visual e capturas de tela
build.ps1        compilação
```

## Créditos

Feito por Darlan Alencar. Código sob a licença MIT. A fonte B612 (Airbus, Intactile e ENAC) é distribuída sob a SIL Open Font License; as fórmulas usam a Cambria, que vem com o Windows. As meias-vidas são valores arredondados das avaliações do ENSDF, disponíveis no NuDat do National Nuclear Data Center.
