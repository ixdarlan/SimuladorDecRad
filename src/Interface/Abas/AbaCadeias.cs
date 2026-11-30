using System;
using System.Collections.Generic;
using System.Linq;
using DecRad.Exportacao;
using DecRad.Fisica;
using DecRad.Graficos;

namespace DecRad.Interface.Abas
{
    /// <summary>Aba Cadeias: pai → filho → produto final, com equações de Bateman, sorteio exato e RK4.</summary>
    public sealed class AbaCadeias : Aba
    {
        const string Personalizada = "Personalizada";
        ResultadoCadeia resultado;
        Cadeia preset;
        MenuOpcoes menu;
        DiagramaCadeia diagrama;
        Rotulo descricao;
        Campo campoPai, campoFilho, campoB, campoN0, campoDuracao, campoPassos, campoSemente;
        CaixaSelecao caixaEst, caixaRk4, caixaLog;

        public AbaCadeias(JanelaPrincipal app) : base(app) { }

        public override string Nome { get { return "Cadeias"; } }
        protected override string[] Vistas { get { return new[] { "Atividades", "Populações", "Razão das atividades", "Tabela" }; } }
        protected override string ArquivoPadrao { get { return "cadeia"; } }

        protected override void Montar()
        {
            var g = NovoGrupo("Cadeia", null, 18);
            menu = g.Corpo.Adicionar(new MenuOpcoes(Catalogo.Cadeias.Select(c => c.Rotulo).Concat(new[] { Personalizada }),
                                                    r => CadeiaEscolhida(r, true)));
            diagrama = g.Corpo.Adicionar(new DiagramaCadeia(), 12);
            descricao = g.Corpo.Adicionar(new Rotulo("", 12, false, true), 8);

            g = NovoGrupo("Meias-vidas");
            campoPai = g.Corpo.Adicionar(new Campo("Pai", "", "a", null, Editado, Executar));
            campoFilho = g.Corpo.Adicionar(new Campo("Filho", "", "h", null, Editado, Executar), 10);
            campoB = g.Corpo.Adicionar(new Campo("Razão de ramificação, b", "1",
                null, "Fração dos decaimentos do pai que produz o filho. O restante vai direto para o produto final.", Editado, Executar), 10);

            g = NovoGrupo("Amostra e tempo");
            campoN0 = g.Corpo.Adicionar(new Campo("Núcleos iniciais do pai", "100000", null, null, null, Executar));
            campoDuracao = g.Corpo.Adicionar(new Campo("Duração", "", "d", null, null, Executar), 10);
            campoPassos = g.Corpo.Adicionar(new Campo("Número de passos", "", null, null, null, Executar), 10);

            g = NovoGrupo("No gráfico", "A solução de Bateman aparece sempre, em linha contínua.");
            caixaEst = g.Corpo.Adicionar(new CaixaSelecao("Simulação estocástica (pontos)", true, DesenharVista), 3);
            caixaRk4 = g.Corpo.Adicionar(new CaixaSelecao("Runge–Kutta de 4ª ordem (pontilhado)", false, DesenharVista), 3);
            caixaLog = g.Corpo.Adicionar(new CaixaSelecao("Eixo vertical logarítmico", false, DesenharVista), 10);

            g = NovoGrupo("Semente aleatória");
            campoSemente = g.Corpo.Adicionar(new Campo("Semente (opcional)", "", null, null, null, Executar));

            BotaoPrincipal("Simular cadeia", Executar);
            AcoesPadrao();
            var primeira = Catalogo.Cadeias[0];
            menu.Definir(primeira.Rotulo);
            CadeiaEscolhida(primeira.Rotulo, false);
        }

        void CadeiaEscolhida(string rotulo, bool executar)
        {
            var cad = Catalogo.Cadeias.FirstOrDefault(c => c.Rotulo == rotulo);
            preset = cad;
            if (cad == null)
            {
                diagrama.Definir(null, BSeguro());
                descricao.Text = "Defina as meias-vidas do pai e do filho. O programa classifica o equilíbrio automaticamente.";
                return;
            }
            Isotopo pai = Catalogo.Todos[cad.Pai], filho = Catalogo.Todos[cad.Filho];
            campoPai.Definir(Fmt.Entrada(pai.MeiaVida));
            campoPai.DefinirUnidade(pai.Unidade);
            campoFilho.Definir(Fmt.Entrada(filho.MeiaVida));
            campoFilho.DefinirUnidade(filho.Unidade);
            campoB.Definir(Fmt.Entrada(cad.Ramificacao));
            campoDuracao.Definir(Fmt.Entrada(cad.Duracao));
            campoDuracao.DefinirUnidade(cad.Unidade);
            campoPassos.Definir(cad.Passos.ToString());
            diagrama.Definir(new[] { pai, filho, Catalogo.Todos[cad.Final] }, cad.Ramificacao);
            descricao.Text = cad.Descricao;
            if (executar) Executar();
        }

