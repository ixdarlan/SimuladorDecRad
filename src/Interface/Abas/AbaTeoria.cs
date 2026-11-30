using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using DecRad.Graficos;

namespace DecRad.Interface.Abas
{
    /// <summary>Texto de fundamentação, com fórmulas e referências no padrão ABNT.</summary>
    sealed class DocumentoTeoria : Controle, IAltura
    {
        // Cada bloco: (tipo, conteúdo). Tipos: h (seção), p (parágrafo), f (fórmula), l (item), r (referência), cores.
        public static readonly string[][] Conteudo =
        {
            new[] { "h", "1 O que é o decaimento radioativo" },
            new[] { "p", "Alguns núcleos atômicos são instáveis. Com o tempo eles emitem radiação e se transformam em outros núcleos. Os modos mais comuns são o decaimento alfa, em que o núcleo emite um núcleo de hélio-4; o beta menos, em que um nêutron vira próton e são emitidos um elétron e um antineutrino; o beta mais e a captura eletrônica, em que um próton vira nêutron; e a transição isomérica, em que um núcleo excitado libera energia na forma de raio gama." },
            new[] { "p", "Não há como prever quando um núcleo específico vai decair. O que se conhece é a probabilidade de decair por unidade de tempo, chamada constante de decaimento λ. Ela depende apenas do nuclídeo, não da idade do núcleo, da temperatura nem da quantidade de material." },
            new[] { "h", "2 Lei do decaimento" },
            new[] { "p", "Numa amostra com N núcleos, o número de decaimentos por unidade de tempo é proporcional a N:" },
            new[] { "f", @"\frac{dN}{dt} = -\lambda N" },
            new[] { "p", "Resolvendo com a condição inicial N(0) = N₀, chega-se à lei exponencial:" },
            new[] { "f", @"N(t) = N_0\, e^{-\lambda t}" },
            new[] { "h", "3 Meia-vida e vida média" },
            new[] { "p", "A meia-vida t½ é o tempo para metade dos núcleos decair. Ela se relaciona com λ por" },
            new[] { "f", @"t_{1/2} = \frac{\ln 2}{\lambda} \approx \frac{0{,}693}{\lambda}" },
            new[] { "p", "Depois de n meias-vidas resta a fração (1/2)ⁿ da amostra, o que dá outra forma útil da lei:" },
            new[] { "f", @"N(t) = N_0 \left(\frac{1}{2}\right)^{t/t_{1/2}}" },
            new[] { "p", "A vida média τ = 1/λ é o tempo médio que um núcleo existe antes de decair. Ela é cerca de 44 % maior que a meia-vida." },
            new[] { "h", "4 Atividade" },
            new[] { "p", "A atividade é o número de decaimentos por segundo. No SI, a unidade é o becquerel (1 Bq = 1 decaimento por segundo). A unidade antiga, o curie, vale 3,7 × 10¹⁰ Bq e foi escolhida por ser próxima da atividade de 1 g de rádio-226, conta que pode ser conferida na aba Calculadora." },
            new[] { "f", @"A(t) = \lambda N(t) = A_0\, e^{-\lambda t}" },
            new[] { "h", "5 Natureza estatística" },
            new[] { "p", "Cada núcleo sobrevive a um intervalo Δt com probabilidade e^(−λΔt), independentemente dos outros e do que aconteceu antes. Por isso, partindo de N_k núcleos, o número de sobreviventes depois de um passo segue uma distribuição binomial:" },
            new[] { "f", @"N_{k+1} \sim \mathrm{Binomial}\left(N_k,\; e^{-\lambda \Delta t}\right)" },
            new[] { "p", "Essa é a regra da simulação estocástica do DecRad. Ela é exata para qualquer tamanho de passo, porque o decaimento não tem memória: a chance de sobreviver ao próximo intervalo não depende de quanto tempo o núcleo já existe. Depois de um tempo t, com q = e^(−λt), a média e a variância são" },
            new[] { "f", @"\mathrm{E}[N(t)] = N_0\, q \qquad \mathrm{Var}[N(t)] = N_0\, q\,(1-q)" },
            new[] { "p", "e o desvio relativo cai com a raiz quadrada do tamanho da amostra:" },
            new[] { "f", @"\frac{\sigma_N}{\mathrm{E}[N]} = \sqrt{\frac{1-q}{N_0\, q}}" },
            new[] { "p", "É por isso que amostras pequenas parecem irregulares e amostras macroscópicas seguem a curva exponencial quase sem desvio. A aba Monte Carlo mede esse efeito diretamente." },
            new[] { "h", "6 Método de Monte Carlo" },
            new[] { "p", "O método de Monte Carlo consiste em repetir muitas vezes um experimento aleatório e estudar a distribuição dos resultados (METROPOLIS; ULAM, 1949). Com R repetições e desvio-padrão s entre elas, a média tem erro padrão s/√R, e o intervalo de 95 % de confiança é a média ± 1,96·s/√R. Em cerca de uma a cada vinte execuções o valor verdadeiro fica fora desse intervalo, e isso é o esperado." },
            new[] { "h", "7 Estimando λ a partir dos dados" },
            new[] { "p", "Aplicando o logaritmo, a lei do decaimento vira uma reta cuja inclinação é −λ:" },
            new[] { "f", @"\ln N = \ln N_0 - \lambda t" },
            new[] { "p", "O DecRad ajusta essa reta por mínimos quadrados. Como a variância de ln N é aproximadamente proporcional a 1/N, cada ponto recebe peso N, e pontos com N = 0 são descartados. É o mesmo procedimento de marcar os dados em papel monolog e medir a inclinação; por isso a grade do gráfico em escala logarítmica imita esse papel. Como os pontos de uma mesma trajetória são correlacionados, a incerteza dada pelo ajuste subestima a dispersão real, que é medida na aba Monte Carlo. Com muitas repetições também aparece um viés pequeno, da ordem de 0,3 %: como o peso de cada ponto é o próprio N sorteado, pontos que ficaram acima da média pesam um pouco mais." },
            new[] { "h", "8 Métodos numéricos" },
            new[] { "p", "A equação dN/dt = −λN tem solução exata, o que permite medir o erro de métodos numéricos que seriam usados em problemas sem solução analítica. O método de Euler explícito usa a inclinação no início do passo e tem erro global proporcional a Δt:" },
            new[] { "f", @"N_{k+1} = N_k\,(1 - \lambda\,\Delta t)" },
            new[] { "p", "Se λΔt > 1, o fator fica negativo e o método produz populações negativas; se λΔt > 2, a solução oscila com amplitude crescente (instabilidade numérica). O método de Runge–Kutta de 4ª ordem combina quatro inclinações por passo e tem erro global proporcional a Δt⁴. Nesta equação ele equivale a multiplicar N por um polinômio em h = λΔt:" },
            new[] { "f", @"N_{k+1} = N_k\left(1 - h + \frac{h^2}{2} - \frac{h^3}{6} + \frac{h^4}{24}\right)" },
            new[] { "p", "Na prática, dividir o passo por dois reduz o erro do Euler pela metade e o do Runge–Kutta por dezesseis, comportamento verificado nos testes automáticos do programa (BURDEN; FAIRES, 2008)." },
            new[] { "h", "9 Cadeias de decaimento" },
            new[] { "p", "Quando o produto também é radioativo, temos uma cadeia A → B → C. Se uma fração b dos decaimentos de A produz B (razão de ramificação), as populações obedecem a" },
            new[] { "f", @"\frac{dN_A}{dt} = -\lambda_A N_A, \qquad \frac{dN_B}{dt} = b\,\lambda_A N_A - \lambda_B N_B" },
            new[] { "p", "Com N_B(0) = 0, a solução encontrada por Bateman (1910) é" },
            new[] { "f", @"N_B(t) = \frac{b\,\lambda_A N_{A,0}}{\lambda_B - \lambda_A}\left(e^{-\lambda_A t} - e^{-\lambda_B t}\right)" },
            new[] { "p", "e a população do filho é máxima no instante" },
            new[] { "f", @"t_{\max} = \frac{\ln(\lambda_B / \lambda_A)}{\lambda_B - \lambda_A}" },
            new[] { "p", "O comportamento depois desse máximo depende da razão entre as meias-vidas:" },
            new[] { "l", "Equilíbrio secular: o pai vive muito mais que o filho (no programa, pelo menos 100 vezes). As atividades ficam iguais, a menos do fator b. Exemplo: estrôncio-90 e ítrio-90." },
            new[] { "l", "Equilíbrio transiente: o pai vive mais, mas na mesma ordem de grandeza. A razão entre as atividades tende a b·λB/(λB − λA). Exemplo: molibdênio-99 e tecnécio-99m, base dos geradores usados em hospitais." },
            new[] { "l", "Sem equilíbrio: o filho vive mais que o pai. O pai se esgota e o filho passa a decair no próprio ritmo. Exemplo: bismuto-210 e polônio-210." },
            new[] { "p", "Na simulação estocástica da cadeia, cada núcleo do pai termina o passo como pai, filho ou produto final com probabilidades calculadas a partir das equações acima, sorteadas por uma distribuição multinomial. Assim o sorteio continua exato mesmo com passos longos." },
            new[] { "h", "10 Datação radiométrica" },
            new[] { "p", "Medindo a fração restante N/N₀ de um isótopo, isola-se o tempo decorrido:" },
            new[] { "f", @"t = \frac{t_{1/2}}{\ln 2}\,\ln\frac{N_0}{N}" },
            new[] { "p", "No carbono-14, N₀ vem da proporção do isótopo na atmosfera, mantida pelos raios cósmicos. Enquanto o organismo vive, troca carbono com o ambiente; depois da morte, a fração decai com meia-vida de cerca de 5.730 anos. A incerteza da idade é obtida por propagação: σt = σf / (λf), somada em quadratura à contribuição da incerteza da meia-vida. Na pesquisa real, as idades de radiocarbono ainda são calibradas por curvas como a IntCal20, porque a produção de carbono-14 variou ao longo do tempo (REIMER et al., 2020)." },
            new[] { "h", "11 Cores das células de isótopos" },
            new[] { "p", "As células que identificam cada isótopo seguem a convenção da Carta de Nuclídeos de Karlsruhe, a tabela de parede usada em laboratórios de física nuclear:" },
            new[] { "cores", "" },
            new[] { "h", "Referências" },
            new[] { "r", "BATEMAN, H. The solution of a system of differential equations occurring in the theory of radioactive transformations. Proceedings of the Cambridge Philosophical Society, v. 15, p. 423-427, 1910." },
            new[] { "r", "BURDEN, R. L.; FAIRES, J. D. Análise numérica. São Paulo: Cengage Learning, 2008." },
            new[] { "r", "HALLIDAY, D.; RESNICK, R.; WALKER, J. Fundamentos de física: óptica e física moderna. 10. ed. Rio de Janeiro: LTC, 2016. v. 4." },
            new[] { "r", "KRANE, K. S. Introductory nuclear physics. New York: John Wiley & Sons, 1988." },
            new[] { "r", "METROPOLIS, N.; ULAM, S. The Monte Carlo method. Journal of the American Statistical Association, v. 44, n. 247, p. 335-341, 1949." },
            new[] { "r", "NATIONAL NUCLEAR DATA CENTER. NuDat 3: nuclear structure and decay data. Upton: Brookhaven National Laboratory. Disponível em: https://www.nndc.bnl.gov/nudat3/." },
            new[] { "r", "REIMER, P. J. et al. The IntCal20 Northern Hemisphere radiocarbon age calibration curve (0-55 cal kBP). Radiocarbon, v. 62, n. 4, p. 725-757, 2020." },
            new[] { "r", "TIPLER, P. A.; LLEWELLYN, R. A. Física moderna. 6. ed. Rio de Janeiro: LTC, 2014." },
        };

