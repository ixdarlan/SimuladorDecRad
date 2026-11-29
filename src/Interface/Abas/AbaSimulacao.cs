using System;
using System.Collections.Generic;
using System.Linq;
using DecRad.Exportacao;
using DecRad.Fisica;
using DecRad.Graficos;

namespace DecRad.Interface.Abas
{
    /// <summary>Aba Simulação: um nuclídeo, quatro métodos e o ajuste da meia-vida.</summary>
    public sealed class AbaSimulacao : Aba
    {
        static readonly string[] Modos = { "Meia-vida", "λ", "p por passo" };
        static readonly string[][] Metodos =
        {
            new[] { "estocastico", "Simulação estocástica" }, new[] { "analitico", "Solução analítica" },
            new[] { "euler", "Euler explícito" }, new[] { "rk4", "Runge–Kutta de 4ª ordem" }
        };

        ResultadoSimulacao resultado;
        SeletorIsotopo seletor;
        Segmentado modo;
        string modoAtual = "Meia-vida";
        Campo campoParam, campoN0, campoDuracao, campoPassos, campoSemente;
        Rotulo infoPasso;
        readonly Dictionary<string, CaixaSelecao> caixas = new Dictionary<string, CaixaSelecao>();
        CaixaSelecao caixaLog;

        public AbaSimulacao(JanelaPrincipal app) : base(app) { }

        public override string Nome { get { return "Simulação"; } }
        protected override string[] Vistas { get { return new[] { "Curva N(t)", "Atividade", "Linearização", "Erro numérico", "Tabela" }; } }
        protected override string ArquivoPadrao { get { return "decaimento"; } }

        protected override void Montar()
        {
            var g = NovoGrupo("Isótopo", null, 18);
            seletor = g.Corpo.Adicionar(new SeletorIsotopo(IsotopoEscolhido, "C-14"));

            g = NovoGrupo("Como definir o decaimento");
            modo = g.Corpo.Adicionar(new Segmentado(Modos, m => ModoMudou(m, true)));
            campoParam = g.Corpo.Adicionar(new Campo("Meia-vida, t½", "5730", "a", "Tempo para metade dos núcleos decair.",
                                                     ParametroEditado, Executar), 10);

            g = NovoGrupo("Amostra e tempo");
            campoN0 = g.Corpo.Adicionar(new Campo("Núcleos iniciais, N₀", "10000", null, "De 1 a 10¹² núcleos.", null, Executar));
            campoDuracao = g.Corpo.Adicionar(new Campo("Duração", "28650", "a", null, AtualizarPasso, Executar), 10);
            campoPassos = g.Corpo.Adicionar(new Campo("Número de passos", "50", null, null, AtualizarPasso, Executar), 10);
            infoPasso = g.Corpo.Adicionar(new Rotulo("", 12, false, true), 6);

            g = NovoGrupo("No gráfico");
            foreach (var m in Metodos)
            {
                bool marcado = m[0] == "estocastico" || m[0] == "analitico";
                caixas[m[0]] = g.Corpo.Adicionar(new CaixaSelecao(m[1], marcado, DesenharVista), 3);
            }
            caixaLog = g.Corpo.Adicionar(new CaixaSelecao("Eixo vertical logarítmico", false, DesenharVista), 10);

            g = NovoGrupo("Semente aleatória", "Deixe em branco para sortear. A semente usada aparece na fonte da figura.");
            campoSemente = g.Corpo.Adicionar(new Campo("Semente", "", null, null, null, Executar));

            BotaoPrincipal("Simular", Executar);
            AcoesPadrao();
            AtualizarPasso();
            Folha.Mensagem("Escolha um isótopo e clique em Simular.\nA curva aparece aqui.");
        }

        // ------------------------------------------------------------ entrada

        void IsotopoEscolhido(Isotopo iso)
        {
            if (iso == null) return;
            modo.Definir(Modos[0]);
            ModoMudou(Modos[0], false);
            campoParam.Definir(Fmt.Entrada(iso.MeiaVida));
            campoParam.DefinirUnidade(iso.Unidade);
            campoDuracao.Definir(Fmt.Entrada(5 * iso.MeiaVida));
            campoDuracao.DefinirUnidade(iso.Unidade);
            campoPassos.Definir("50");
            AtualizarPasso();
            Executar();
        }

