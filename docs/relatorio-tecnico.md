# Aplicação de Programação no Estudo do Decaimento Radioativo: uma abordagem visual

Relatório técnico do DecRad, versão 2.0. Autor: Darlan Alencar.

## Resumo

O DecRad é um aplicativo de desktop, escrito em C# (a versão 2 era em Python), que simula o decaimento radioativo de um nuclídeo e de cadeias de dois decaimentos. A simulação estocástica sorteia o número de sobreviventes em cada passo a partir de uma distribuição binomial (multinomial, no caso das cadeias), o que a torna exata nos instantes amostrados. Os resultados são comparados com as soluções analíticas e com os métodos de Euler explícito e Runge–Kutta de 4ª ordem. Os testes confirmaram as ordens de convergência esperadas (1 e 4), a lei de queda do desvio relativo com a raiz do número inicial de núcleos (inclinação medida de −0,498 contra −0,5 teórico) e a classificação dos três tipos de equilíbrio radioativo. A análise de Monte Carlo revelou que a incerteza informada pelo ajuste de uma única curva subestima em cerca de dez vezes a dispersão real, e que o estimador ponderado tem um viés positivo da ordem de 0,3 %.

**Palavras-chave:** decaimento radioativo; método de Monte Carlo; métodos numéricos; equações de Bateman; C#.

## 1 Introdução

O decaimento radioativo costuma ser apresentado pela lei exponencial N(t) = N₀e^(−λt), mas a lei descreve uma média. Cada núcleo decai num instante aleatório, e a curva lisa só aparece quando há muitos núcleos. Um simulador permite ver as duas coisas ao mesmo tempo: o sorteio individual e o comportamento coletivo.

Os objetivos do trabalho foram:

1. simular o decaimento de forma estatisticamente correta para amostras de 1 a 10¹² núcleos;
2. comparar o sorteio com a solução analítica e com métodos numéricos clássicos;
3. medir as flutuações estatísticas por repetição (Monte Carlo);
4. estender o modelo para cadeias pai → filho → produto final;
5. oferecer uma interface que sirva para estudo e para produzir figuras e relatórios.

## 2 Fundamentação teórica

### 2.1 Lei do decaimento

Com constante de decaimento λ, o número de núcleos obedece a

$$\frac{dN}{dt} = -\lambda N \quad\Rightarrow\quad N(t) = N_0 e^{-\lambda t}, \qquad t_{1/2} = \frac{\ln 2}{\lambda}.$$

A atividade é A = λN, medida em becquerels (decaimentos por segundo).

### 2.2 Modelo estocástico

Cada núcleo sobrevive a um intervalo Δt com probabilidade q = e^(−λΔt), independentemente dos demais e do tempo já decorrido (ausência de memória). Logo, partindo de N_k núcleos,

$$N_{k+1} \sim \mathrm{Binomial}\left(N_k,\ e^{-\lambda\Delta t}\right).$$

Depois de um tempo t, com q = e^(−λt), valem E[N] = N₀q e Var[N] = N₀q(1−q), de modo que o desvio relativo é

$$\frac{\sigma_N}{E[N]} = \sqrt{\frac{1-q}{N_0\,q}} \propto N_0^{-1/2}.$$

### 2.3 Métodos numéricos

Para h = λΔt, um passo de Euler explícito multiplica N por (1 − h), com erro global O(Δt); o Runge–Kutta clássico de 4ª ordem multiplica por 1 − h + h²/2 − h³/6 + h⁴/24, com erro global O(Δt⁴) (BURDEN; FAIRES, 2008). O Euler gera valores negativos para h > 1 e oscilações crescentes para h > 2.

### 2.4 Cadeias e equações de Bateman

Para A → B → C, com fração b dos decaimentos de A produzindo B,

$$N_B(t) = \frac{b\,\lambda_A N_{A,0}}{\lambda_B-\lambda_A}\left(e^{-\lambda_A t}-e^{-\lambda_B t}\right), \qquad t_{\max} = \frac{\ln(\lambda_B/\lambda_A)}{\lambda_B-\lambda_A}$$

(BATEMAN, 1910). Se o pai vive muito mais que o filho, as atividades se igualam (equilíbrio secular); se vive mais, mas na mesma ordem, a razão das atividades tende a bλ_B/(λ_B − λ_A) (equilíbrio transiente); se vive menos, não há equilíbrio (KRANE, 1988).