        static readonly string[][] CoresModos =
        {
            new[] { "alfa", "α, decaimento alfa: amarelo" }, new[] { "beta-", "β⁻, decaimento beta menos: azul" },
            new[] { "beta+", "β⁺ ou captura eletrônica: vermelho" }, new[] { "ti", "TI, transição isomérica: branco" },
            new[] { "estavel", "estável: preto" }
        };

        const TextFormatFlags Flags = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
        public readonly Dictionary<int, int> PosicaoSecao = new Dictionary<int, int>();
        int larguraMedida = -1, alturaMedida;

        static Font Corpo { get { return Fontes.Criar(Fontes.Texto, 17f * Tema.E, FontStyle.Regular); } }
        static Font Referencia { get { return Fontes.Criar(Fontes.Texto, 15.5f * Tema.E, FontStyle.Regular); } }
        static Font Titulo { get { return Tema.Fonte(17, true); } }

        /// <summary>Quebra o texto em linhas; a primeira tem <paramref name="largura1"/>, as demais <paramref name="largura2"/>.</summary>
        static List<string> Quebrar(Graphics g, string texto, Font f, int largura1, int largura2)
        {
            var linhas = new List<string>();
            var atual = new StringBuilder();
            foreach (string palavra in texto.Split(' '))
            {
                string tentativa = atual.Length == 0 ? palavra : atual + " " + palavra;
                int limite = linhas.Count == 0 ? largura1 : largura2;
                if (atual.Length > 0 && TextRenderer.MeasureText(g, tentativa, f, Size.Empty, Flags).Width > limite)
                {
                    linhas.Add(atual.ToString());
                    atual.Clear().Append(palavra);
                }
                else atual.Clear().Append(tentativa);
            }
            linhas.Add(atual.ToString());
            return linhas;
        }