        void ParametroEditado()
        {
            var iso = seletor.Iso;
            if (iso != null)
            {
                bool igual;
                try
                {
                    double v = Fmt.LerNumero(campoParam.Texto);
                    igual = modo.Valor == Modos[0] && campoParam.Unidade == iso.Unidade &&
                            Math.Abs(v - iso.MeiaVida) <= 1e-9 * Math.Max(Math.Abs(v), Math.Abs(iso.MeiaVida));
                }
                catch (ErroEntrada)
                {
                    igual = false;
                }
                if (igual) return;
            }
            AtualizarPersonalizado();
            AtualizarPasso();
        }

        void AtualizarPersonalizado()
        {
            try
            {
                string unidade = campoDuracao.Unidade;
                double t12 = MeiaVidaNa(unidade);
                seletor.Personalizar("t½ " + Fmt.Auto(t12, 3) + " " + unidade);
            }
            catch (ErroEntrada)
            {
                seletor.Personalizar("");
            }
        }

        void ModoMudou(string novo, bool converterValor)
        {
            string anterior = modoAtual;
            double? valorT12 = null;
            if (converterValor && anterior != novo)
            {
                try { valorT12 = MeiaVidaNa(campoDuracao.Unidade, anterior); }
                catch (ErroEntrada) { valorT12 = null; }
            }
            modoAtual = novo;
            if (novo == Modos[0])
            {
                campoParam.MudarTitulo("Meia-vida, t½");
                campoParam.MudarDica("Tempo para metade dos núcleos decair.");
                campoParam.MostrarUnidade(true);
            }
            else if (novo == Modos[1])
            {
                campoParam.MudarTitulo("Constante de decaimento, λ (por unidade de tempo)");
                campoParam.MudarDica("Fração esperada de núcleos que decai por unidade de tempo, no limite de intervalos curtos.");
                campoParam.MostrarUnidade(true);
            }
            else
            {
                campoParam.MudarTitulo("Probabilidade de decair em um passo, p");
                campoParam.MudarDica("Chance de cada núcleo decair durante um passo Δt (entre 0 e 1).");
                campoParam.MostrarUnidade(false);
            }
            if (valorT12.HasValue)
            {
                string unidade = campoDuracao.Unidade;
                if (novo == Modos[0])
                {
                    campoParam.Definir(Fmt.Entrada(valorT12.Value));
                    campoParam.DefinirUnidade(unidade);
                }
                else if (novo == Modos[1])
                {
                    campoParam.Definir(Fmt.Entrada(Mat.LN2 / valorT12.Value));
                    campoParam.DefinirUnidade(unidade);
                }
                else
                {
                    try
                    {
                        double duracao;
                        int passos;
                        DuracaoEPassos(out duracao, out passos);
                        campoParam.Definir(Fmt.Entrada(-Mat.Expm1(-Mat.LN2 / valorT12.Value * duracao / passos)));
                    }
                    catch (ErroEntrada) { }
                }
            }
            AtualizarPasso();
        }

        void DuracaoEPassos(out double duracao, out int passos)
        {
            duracao = campoDuracao.Valor("duração");
            passos = (int)Math.Min(int.MaxValue, campoPassos.Inteiro("número de passos"));
            if (passos < 1) throw new ErroEntrada("Use pelo menos 1 passo.");
        }

        /// <summary>Meia-vida na unidade da duração, a partir do modo escolhido.</summary>
        double MeiaVidaNa(string unidade, string modoUsado = null)
        {
            modoUsado = modoUsado ?? modo.Valor;
            double valor = campoParam.Valor("do parâmetro de decaimento");
            if (modoUsado == Modos[0])
            {
                if (valor <= 0) throw new ErroEntrada("A meia-vida precisa ser maior que zero.");
                return Unidades.Converter(valor, campoParam.Unidade, unidade);
            }
            if (modoUsado == Modos[1])
            {
                if (valor <= 0) throw new ErroEntrada("A constante λ precisa ser maior que zero.");
                return Unidades.Converter(Mat.LN2 / valor, campoParam.Unidade, unidade);
            }
            if (!(valor > 0 && valor < 1))
            {
                campoParam.MarcarErro(true);
                throw new ErroEntrada("A probabilidade por passo precisa estar entre 0 e 1.");
            }
            double duracao;
            int passos;
            DuracaoEPassos(out duracao, out passos);
            double lam = -Mat.Log1p(-valor) / (duracao / passos);
            return Mat.LN2 / lam;
        }