## 3 Metodologia

### 3.1 Arquitetura

O código foi separado em quatro partes independentes, para que a física possa ser testada sem a interface:

| Pacote | Responsabilidade |
|---|---|
| `DecRad.Fisica` | modelos, ajuste, Monte Carlo, cadeias, calculadora e catálogo de isótopos |
| `DecRad.Graficos` | paletas, motor de gráficos e funções que montam cada figura |
| `DecRad.Exportacao` | CSV, figuras e relatório PDF |
| `DecRad.Interface` | janela em Windows Forms, componentes e uma classe por aba |

### 3.2 Algoritmos

- **Sorteio de um nuclídeo:** sorteio binomial exato (inversão para n·p pequeno e algoritmo BTPE para n·p grande, como no NumPy) sobre o gerador xoshiro256**, com semente registrada em cada figura, para que qualquer resultado possa ser reproduzido.
- **Sorteio de uma cadeia:** para cada núcleo do pai, as probabilidades de terminar o passo como pai, filho ou produto final são calculadas a partir das próprias equações de Bateman e sorteadas por uma multinomial; o filho usa uma binomial. Assim a cadeia também é exata para qualquer Δt.
- **Ajuste da meia-vida:** mínimos quadrados em ln N com peso N (a variância de ln N cai como 1/N), descartando pontos com N = 0; a incerteza vem dos resíduos.
- **Monte Carlo:** cada uma das R trajetórias é sorteada e ajustada separadamente; com até 2 milhões de pontos, a análise leva poucos milissegundos.

### 3.3 Testes

São 35 testes automáticos, mais um modo de verificação (`--capturas`) que abre o executável e passa por todas as abas. Eles verificam conservação de núcleos, reprodutibilidade pela semente, média e variância binomiais, ordens de convergência, instabilidade do Euler, recuperação de λ em dados exatos, cobertura do intervalo de confiança, lei da raiz de N₀, acordo entre Bateman, RK4 e sorteio, classificação dos equilíbrios, calculadora, leitura de números em formato brasileiro, geração de CSV e PDF; o modo de verificação cobre a interface inteira (todas as abas, todas as vistas, troca de tema e relatório). Os testes rodam no Windows a cada alteração, pelo GitHub Actions, antes de o executável ser gerado.

## 4 Resultados

### 4.1 Convergência dos métodos numéricos

Meia-vida de 1 unidade, duração de 5 unidades, erro relativo no instante final:

| Passos | λΔt | Erro do Euler | Erro do RK4 |
|---:|---:|---:|---:|
| 10 | 0,347 | 5,46 × 10⁻¹ | 5,57 × 10⁻⁴ |
| 20 | 0,173 | 2,88 × 10⁻¹ | 3,01 × 10⁻⁵ |
| 40 | 0,087 | 1,47 × 10⁻¹ | 1,75 × 10⁻⁶ |
| 80 | 0,043 | 7,44 × 10⁻² | 1,06 × 10⁻⁷ |
| 160 | 0,022 | 3,74 × 10⁻² | 6,47 × 10⁻⁹ |

Cada vez que o passo cai pela metade, o erro do Euler cai cerca de 2 vezes e o do RK4 cerca de 16 vezes, como prevê a teoria.

### 4.2 Flutuações e Monte Carlo

Iodo-131 (t½ = 8,0252 dias), 1.000 núcleos, 80 passos em 40,1 dias, 2.000 repetições, semente 2026:

| Grandeza | Valor |
|---|---|
| Meia-vida média estimada | 8,046 ± 0,007 dias |
| Intervalo de 95 % | 8,032 a 8,059 dias |
| Desvio-padrão entre repetições | 0,31 dia |
| Incerteza média informada pelo ajuste de uma curva | 0,033 dia |
| Inclinação de log(σ/N) contra log N₀ | −0,498 (teoria: −0,5) |

Dois resultados merecem atenção. Primeiro, a incerteza que o ajuste informa para uma única curva é cerca de dez vezes menor que a dispersão real entre repetições: os pontos de uma mesma trajetória são correlacionados, porque cada um herda o sorteio dos anteriores, e o método dos mínimos quadrados supõe pontos independentes. Segundo, com 2.000 repetições o intervalo de confiança da média não contém o valor verdadeiro: o estimador tem um viés positivo de cerca de 0,3 %, porque o peso de cada ponto é o próprio N sorteado, e pontos que ficaram acima da média pesam mais. Nenhuma das duas coisas aparece numa simulação isolada; só a repetição as revela, o que é justamente o argumento a favor do método de Monte Carlo.

