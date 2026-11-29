using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using DecRad.Exportacao;
using DecRad.Fisica;
using DecRad.Graficos;

namespace DecRad.Interface.Abas
{
    /// <summary>Aba Monte Carlo: muitas repetições do mesmo experimento e a estatística das flutuações.</summary>
    public sealed class AbaMonteCarlo : Aba
    {
        ResultadoMonteCarlo resultado;
        EscalaFlutuacao escala;
        SeletorIsotopo seletor;
        Campo campoT12, campoN0, campoDuracao, campoPassos, campoRep, campoSemente;
        Rotulo rotuloInstante;
        Deslizante instante;
        CaixaSelecao caixaLog;

        public AbaMonteCarlo(JanelaPrincipal app) : base(app) { }

        public override string Nome { get { return "Monte Carlo"; } }
        protected override string[] Vistas { get { return new[] { "Trajetórias", "Meia-vida estimada", "Distribuição de N(t)", "Flutuação e N₀" }; } }
        protected override string ArquivoPadrao { get { return "monte-carlo"; } }

        protected override void Montar()
        {
            var g = NovoGrupo("Isótopo", null, 18);
            seletor = g.Corpo.Adicionar(new SeletorIsotopo(IsotopoEscolhido, "I-131"));
            campoT12 = g.Corpo.Adicionar(new Campo("Meia-vida, t½", "8,0252", "d", null, MeiaVidaEditada, Executar), 12);

            g = NovoGrupo("Experimento");
            campoN0 = g.Corpo.Adicionar(new Campo("Núcleos iniciais em cada repetição, N₀", "1000", null, null, null, Executar));
            campoDuracao = g.Corpo.Adicionar(new Campo("Duração", "40", "d", null, null, Executar), 10);
            campoPassos = g.Corpo.Adicionar(new Campo("Número de passos", "80", null, null, null, Executar), 10);
            campoRep = g.Corpo.Adicionar(new Campo("Repetições", "500", null, "De 10 a 10.000.", null, Executar), 10);

            g = NovoGrupo("Instante analisado", "Usado na distribuição de N(t) e no estudo da flutuação com N₀.");
            rotuloInstante = g.Corpo.Adicionar(new Rotulo("", 13));
            instante = g.Corpo.Adicionar(new Deslizante(0, 1, 100, v => InstanteMudou()), 6);
            instante.Valor = 0.2;

            g = NovoGrupo("No gráfico");
            caixaLog = g.Corpo.Adicionar(new CaixaSelecao("Eixo vertical logarítmico", false, DesenharVista));

            g = NovoGrupo("Semente aleatória");
            campoSemente = g.Corpo.Adicionar(new Campo("Semente (opcional)", "", null, null, null, Executar));

            BotaoPrincipal("Executar repetições", Executar);
            AcoesPadrao();
            Folha.Mensagem("Cada repetição sorteia uma amostra nova com os mesmos parâmetros.\n" +
                           "Clique em Executar repetições para ver como os resultados variam.");
        }

        // ------------------------------------------------------------ entrada

        void IsotopoEscolhido(Isotopo iso)
        {
            if (iso == null) return;
            campoT12.Definir(Fmt.Entrada(iso.MeiaVida));
            campoT12.DefinirUnidade(iso.Unidade);
            campoDuracao.Definir(Fmt.Entrada(5 * iso.MeiaVida));
            campoDuracao.DefinirUnidade(iso.Unidade);
            Executar();
        }

        void MeiaVidaEditada()
        {
            var iso = seletor.Iso;
            double valor;
            try { valor = Fmt.LerNumero(campoT12.Texto); }
            catch (ErroEntrada) { return; }
            if (iso != null && campoT12.Unidade == iso.Unidade && Math.Abs(valor - iso.MeiaVida) <= 1e-9 * Math.Abs(iso.MeiaVida)) return;
            seletor.Personalizar("t½ " + Fmt.Auto(valor, 3) + " " + campoT12.Unidade);
        }

        Configuracao Configuracao(out long repeticoes)
        {
            string unidade = campoDuracao.Unidade;
            double t12 = campoT12.Valor("meia-vida");
            if (t12 <= 0) throw new ErroEntrada("A meia-vida precisa ser maior que zero.");
            double? semente = campoSemente.Numero("semente", true, true);
            var cfg = new Configuracao(campoN0.Inteiro("núcleos iniciais"), Unidades.Converter(t12, campoT12.Unidade, unidade),
                                       campoDuracao.Valor("duração"),
                                       (int)Math.Min(int.MaxValue, campoPassos.Inteiro("número de passos")), unidade,
                                       semente.HasValue ? (long?)(long)semente.Value : null);
            repeticoes = campoRep.Inteiro("repetições");
            return cfg;
        }