        void AtualizarPasso()
        {
            if (infoPasso == null) return;
            try
            {
                double duracao;
                int passos;
                DuracaoEPassos(out duracao, out passos);
                string unidade = campoDuracao.Unidade;
                double dt = duracao / passos;
                string texto = "Δt = " + Fmt.Auto(dt) + " " + Unidades.Nome(unidade);
                try
                {
                    double lamDt = Mat.LN2 / MeiaVidaNa(unidade) * dt;
                    texto += ", λΔt = " + Fmt.Auto(lamDt);
                    if (lamDt > 1) texto += ". Com λΔt > 1 o método de Euler fica instável.";
                }
                catch (ErroEntrada) { }
                infoPasso.Text = texto;
            }
            catch (ErroEntrada)
            {
                infoPasso.Text = "";
            }
        }

        Configuracao Configuracao()
        {
            long n0 = campoN0.Inteiro("núcleos iniciais");
            double duracao;
            int passos;
            DuracaoEPassos(out duracao, out passos);
            string unidade = campoDuracao.Unidade;
            double? semente = campoSemente.Numero("semente", true, true);
            if (semente.HasValue && (semente.Value < 0 || semente.Value >= 9.2e18))
                throw new ErroEntrada("A semente precisa ser um inteiro não negativo.");
            return new Configuracao(n0, MeiaVidaNa(unidade), duracao, passos, unidade, semente.HasValue ? (long?)(long)semente.Value : null);
        }

        // ------------------------------------------------------------ execução

        public override void Executar()
        {
            ResultadoSimulacao r = null;
            if (!Tentar(() => r = Decaimento.Simular(Configuracao()))) return;
            resultado = r;
            MostrarResultados();
            DesenharVista();
            Status("Simulação concluída em " + Fmt.Num(r.TempoCalculo * 1000, 0) + " ms (semente " + r.Semente + ").", "ok");
        }

        string NomeAmostra()
        {
            var iso = seletor.Iso;
            return iso == null ? "um isótopo personalizado" : iso.NomeMinusculo;
        }

        List<string> MetodosMarcados() { return caixas.Where(c => c.Value.Marcado).Select(c => c.Key).ToList(); }

        void MostrarResultados() { Resultados.Definir(LinhasResultado(false)); }