### 4.3 Cadeias

Com 100.000 núcleos iniciais do pai:

| Cadeia | Classificação | Máximo do filho | Razão A_B/A_A no equilíbrio | Maior erro do RK4 |
|---|---|---:|---:|---:|
| Sr-90 → Y-90 → Zr-90 | secular | 31,9 dias | 1,0003 | 2,4 × 10⁻¹⁰ |
| Mo-99 → Tc-99m → Tc-99 (b = 0,876) | transiente | 22,8 horas | 0,9637 | 6,4 × 10⁻⁹ |
| Bi-210 → Po-210 → Pb-206 | sem equilíbrio | 24,9 dias | não se aplica | 4,2 × 10⁻⁶ |

O máximo do tecnécio-99m em cerca de 23 horas coincide com o intervalo de cerca de um dia usado na prática entre duas eluições dos geradores de molibdênio. Por causa da ramificação, a atividade do tecnécio no equilíbrio fica em 96 % da do molibdênio, e não acima dela.

### 4.4 Calculadora

Uma amostra com 25,0 ± 0,5 % do carbono-14 original e t½ = 5.730 ± 40 anos tem idade de 11.460 ± 184 anos. Um grama de rádio-226 tem atividade de 3,658 × 10¹⁰ Bq, ou 0,989 Ci, o que confirma a origem histórica da unidade curie.

### 4.5 Desempenho

Uma amostra de 10¹² núcleos com 20.000 passos é simulada em cerca de 0,24 s; 500 repetições de Monte Carlo com 80 passos levam menos de 10 ms.

## 5 Interface e identidade visual

A interface foi organizada como uma bancada: parâmetros à esquerda, a figura no centro e os resultados à direita, na ordem em que um experimento é feito. A área do gráfico reproduz o papel milimetrado e, em escala logarítmica, o papel monolog, em que a curva de decaimento vira uma reta. O tema escuro imita uma lousa com giz. As células dos isótopos usam as cores da Carta de Nuclídeos de Karlsruhe, e as figuras seguem a ABNT, com título acima e fonte abaixo. As justificativas estão em [identidade-visual.md](identidade-visual.md).

## 6 Conclusão

O sorteio binomial reproduziu a lei exponencial e suas flutuações em toda a faixa de tamanhos de amostra, e os métodos numéricos se comportaram como prevê a teoria. O resultado mais instrutivo foi o da análise de Monte Carlo: uma única simulação dá uma ideia otimista da precisão do ajuste, e só a repetição mostra a dispersão real e o pequeno viés do estimador. Como trabalhos futuros, ficam cadeias mais longas (a série completa do urânio-238), um estimador de máxima verossimilhança sem viés e a importação de dados medidos com um contador Geiger.

## Referências

BATEMAN, H. The solution of a system of differential equations occurring in the theory of radioactive transformations. *Proceedings of the Cambridge Philosophical Society*, v. 15, p. 423-427, 1910.

BURDEN, R. L.; FAIRES, J. D. *Análise numérica*. São Paulo: Cengage Learning, 2008.

HALLIDAY, D.; RESNICK, R.; WALKER, J. *Fundamentos de física*: óptica e física moderna. 10. ed. Rio de Janeiro: LTC, 2016. v. 4.

KRANE, K. S. *Introductory nuclear physics*. New York: John Wiley & Sons, 1988.

METROPOLIS, N.; ULAM, S. The Monte Carlo method. *Journal of the American Statistical Association*, v. 44, n. 247, p. 335-341, 1949.

NATIONAL NUCLEAR DATA CENTER. *NuDat 3*: nuclear structure and decay data. Upton: Brookhaven National Laboratory. Disponível em: https://www.nndc.bnl.gov/nudat3/.

REIMER, P. J. et al. The IntCal20 Northern Hemisphere radiocarbon age calibration curve (0-55 cal kBP). *Radiocarbon*, v. 62, n. 4, p. 725-757, 2020.

TIPLER, P. A.; LLEWELLYN, R. A. *Física moderna*. 6. ed. Rio de Janeiro: LTC, 2014.