        double BSeguro()
        {
            try { return Math.Min(1.0, Math.Max(0.0, Fmt.LerNumero(campoB.Texto))); }
            catch (ErroEntrada) { return 1.0; }
        }

        static bool Perto(double a, double b) { return Math.Abs(a - b) <= 1e-9 * Math.Max(Math.Abs(a), Math.Abs(b)); }

        void Editado()
        {
            var cad = preset;
            if (cad == null)
            {
                diagrama.Definir(null, BSeguro());
                return;
            }
            Isotopo pai = Catalogo.Todos[cad.Pai], filho = Catalogo.Todos[cad.Filho];
            bool igual;
            try
            {
                igual = Perto(Fmt.LerNumero(campoPai.Texto), pai.MeiaVida) && campoPai.Unidade == pai.Unidade &&
                        Perto(Fmt.LerNumero(campoFilho.Texto), filho.MeiaVida) && campoFilho.Unidade == filho.Unidade &&
                        Perto(Fmt.LerNumero(campoB.Texto), cad.Ramificacao);
            }
            catch (ErroEntrada) { igual = false; }
            if (!igual)
            {
                preset = null;
                menu.Definir(Personalizada);
                diagrama.Definir(null, BSeguro());
                descricao.Text = "Cadeia personalizada.";
            }
        }

        ConfigCadeia Configuracao()
        {
            string unidade = campoDuracao.Unidade;
            double tPai = campoPai.Valor("meia-vida do pai"), tFilho = campoFilho.Valor("meia-vida do filho");
            if (tPai <= 0 || tFilho <= 0) throw new ErroEntrada("As meias-vidas precisam ser maiores que zero.");
            double? semente = campoSemente.Numero("semente", true, true);
            return new ConfigCadeia(campoN0.Inteiro("núcleos iniciais"), Unidades.Converter(tPai, campoPai.Unidade, unidade),
                                    Unidades.Converter(tFilho, campoFilho.Unidade, unidade), campoB.Valor("razão de ramificação"),
                                    campoDuracao.Valor("duração"), (int)Math.Min(int.MaxValue, campoPassos.Inteiro("número de passos")),
                                    unidade, semente.HasValue ? (long?)(long)semente.Value : null);
        }

        public override void Executar()
        {
            ResultadoCadeia r = null;
            if (!Tentar(() => r = Cadeias.Simular(Configuracao()))) return;
            resultado = r;
            Resultados.Definir(LinhasResultado());
            DesenharVista();
            Status("Cadeia simulada em " + Fmt.Num(r.TempoCalculo * 1000, 0) + " ms (semente " + r.Semente + ").", "ok");
        }

        string[] Nomes()
        {
            if (preset == null) return new[] { "pai", "filho", "produto final" };
            return new[] { preset.Pai, preset.Filho, preset.Final }.Select(k => Catalogo.Todos[k].Simbolo).ToArray();
        }

        List<KeyValuePair<string, string>> LinhasResultado()
        {
            var r = resultado;
            string nome = Unidades.Nome(r.Cfg.Unidade);
            double[] ativ = r.Atividades(r.Analitico[r.Analitico.Length - 1]);
            return new List<KeyValuePair<string, string>>
            {
                Par("Tipo de equilíbrio", Cadeias.Classificacoes[r.Classificacao]),
                Par("Máximo do filho", Fmt.Auto(r.TMax) + " " + nome),
                Par("Núcleos do filho no máximo", Fmt.Auto(r.NbMax)),
                Par("Razão das atividades no equilíbrio", r.RazaoEquilibrio.HasValue ? Fmt.Num(r.RazaoEquilibrio.Value, 4) : "não se aplica"),
                Par("Razão das atividades no fim", ativ[0] > 0 ? Fmt.Num(ativ[1] / ativ[0], 4) : "—"),
                Par("Maior erro relativo do RK4", r.ErroRk4Max != 0 ? Fmt.Sci(r.ErroRk4Max, 2) : "0")
            };
        }

        Dictionary<string, Tuple<Func<Paleta, Figura>, string>> Desenhos()
        {
            var r = resultado;
            var nomes = Nomes();
            bool log = caixaLog.Marcado;
            var metodos = new List<string> { "analitico" };
            if (caixaEst.Marcado) metodos.Add("estocastico");
            if (caixaRk4.Marcado) metodos.Add("rk4");
            string cadeia = string.Join(" → ", nomes);
            return new Dictionary<string, Tuple<Func<Paleta, Figura>, string>>
            {
                { "Populações", Tuple.Create<Func<Paleta, Figura>, string>(p => Figuras.CadeiaPopulacoes(r, p, nomes, metodos, log),
                                                                           "Número de núcleos na cadeia " + cadeia) },
                { "Atividades", Tuple.Create<Func<Paleta, Figura>, string>(p => Figuras.CadeiaAtividades(r, p, nomes, metodos, log),
                                                                           "Atividade do pai e do filho na cadeia " + cadeia) },
                { "Razão das atividades", Tuple.Create<Func<Paleta, Figura>, string>(p => Figuras.CadeiaRazao(r, p, nomes),
                                                                                     "Razão entre a atividade do filho e a do pai") },
            };
        }