        List<KeyValuePair<string, string>> LinhasResultado(bool relatorio)
        {
            var r = resultado;
            var cfg = r.Cfg;
            string nome = Unidades.Nome(cfg.Unidade);
            var l = new List<KeyValuePair<string, string>>();
            l.Add(Par("Núcleos restantes", Fmt.Inteiro(r.Restantes) + " (" + Fmt.Pct(r.FracaoRestante) + ")"));
            var aj = r.Ajuste;
            double erroEuler = r.ErroEuler[r.ErroEuler.Length - 1], erroRk4 = r.ErroRk4[r.ErroRk4.Length - 1];
            if (relatorio)
            {
                if (aj != null)
                {
                    l.Add(Par("Meia-vida estimada", Fmt.ComIncerteza(aj.MeiaVida, aj.SigmaMeiaVida, nome)));
                    l.Add(Par("Constante λ estimada", Fmt.ComIncerteza(aj.Lam, aj.SigmaLam) + " " + cfg.Unidade + "⁻¹"));
                    l.Add(Par("R² do ajuste", Fmt.Num(aj.R2, 5)));
                }
                l.Add(Par("Erro final do Euler", Fmt.Pct(erroEuler, 3)));
                l.Add(Par("Erro final do RK4", erroRk4 != 0 ? Fmt.Sci(erroRk4, 2) : "0"));
                l.Add(Par("Atividade inicial", Fmt.Auto(r.AtividadeInicialBq) + " Bq"));
                return l;
            }
            if (aj != null)
            {
                l.Add(Par("Meia-vida estimada pelo ajuste", Fmt.ComIncerteza(aj.MeiaVida, aj.SigmaMeiaVida, nome)));
                l.Add(Par("Meia-vida usada na simulação", Fmt.Auto(cfg.MeiaVida) + " " + nome));
                l.Add(Par("Diferença relativa", Fmt.Pct(Math.Abs(aj.MeiaVida / cfg.MeiaVida - 1), 2)));
                l.Add(Par("Coeficiente R² do ajuste", Fmt.Num(aj.R2, 5)));
            }
            else l.Add(Par("Ajuste", "pontos insuficientes (amostra esgotou cedo)"));
            if (r.MeiaVidaObservada.HasValue)
                l.Add(Par("Amostra chegou à metade em", Fmt.Auto(r.MeiaVidaObservada.Value) + " " + nome));
            l.Add(Par("Atividade inicial", Fmt.Auto(r.AtividadeInicialBq) + " Bq"));
            l.Add(Par("Erro final do Euler / RK4", Fmt.Pct(erroEuler, 2) + " / " + (erroRk4 != 0 ? Fmt.Sci(erroRk4, 2) : "0")));
            return l;
        }

        string CursorTexto(double x, double y, int indice)
        {
            string u = resultado.Cfg.Unidade;
            if (Vista == "Linearização") return "t = " + Fmt.Auto(x) + " " + u + "    " + (indice == 0 ? "ln N" : "resíduo") + " = " + Fmt.Num(y, 3);
            if (Vista == "Erro numérico") return "t = " + Fmt.Auto(x) + " " + u + "    erro = " + Fmt.Auto(y, 3);
            if (Vista == "Atividade") return "t = " + Fmt.Auto(x) + " " + u + "    A = " + Fmt.Auto(y);
            return "t = " + Fmt.Auto(x) + " " + u + "    N = " + Fmt.Auto(y);
        }

        Dictionary<string, Tuple<Func<Paleta, Figura>, string>> Desenhos()
        {
            var r = resultado;
            var metodos = MetodosMarcados();
            bool log = caixaLog.Marcado;
            string amostra = NomeAmostra(), n0 = Fmt.Inteiro(r.Cfg.N0);
            return new Dictionary<string, Tuple<Func<Paleta, Figura>, string>>
            {
                { "Curva N(t)", Tuple.Create<Func<Paleta, Figura>, string>(p => Figuras.SimulacaoN(r, p, metodos, log),
                                                                           "Decaimento de " + n0 + " núcleos de " + amostra) },
                { "Atividade", Tuple.Create<Func<Paleta, Figura>, string>(p => Figuras.SimulacaoAtividade(r, p, log),
                                                                          "Atividade da amostra de " + amostra + " ao longo do tempo") },
                { "Linearização", Tuple.Create<Func<Paleta, Figura>, string>(p => Figuras.SimulacaoLinearizacao(r, p),
                                                                             "Logaritmo de N em função do tempo, com a reta ajustada e os resíduos") },
                { "Erro numérico", Tuple.Create<Func<Paleta, Figura>, string>(p => Figuras.SimulacaoErro(r, p),
                                                                              "Erro relativo dos métodos numéricos em relação à solução exata") },
            };
        }

        protected override void DesenharVista()
        {
            if (resultado == null) return;
            string fonte = FontePadrao(resultado.Semente);
            if (Vista == "Tabela")
            {
                string[] colunas;
                Folha.TabelaDeDados(TabelaColunas(), Tabela(null), "Valores calculados em cada passo", fonte);
                return;
            }
            var d = Desenhos()[Vista];
            Folha.Figura(d.Item1, d.Item2, fonte, CursorTexto);
        }

        string[] TabelaColunas()
        {
            string u = resultado.Cfg.Unidade;
            return new[] { "t (" + u + ")", "N estocástico", "N analítico", "N Euler", "N RK4", "Atividade (por " + u + ")" };
        }