        int Indice()
        {
            return resultado != null ? (int)Math.Round(instante.Valor * resultado.Cfg.Passos) : 0;
        }

        void InstanteMudou()
        {
            if (resultado == null) return;
            int i = Math.Max(1, Indice());
            rotuloInstante.Text = "t = " + Fmt.Auto(resultado.T[i]) + " " + Unidades.Nome(resultado.Cfg.Unidade) + " (passo " + i + ")";
            escala = null;
            MostrarResultados();
            if (Vista == "Distribuição de N(t)" || Vista == "Flutuação e N₀") DesenharVista();
        }

        // ------------------------------------------------------------ execução

        public override void Executar()
        {
            ResultadoMonteCarlo r = null;
            long repeticoes = 0;
            bool ok = Tentar(() =>
            {
                var cfg = Configuracao(out repeticoes);
                MonteCarlo.ValidarTamanho(repeticoes, cfg.Passos);
                Status("Executando " + Fmt.Inteiro(repeticoes) + " repetições...");
                App.Cursor = Cursors.WaitCursor;
                App.Update();
                try { r = MonteCarlo.Executar(cfg, repeticoes); }
                finally { App.Cursor = Cursors.Default; }
            });
            if (!ok) return;
            resultado = r;
            escala = null;
            InstanteMudou();
            DesenharVista();
            Status(Fmt.Inteiro(repeticoes) + " repetições em " + Fmt.Num(r.TempoCalculo * 1000, 0) + " ms (semente " + r.Semente + ").", "ok");
        }

        EscalaFlutuacao Escala()
        {
            if (escala == null)
            {
                var r = resultado;
                int i = Math.Max(1, Indice());
                escala = MonteCarlo.Escala(r.Cfg.MeiaVida, r.T[i], Math.Min(r.Repeticoes, 2000), r.Semente);
            }
            return escala;
        }

        void MostrarResultados()
        {
            var r = resultado;
            string nome = Unidades.Nome(r.Cfg.Unidade);
            int i = Math.Max(1, Indice());
            bool contem = r.Ic95Baixo <= r.Cfg.MeiaVida && r.Cfg.MeiaVida <= r.Ic95Alto;
            Resultados.Definir(new List<KeyValuePair<string, string>>
            {
                Par("Repetições válidas", Fmt.Inteiro(r.MeiasVidas.Length) + " de " + Fmt.Inteiro(r.Repeticoes)),
                Par("Meia-vida média (± erro padrão)", Fmt.ComIncerteza(r.MediaMeiaVida, r.ErroPadrao, nome)),
                Par("Intervalo de 95 % da média", Fmt.Auto(r.Ic95Baixo) + " a " + Fmt.Auto(r.Ic95Alto) + " " + nome),
                Par("O valor verdadeiro está no intervalo?", contem ? "sim" : "não (veja a seção 7 da Teoria)"),
                Par("Desvio-padrão entre repetições", Fmt.Auto(r.DesvioMeiaVida) + " " + nome),
                Par("Desvio relativo de N em t = " + Fmt.Auto(r.T[i]),
                    Fmt.Pct(r.CvObservado(i), 2) + " (teoria " + Fmt.Pct(r.CvTeorico(i), 2) + ")")
            });
        }

        string NomeAmostra()
        {
            var iso = seletor.Iso;
            return iso != null ? iso.NomeMinusculo : "um isótopo personalizado";
        }

        Dictionary<string, Tuple<Func<Paleta, Figura>, string>> Desenhos()
        {
            var r = resultado;
            bool log = caixaLog.Marcado;
            int i = Math.Max(1, Indice());
            return new Dictionary<string, Tuple<Func<Paleta, Figura>, string>>
            {
                { "Trajetórias", Tuple.Create<Func<Paleta, Figura>, string>(p => Figuras.McEnvelope(r, p, log),
                    Fmt.Inteiro(r.Repeticoes) + " repetições do decaimento de " + Fmt.Inteiro(r.Cfg.N0) + " núcleos de " + NomeAmostra()) },
                { "Meia-vida estimada", Tuple.Create<Func<Paleta, Figura>, string>(p => Figuras.McMeiasVidas(r, p),
                    "Distribuição da meia-vida estimada pelo ajuste em cada repetição") },
                { "Distribuição de N(t)", Tuple.Create<Func<Paleta, Figura>, string>(p => Figuras.McDistribuicao(r, i, p),
                    "Distribuição do número de núcleos restantes no instante escolhido") },
                { "Flutuação e N₀", Tuple.Create<Func<Paleta, Figura>, string>(p => Figuras.McEscala(Escala(), p),
                    "Desvio relativo de N(t) em função do tamanho da amostra") },
            };
        }