        /// <summary>Percorre os blocos; com <paramref name="g"/> desenhando, só medindo se <paramref name="desenhar"/> for falso.</summary>
        int Percorrer(Graphics g, int largura, bool desenhar)
        {
            int coluna = Math.Min(Tema.Px(680), largura - Tema.Px(52));
            int x = (largura - coluna) / 2;
            int y = Tema.Px(10);
            Color tinta = Tema.C("tinta");
            for (int b = 0; b < Conteudo.Length; b++)
            {
                string tipo = Conteudo[b][0], texto = Conteudo[b][1];
                if (tipo == "h")
                {
                    y += Tema.Px(b == 0 ? 6 : 26);
                    PosicaoSecao[b] = y - Tema.Px(10);
                    int h = TextRenderer.MeasureText(g, texto, Titulo, Size.Empty, Flags).Height;
                    if (desenhar) TextRenderer.DrawText(g, texto, Titulo, new Point(x, y), tinta, Flags);
                    y += h + Tema.Px(8);
                }
                else if (tipo == "p" || tipo == "l" || tipo == "r")
                {
                    Font f = tipo == "r" ? Referencia : Corpo;
                    int recuo1 = tipo == "l" ? Tema.Px(32) : 0, recuo2 = tipo == "l" ? Tema.Px(32) : tipo == "r" ? Tema.Px(22) : 0;
                    var linhas = Quebrar(g, texto, f, coluna - recuo1, coluna - recuo2);
                    int hl = (int)(f.Height * 1.08f) + Tema.Px(2);
                    if (desenhar && tipo == "l") TextRenderer.DrawText(g, "–", f, new Point(x + Tema.Px(14), y), tinta, Flags);
                    for (int i = 0; i < linhas.Count; i++)
                    {
                        if (desenhar) TextRenderer.DrawText(g, linhas[i], f, new Point(x + (i == 0 ? recuo1 : recuo2), y), tinta, Flags);
                        y += hl;
                    }
                    y += Tema.Px(tipo == "p" ? 12 : tipo == "l" ? 8 : 10);
                }
                else if (tipo == "f")
                {
                    var formula = Formula.Obter(texto, 22f * Tema.E);
                    SizeF t = formula.Tamanho(g);
                    y += Tema.Px(2);
                    if (desenhar) formula.Desenhar(g, x + (coluna - t.Width) / 2, y, tinta);
                    y += (int)Math.Ceiling(t.Height) + Tema.Px(16);
                }
                else if (tipo == "cores")
                {
                    int lado = Tema.Px(15);
                    Font f = Tema.Fonte(13);
                    foreach (var m in CoresModos)
                    {
                        if (desenhar)
                        {
                            using (var p = new SolidBrush(tinta)) g.FillRectangle(p, x + Tema.Px(14), y + Tema.Px(2), lado, lado);
                            using (var p = new SolidBrush(Karlsruhe.Fundo(m[0])))
                                g.FillRectangle(p, x + Tema.Px(14) + 1, y + Tema.Px(2) + 1, lado - 2, lado - 2);
                            TextRenderer.DrawText(g, m[1], f, new Point(x + Tema.Px(40), y), tinta, Flags);
                        }
                        y += Tema.Px(26);
                    }
                    y += Tema.Px(10);
                }
            }
            return y + Tema.Px(20);
        }