        List<string[]> Tabela(int? maximo)
        {
            var r = resultado;
            double[] ativ = r.AtividadeTeorica;
            return Indices(r.T.Length, maximo).Select(i => new[]
            {
                Fmt.Auto(r.T[i]), Fmt.Inteiro(r.Estocastico[i]), Fmt.Num(r.Analitico[i], 2), Fmt.Num(r.Euler[i], 2),
                Fmt.Num(r.Rk4[i], 2), Fmt.Auto(ativ[i])
            }).ToList();
        }

        // ------------------------------------------------------------ exportação

        List<KeyValuePair<string, string>> Parametros()
        {
            var cfg = resultado.Cfg;
            string nome = Unidades.Nome(cfg.Unidade);
            return new List<KeyValuePair<string, string>>
            {
                Par("Amostra", NomeAmostra()), Par("Núcleos iniciais, N₀", Fmt.Inteiro(cfg.N0)),
                Par("Meia-vida, t½", Fmt.Auto(cfg.MeiaVida) + " " + nome),
                Par("Constante λ", Fmt.Auto(cfg.Lam) + " " + cfg.Unidade + "⁻¹"),
                Par("Duração", Fmt.Auto(cfg.Duracao) + " " + nome), Par("Passos", Fmt.Inteiro(cfg.Passos)),
                Par("Δt e λΔt", Fmt.Auto(cfg.Dt) + " " + nome + "; " + Fmt.Auto(cfg.LamDt)),
                Par("Probabilidade por passo, p", Fmt.Auto(cfg.P)),
                Par("Semente", resultado.Semente.ToString())
            };
        }

        public override DadosCsv DadosCsv()
        {
            if (resultado == null) return null;
            var r = resultado;
            string u = r.Cfg.Unidade;
            double[] ativ = r.AtividadeTeorica;
            return new DadosCsv
            {
                Cabecalho = new[] { "t (" + Unidades.Nome(u) + ")", "N estocastico", "N analitico", "N Euler", "N RK4",
                                    "Atividade teorica (por " + u + ")" },
                Linhas = Enumerable.Range(0, r.T.Length)
                                   .Select(i => new object[] { r.T[i], r.Estocastico[i], r.Analitico[i], r.Euler[i], r.Rk4[i], ativ[i] })
                                   .ToList(),
                Metadados = Parametros()
            };
        }

        public override Secao SecaoRelatorio()
        {
            if (resultado == null) return null;
            var r = resultado;
            string fonte = FontePadrao(r.Semente);
            var secao = new Secao { Titulo = "Simulação de um nuclídeo" };
            foreach (var par in Desenhos())
                if (par.Key == "Curva N(t)" || par.Key == "Linearização" || par.Key == "Erro numérico")
                    secao.Figuras.Add(new FiguraRelatorio(par.Value.Item2, fonte, par.Value.Item1));
            secao.Texto.Add("Simulação do decaimento de " + Fmt.Inteiro(r.Cfg.N0) + " núcleos de " + NomeAmostra() + ". " +
                            "Em cada passo, o número de núcleos que sobrevive foi sorteado de uma distribuição binomial " +
                            "com probabilidade e^(−λΔt), o que reproduz exatamente o processo físico nos instantes amostrados. " +
                            "A curva sorteada é comparada com a solução analítica e com os métodos de Euler e Runge–Kutta.");
            var aj = r.Ajuste;
            if (aj != null)
                secao.Texto.Add("O ajuste por mínimos quadrados ponderados de ln N contra o tempo estimou a meia-vida em " +
                                Fmt.ComIncerteza(aj.MeiaVida, aj.SigmaMeiaVida, Unidades.Nome(r.Cfg.Unidade)) + ", diferença de " +
                                Fmt.Pct(Math.Abs(aj.MeiaVida / r.Cfg.MeiaVida - 1), 2) + " em relação ao valor usado.");
            secao.Parametros = Parametros();
            secao.Resultados = LinhasResultado(true);
            secao.Tabelas.Add(new TabelaRelatorio("Valores calculados ao longo da simulação", fonte, TabelaColunas(), Tabela(21)));
            return secao;
        }
    }
}