        string CursorTexto(double x, double y, int i)
        {
            string rotulo = Vista == "Populações" ? "N" : Vista == "Atividades" ? "A" : "razão";
            return "t = " + Fmt.Auto(x) + " " + resultado.Cfg.Unidade + "    " + rotulo + " = " + Fmt.Auto(y);
        }

        protected override void DesenharVista()
        {
            if (resultado == null) return;
            string fonte = FontePadrao(resultado.Semente);
            if (Vista == "Tabela")
            {
                Folha.TabelaDeDados(Colunas(), Tabela(null), "Populações calculadas pela solução de Bateman e pelo sorteio", fonte);
                return;
            }
            var d = Desenhos()[Vista];
            Folha.Figura(d.Item1, d.Item2, fonte, CursorTexto);
        }

        string[] Colunas()
        {
            var n = Nomes();
            return new[] { "t (" + resultado.Cfg.Unidade + ")", n[0] + " exato", n[1] + " exato", n[2] + " exato",
                           n[0] + " sorteio", n[1] + " sorteio", n[2] + " sorteio" };
        }

        List<string[]> Tabela(int? maximo)
        {
            var r = resultado;
            return Indices(r.T.Length, maximo).Select(i => new[] { Fmt.Auto(r.T[i]) }
                .Concat(r.Analitico[i].Select(v => Fmt.Num(v, 1)))
                .Concat(r.Estocastico[i].Select(v => Fmt.Inteiro(v))).ToArray()).ToList();
        }

        List<KeyValuePair<string, string>> Parametros()
        {
            var cfg = resultado.Cfg;
            string nome = Unidades.Nome(cfg.Unidade);
            var n = Nomes();
            return new List<KeyValuePair<string, string>>
            {
                Par("Cadeia", string.Join(" → ", n)), Par("Meia-vida de " + n[0], Fmt.Auto(cfg.MeiaVidaPai) + " " + nome),
                Par("Meia-vida de " + n[1], Fmt.Auto(cfg.MeiaVidaFilho) + " " + nome),
                Par("Razão de ramificação", Fmt.Num(cfg.Ramificacao, 3)), Par("Núcleos iniciais do pai", Fmt.Inteiro(cfg.N0)),
                Par("Duração", Fmt.Auto(cfg.Duracao) + " " + nome), Par("Passos", Fmt.Inteiro(cfg.Passos)),
                Par("Semente", resultado.Semente.ToString())
            };
        }

        public override DadosCsv DadosCsv()
        {
            var r = resultado;
            if (r == null) return null;
            var n = Nomes();
            return new DadosCsv
            {
                Cabecalho = new[] { "t (" + Unidades.Nome(r.Cfg.Unidade) + ")", n[0] + " Bateman", n[1] + " Bateman", n[2] + " Bateman",
                                    n[0] + " sorteio", n[1] + " sorteio", n[2] + " sorteio", n[0] + " RK4", n[1] + " RK4", n[2] + " RK4" },
                Linhas = Enumerable.Range(0, r.T.Length).Select(i => new object[] { r.T[i] }
                    .Concat(r.Analitico[i].Cast<object>()).Concat(r.Estocastico[i].Cast<object>()).Concat(r.Rk4[i].Cast<object>()).ToArray()).ToList(),
                Metadados = Parametros()
            };
        }

        public override Secao SecaoRelatorio()
        {
            var r = resultado;
            if (r == null) return null;
            string fonte = FontePadrao(r.Semente);
            var secao = new Secao { Titulo = "Cadeia de decaimento", Parametros = Parametros(), Resultados = LinhasResultado() };
            foreach (var d in Desenhos().Values) secao.Figuras.Add(new FiguraRelatorio(d.Item2, fonte, d.Item1));
            secao.Texto.Add("Cadeia " + string.Join(" → ", Nomes()) + ". As populações foram calculadas pelas equações de Bateman, " +
                            "por um sorteio exato da cadeia de Markov a cada passo (multinomial para o pai e binomial para o " +
                            "filho) e pelo método de Runge–Kutta de 4ª ordem.");
            secao.Texto.Add("Classificação: " + Cadeias.Classificacoes[r.Classificacao].ToLower() + ".");
            secao.Tabelas.Add(new TabelaRelatorio("Populações da cadeia em instantes selecionados", fonte, Colunas(), Tabela(16)));
            return secao;
        }
    }
}