        public int AlturaPara(int largura)
        {
            if (largura == larguraMedida) return alturaMedida;
            using (var bmp = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(bmp))
                alturaMedida = Percorrer(g, largura, false);
            larguraMedida = largura;
            return alturaMedida;
        }

        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Tema.C("papel")); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Percorrer(e.Graphics, Width, true);
        }

        public override void AplicarTema() { larguraMedida = -1; Invalidate(); }
    }

    /// <summary>Aba Teoria: o texto de fundamentação, com índice de seções à esquerda.</summary>
    public sealed class AbaTeoria : Aba
    {
        DocumentoTeoria documento;
        Rolagem rolagem;

        public AbaTeoria(JanelaPrincipal app) : base(app) { }

        public override string Nome { get { return "Teoria"; } }
        protected override bool ComResultados { get { return false; } }

        protected override void Montar()
        {
            var g = NovoGrupo("Seções", null, 18);
            documento = new DocumentoTeoria();
            rolagem = new Rolagem(documento) { Dock = DockStyle.Fill };
            for (int b = 0; b < DocumentoTeoria.Conteudo.Length; b++)
            {
                if (DocumentoTeoria.Conteudo[b][0] != "h") continue;
                int bloco = b;
                var botao = g.Corpo.Adicionar(new Botao(DocumentoTeoria.Conteudo[b][1], () => Ir(bloco)) { SemBorda = true, TextoEsquerda = true });
                botao.Height = Tema.Px(30);
            }
            Folha.Titulo.Text = "Fundamentos do decaimento radioativo";
            Folha.FonteTexto.Text = "Fonte: elaborado pelo autor a partir das referências listadas no fim do texto.";
            Folha.Grafico.Visible = false;
            Folha.Area.Controls.Add(rolagem);
            Folha.Modo = "texto";
        }

        void Ir(int bloco)
        {
            documento.AlturaPara(documento.Width);
            int y;
            if (documento.PosicaoSecao.TryGetValue(bloco, out y)) rolagem.RolarPara(y);
        }
    }
}