        string CursorTexto(double x, double y, int indice)
        {
            string u = resultado.Cfg.Unidade;
            if (Vista == "Trajetórias") return "t = " + Fmt.Auto(x) + " " + u + "    N = " + Fmt.Auto(y);
            if (Vista == "Meia-vida estimada") return "t½ = " + Fmt.Auto(x) + " " + u;
            if (Vista == "Distribuição de N(t)") return "N = " + Fmt.Auto(x) + "    probabilidade = " + Fmt.Auto(y, 3);
            return "N₀ = " + Fmt.Auto(x) + "    desvio relativo = " + Fmt.Pct(y, 2);
        }

        protected override void DesenharVista()
        {
            if (resultado == null) return;
            ErroEntrada falha = null;
            try { if (Vista == "Flutuação e N₀") Escala(); }
            catch (ErroEntrada e) { falha = e; }
            if (falha != null)
            {
                Folha.Mensagem(falha.Message, "Desvio relativo de N(t) em função do tamanho da amostra");
                return;
            }
            var d = Desenhos()[Vista];
            Folha.Figura(d.Item1, d.Item2, FontePadrao(resultado.Semente), CursorTexto);
        }

        // ------------------------------------------------------------ exportação

        List<KeyValuePair<string, string>> Parametros()
        {
            var r = resultado;
            string nome = Unidades.Nome(r.Cfg.Unidade);
            return new List<KeyValuePair<string, string>>
            {
                Par("Amostra", NomeAmostra()), Par("Núcleos iniciais por repetição", Fmt.Inteiro(r.Cfg.N0)),
                Par("Meia-vida", Fmt.Auto(r.Cfg.MeiaVida) + " " + nome), Par("Duração", Fmt.Auto(r.Cfg.Duracao) + " " + nome),
                Par("Passos", Fmt.Inteiro(r.Cfg.Passos)), Par("Repetições", Fmt.Inteiro(r.Repeticoes)),
                Par("Semente", r.Semente.ToString())
            };
        }

        public override DadosCsv DadosCsv()
        {
            var r = resultado;
            if (r == null) return null;
            return new DadosCsv
            {
                Cabecalho = new[] { "t (" + Unidades.Nome(r.Cfg.Unidade) + ")", "media", "desvio padrao", "percentil 2,5",
                                    "percentil 97,5", "analitico" },
                Linhas = Enumerable.Range(0, r.T.Length)
                                   .Select(k => new object[] { r.T[k], r.Media[k], r.Desvio[k], r.Baixo95[k], r.Alto95[k], r.Analitico[k] })
                                   .ToList(),
                Metadados = Parametros()
            };
        }

        public override Secao SecaoRelatorio()
        {
            var r = resultado;
            if (r == null) return null;
            string fonte = FontePadrao(r.Semente);
            var secao = new Secao { Titulo = "Análise de Monte Carlo", Parametros = Parametros() };
            secao.Texto.Add("O mesmo experimento foi repetido " + Fmt.Inteiro(r.Repeticoes) + " vezes. Em cada repetição a meia-vida " +
                            "foi estimada pelo ajuste de ln N contra o tempo. A dispersão dessas estimativas mostra quanto um " +
                            "único experimento pode se afastar do valor verdadeiro só por causa do acaso.");
            secao.Texto.Add("A última figura confirma que o desvio relativo cai com a raiz quadrada do número inicial de núcleos, " +
                            "como prevê o modelo binomial.");
            string nome = Unidades.Nome(r.Cfg.Unidade);
            secao.Resultados.Add(Par("Meia-vida média", Fmt.ComIncerteza(r.MediaMeiaVida, r.ErroPadrao, nome)));
            secao.Resultados.Add(Par("Intervalo de 95 %", Fmt.Auto(r.Ic95Baixo) + " a " + Fmt.Auto(r.Ic95Alto) + " " + nome));
            secao.Resultados.Add(Par("Desvio-padrão entre repetições", Fmt.Auto(r.DesvioMeiaVida) + " " + nome));
            try
            {
                secao.Resultados.Add(Par("Inclinação de log(desvio relativo) × log(N₀)", Fmt.Num(Escala().Inclinacao, 3) + " (teoria −0,5)"));
                foreach (var d in Desenhos().Values) secao.Figuras.Add(new FiguraRelatorio(d.Item2, fonte, d.Item1));
            }
            catch (ErroEntrada)
            {
                foreach (var d in Desenhos().Where(x => x.Key != "Flutuação e N₀").Select(x => x.Value))
                    secao.Figuras.Add(new FiguraRelatorio(d.Item2, fonte, d.Item1));
            }
            return secao;
        }
    }
}
