# Identidade visual do DecRad

Notas de projeto da interface (versão 2). Servem para manter as próximas mudanças coerentes.

## Assunto, público e função

- Assunto: decaimento radioativo estudado como experimento de laboratório.
- Público: estudantes e professores de Física e de Computação.
- Função principal: montar um experimento, rodar e ler o resultado (curva, meia-vida, estatística) sem esforço.

## De onde vêm as escolhas

| Elemento | Origem no assunto |
|---|---|
| Área do gráfico com grade de papel milimetrado (laranja) e, na escala logarítmica, de papel monolog | É no papel milimetrado e no monolog que se traçam curvas de decaimento nas aulas de Física Experimental |
| Pontos da simulação em azul de caneta esferográfica, curva teórica em grafite | O jeito como o aluno registra medida (caneta) e modelo (lápis) |
| Tema escuro "Lousa": verde de quadro-negro com cores de giz | A outra superfície onde a matéria é ensinada |
| Célula do isótopo com cor pelo modo de decaimento (α amarelo, β⁻ azul, β⁺/CE vermelho, TI branco, estável preto) | Convenção da Carta de Nuclídeos de Karlsruhe |
| Legendas "Figura – título" acima e "Fonte:" abaixo, tabelas abertas nas laterais | Normas ABNT para trabalhos acadêmicos |
| Resultados em tabela "grandeza / valor ± incerteza" | Tabela de resultados de relatório de laboratório, em vez de cartões de dashboard |

## Tokens

Tema Papel: bancada `#D9DEE3`, painel `#F4F6F8`, papel `#FFFFFF`, tinta `#1E2329`, caneta azul `#1F3C99`, caneta vermelha `#C0392B`, grade `#F7D3BB`/`#EDA77C`.

Tema Lousa: bancada `#121916`, painel `#18211D`, lousa `#22312A`, giz `#EDEBE3`, giz amarelo `#F2D480`, giz rosa `#F2A3B3`.

Tipografia: B612 (fonte de mostradores de cockpit, feita para não confundir dígitos) na interface e nos gráficos; STIX (tipo criado para publicações científicas) no texto da aba Teoria e nas fórmulas. Escala: 11, 13, 16, 21 e 30 px.

## Princípios

1. O gráfico é o protagonista; todo o resto fica quieto.
2. Nada de rótulos em caixa-alta, abas numeradas, cartões de KPI ou sombras decorativas.
3. Cor tem significado: azul é medida, grafite é modelo, vermelho é marcação ou erro.
4. Texto de interface em frases curtas e verbos diretos: "Simular", "Salvar figura", "Gerar relatório PDF".

## O que foi descartado e por quê

A primeira proposta usava fundo creme, serifada de alto contraste nos títulos, acento terracota, filetes finos com cantos retos e abas numeradas. Esse conjunto aparece em qualquer projeto gerado hoje e não diz nada sobre radioatividade, então foi trocado pelos elementos da tabela acima.
