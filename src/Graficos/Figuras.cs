using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using DecRad.Fisica;

namespace DecRad.Graficos
{
    /// <summary>Monta cada figura do programa a partir dos resultados. Cada função recebe a paleta do tema.</summary>
    public static class Figuras
    {
        const int PoucosPontos = 120;
        static readonly float[] Tracejado = { 6, 3 };
        static readonly float[] Pontilhado = { 1, 2.2f };
        static readonly float[] TracoMedio = { 5, 3 };
        static readonly float[] PontilhadoCadeia = { 1, 2.4f };

        static string RotuloTempo(string unidade) { return "Tempo (" + Unidades.Nome(unidade) + ")"; }

        static double[] D(long[] v)
        {
            var r = new double[v.Length];
            for (int i = 0; i < v.Length; i++) r[i] = v[i];
            return r;
        }

        /// <summary>Limites do eixo y; <paramref name="folga"/> reserva espaço acima das curvas para a legenda.</summary>
        static void LimitesY(Eixo ax, IEnumerable<double[]> series, bool log, double nRef, double folga = 1.06)
        {
            var valores = new List<double>();
            foreach (var s in series)
                foreach (double v in s)
                    if (!double.IsNaN(v) && !double.IsInfinity(v)) valores.Add(v);
            double topo = Math.Max(valores.Count > 0 ? valores.Max() : nRef, nRef);
            if (log)
            {
                var positivos = valores.Where(v => v > 0).ToList();
                double baixo = positivos.Count > 0 ? Math.Max(positivos.Min() * 0.6, 0.5) : 0.5;
                double decadas = topo > baixo ? Math.Log10(topo / baixo) : 1;
                ax.YMin = baixo;
                ax.YMax = topo * Math.Pow(10, decadas * (folga - 1) + 0.25);
            }
            else
            {
                double baixo = valores.Count > 0 ? Math.Min(0.0, valores.Min() * 1.08) : 0.0;
                ax.YMin = baixo;
                ax.YMax = topo * folga;
            }
        }

        static void Dados(Eixo ax, double[] t, double[] y, Paleta p, string rotulo, Color? cor = null, float tamanho = 3.4f)
        {
            Color c = cor ?? p["dados"];
            if (t.Length <= PoucosPontos) ax.Pontos(t, y, c, tamanho, rotulo, 3);
            else ax.Linha(t, y, c, 1.1f, null, rotulo, 3);
        }

        // ------------------------------------------------------------------ simulação simples

        public static Figura SimulacaoN(ResultadoSimulacao r, Paleta p, ICollection<string> metodos, bool log)
        {
            var fig = new Figura();
            var ax = fig.NovoEixo();
            ax.LogY = log;
            var cfg = r.Cfg;
            double[] denso = Mat.Linspace(0, cfg.Duracao, 600);
            bool poucos = r.T.Length <= 40;
            var mostradas = new List<double[]>();
            if (metodos.Contains("analitico"))
            {
                double[] curva = Decaimento.Analitico(cfg.N0, cfg.Lam, denso);
                ax.Linha(denso, curva, p["teoria"], 1.7f, null, "Solução analítica", 2);
                mostradas.Add(curva);
            }
            if (metodos.Contains("euler"))
            {
                var s = ax.Linha(r.T, r.Euler, p["metodo1"], 1.3f, Tracejado, "Euler explícito", 3);
                if (poucos) { s.Marcador = 's'; s.TamMarcador = 3; }
                mostradas.Add(r.Euler);
            }
            if (metodos.Contains("rk4"))
            {
                var s = ax.Linha(r.T, r.Rk4, p["metodo2"], 2.0f, Pontilhado, "Runge–Kutta de 4ª ordem", 3);
                if (poucos) { s.Marcador = '^'; s.TamMarcador = 3.4f; }
                mostradas.Add(r.Rk4);
            }
            if (metodos.Contains("estocastico"))
            {
                double[] est = r.EstocasticoDouble;
                Dados(ax, r.T, est, p, "Simulação estocástica");
                mostradas.Add(est);
            }
            ax.XMin = 0;
            ax.XMax = cfg.Duracao;
            LimitesY(ax, mostradas, log, cfg.N0);
            ax.RotuloX = RotuloTempo(cfg.Unidade);
            ax.RotuloY = "Núcleos remanescentes, N";
            if (cfg.MeiaVida <= cfg.Duracao)
                ax.Construir(cfg.MeiaVida, cfg.N0 / 2.0, "t½ = " + Fmt.Auto(cfg.MeiaVida) + " " + Unidades.Nome(cfg.Unidade), p["destaque"]);
            ax.PosLegenda = "upper right";
            return fig;
        }

        public static Figura SimulacaoAtividade(ResultadoSimulacao r, Paleta p, bool log)
        {
            var fig = new Figura();
            var ax = fig.NovoEixo();
            ax.LogY = log;
            var cfg = r.Cfg;
            double[] meio, contagem;
            r.AtividadeEmpirica(out meio, out contagem);
            double[] denso = Mat.Linspace(0, cfg.Duracao, 600);
            double[] teorica = Decaimento.Analitico(cfg.N0, cfg.Lam, denso).Select(v => cfg.Lam * v).ToArray();
            ax.Linha(denso, teorica, p["teoria"], 1.7f, null, "A = λ·N₀·e^(−λt)", 2);
            ax.Pontos(meio, contagem, p["dados"], meio.Length > 60 ? 2.8f : 3.6f, "Decaimentos contados por passo ÷ Δt", 3);
            ax.XMin = 0;
            ax.XMax = cfg.Duracao;
            LimitesY(ax, new[] { teorica, contagem }, log, teorica[0]);
            ax.RotuloX = RotuloTempo(cfg.Unidade);
            ax.RotuloY = "Atividade (decaimentos por " + Unidades.Singular(cfg.Unidade) + ")";
            ax.PosLegenda = "upper right";
            return fig;
        }

        public static Figura SimulacaoLinearizacao(ResultadoSimulacao r, Paleta p)
        {
            var cfg = r.Cfg;
            var fig = new Figura { EspacoVertical = 0.06f };
            var ax = fig.NovoEixo(3f);
            var res = fig.NovoEixo(1.2f);
            var t = new List<double>();
            var lnN = new List<double>();
            for (int i = 0; i < r.T.Length; i++)
            {
                if (r.Estocastico[i] <= 0) continue;
                t.Add(r.T[i]);
                lnN.Add(Math.Log(r.Estocastico[i]));
            }
            double[] ta = t.ToArray(), ya = lnN.ToArray();
            Dados(ax, ta, ya, p, "ln N da simulação");
            var aj = r.Ajuste;
            if (aj != null)
            {
                double[] denso = Mat.Linspace(0, cfg.Duracao, 300);
                ax.Linha(denso, denso.Select(aj.Reta).ToArray(), p["teoria"], 1.5f, null,
                         "Reta ajustada: ln N = " + Fmt.Num(aj.Intercepto, 3) + " − " + Fmt.Auto(aj.Lam) + "·t", 2);
                string texto = "λ ajustado = " + Fmt.ComIncerteza(aj.Lam, aj.SigmaLam) + " " + cfg.Unidade + "⁻¹\n" +
                               "t½ = " + Fmt.ComIncerteza(aj.MeiaVida, aj.SigmaMeiaVida) + " " + Unidades.Nome(cfg.Unidade) + "\n" +
                               "R² = " + Fmt.Num(aj.R2, 5);
                ax.Texto(0.98, 0.70, texto, Alinh.Fim, Alinh.Inicio, null, true);
                double[] residuo = ta.Select((x, i) => ya[i] - aj.Reta(x)).ToArray();
                res.HLinha(0, p["teoria"], 1.0f);
                Dados(res, ta, residuo, p, null, null, 2.6f);
                double limite = residuo.Length > 0 ? Math.Max(residuo.Max(v => Math.Abs(v)) * 1.3, 1e-6) : 1;
                res.YMin = -limite;
                res.YMax = limite;
            }
            else
            {
                res.YMin = -1;
                res.YMax = 1;
            }
            ax.XMin = res.XMin = 0;
            ax.XMax = res.XMax = cfg.Duracao;
            ax.RotuloY = "ln N";
            res.RotuloY = "Resíduo";
            res.RotuloX = RotuloTempo(cfg.Unidade);
            ax.OcultarRotulosX = true;
            ax.PosLegenda = "upper right";
            return fig;
        }

        public static Figura SimulacaoErro(ResultadoSimulacao r, Paleta p)
        {
            var fig = new Figura();
            var ax = fig.NovoEixo();
            ax.LogY = true;
            var cfg = r.Cfg;
            var todos = new List<double>();
            var series = new[]
            {
                Tuple.Create(r.ErroEuler, p["metodo1"], Tracejado, "Euler explícito"),
                Tuple.Create(r.ErroRk4, p["metodo2"], (float[])null, "Runge–Kutta de 4ª ordem")
            };
            foreach (var s in series)
            {
                var tx = new List<double>();
                var ex = new List<double>();
                for (int i = 1; i < s.Item1.Length; i++)
                {
                    double e = s.Item1[i];
                    if (!double.IsNaN(e) && !double.IsInfinity(e) && e > 0) { tx.Add(r.T[i]); ex.Add(e); }
                }
                if (ex.Count == 0) continue;
                double final = ex[ex.Count - 1];
                string rotulo = s.Item4 + " (erro final " + (final >= 1e-4 ? Fmt.Pct(final, 2) : Fmt.Sci(final, 2)) + ")";
                ax.Linha(tx.ToArray(), ex.ToArray(), s.Item2, 1.6f, s.Item3, rotulo, 2);
                todos.AddRange(ex);
            }
            ax.XMin = 0;
            ax.XMax = cfg.Duracao;
            if (todos.Count > 0)
            {
                ax.YMin = Math.Max(todos.Min() * 0.3, 1e-17);
                ax.YMax = todos.Max() * 5;
            }
            ax.RotuloX = RotuloTempo(cfg.Unidade);
            ax.RotuloY = "Erro relativo  |N − N_exato| / N_exato";
            ax.Texto(0.02, 0.04, "λΔt = " + Fmt.Auto(cfg.LamDt), Alinh.Inicio, Alinh.Fim, p["tinta2"]);
            ax.PosLegenda = "lower right";
            return fig;
        }

        // ------------------------------------------------------------------ Monte Carlo

        public static Figura McEnvelope(ResultadoMonteCarlo mc, Paleta p, bool log, int individuais = 30)
        {
            var fig = new Figura();
            var ax = fig.NovoEixo();
            ax.LogY = log;
            double[] t = mc.T;
            int k = Math.Min(individuais, mc.Repeticoes);
            for (int i = 0; i < k; i++)
                ax.Linha(t, D(mc.Trajetorias[i]), p["dados"], 0.6f, null,
                         i == 0 ? "Trajetórias individuais (" + k + " de " + Fmt.Inteiro(mc.Repeticoes) + ")" : null, 1, 0.2f);
            ax.Faixa(t, mc.Baixo95, mc.Alto95, p["dados"], 0.10f, "Faixa com 95 % das trajetórias", 1);
            double[] mMenos = mc.Media.Select((m, i) => m - mc.Desvio[i]).ToArray();
            double[] mMais = mc.Media.Select((m, i) => m + mc.Desvio[i]).ToArray();
            ax.Faixa(t, mMenos, mMais, p["dados"], 0.22f, "Média ± 1 desvio-padrão", 2);
            ax.Linha(t, mc.Media, p["dados"], 1.7f, null, "Média das repetições", 3);
            ax.Linha(t, mc.Analitico, p["teoria"], 1.3f, TracoMedio, "Solução analítica", 4);
            ax.XMin = 0;
            ax.XMax = mc.Cfg.Duracao;
            LimitesY(ax, new[] { mc.Alto95, mc.Baixo95 }, log, mc.Cfg.N0);
            ax.RotuloX = RotuloTempo(mc.Cfg.Unidade);
            ax.RotuloY = "Núcleos remanescentes, N";
            ax.PosLegenda = "upper right";
            return fig;
        }

        public static Figura McMeiasVidas(ResultadoMonteCarlo mc, Paleta p)
        {
            var fig = new Figura();
            var ax = fig.NovoEixo();
            double[] mv = mc.MeiasVidas;
            string nome = Unidades.Nome(mc.Cfg.Unidade);
            if (mv.Length < 2)
            {
                ax.Mensagem = "Poucas repetições válidas para o histograma.";
                return fig;
            }
            int caixas = (int)Math.Max(10, Math.Min(45, Math.Sqrt(mv.Length)));
            double lo = mv.Min(), hi = mv.Max();
            if (hi <= lo) hi = lo + 1e-9 * Math.Max(1, Math.Abs(lo));
            ax.Histograma(mv, Mat.Linspace(lo, hi, caixas + 1), true, p["dados"], 0.25f,
                          "Meias-vidas estimadas (" + Fmt.Inteiro(mv.Length) + " ajustes)", 2);
            double media = Mat.Media(mv), desvio = Mat.Desvio(mv);
            double[] x = Mat.Linspace(lo, hi, 300);
            ax.Linha(x, x.Select(v => Estatistica.PdfNormal(v, media, desvio)).ToArray(), p["teoria"], 1.5f, null,
                     "Normal com a mesma média e desvio", 3);
            ax.VLinha(mc.Cfg.MeiaVida, p["destaque"], 1.5f, null, "Valor verdadeiro: " + Fmt.Auto(mc.Cfg.MeiaVida) + " " + nome, 4);
            ax.VLinha(mc.MediaMeiaVida, p["dados"], 1.3f, TracoMedio,
                      "Média: " + Fmt.ComIncerteza(mc.MediaMeiaVida, mc.ErroPadrao, nome), 4);
            ax.RotuloX = "Meia-vida estimada pelo ajuste (" + nome + ")";
            ax.RotuloY = "Densidade de probabilidade";
            ax.PosLegenda = "upper right";
            return fig;
        }

        public static Figura McDistribuicao(ResultadoMonteCarlo mc, int indice, Paleta p)
        {
            var fig = new Figura();
            var ax = fig.NovoEixo();
            double[] valores = mc.Coluna(indice);
            long n0 = mc.Cfg.N0;
            double q = mc.Q(indice);
            double media = n0 * q, desvio = Math.Sqrt(n0 * q * (1 - q));
            string instante = Fmt.Auto(mc.T[indice]) + " " + Unidades.Nome(mc.Cfg.Unidade);
            if (desvio < 12)
            {
                long k0 = (long)Math.Max(0, valores.Min() - 2), k1 = (long)valores.Max() + 2;
                var bordas = new List<double>();
                for (long k = k0; k <= k1 + 1; k++) bordas.Add(k - 0.5);
                ax.Histograma(valores, bordas.ToArray(), true, p["dados"], 0.25f, "Simulação", 2);
                var ks = new List<double>();
                var pmf = new List<double>();
                for (long k = k0; k <= k1; k++) { ks.Add(k); pmf.Add(Estatistica.PmfBinomial(n0, q, k)); }
                ax.Segmentos(ks.ToArray(), new double[ks.Count], pmf.ToArray(), p["teoria"], 1.2f, 3);
                ax.Pontos(ks.ToArray(), pmf.ToArray(), p["teoria"], 4f, "Binomial(N₀, q), exata", 3);
            }
            else
            {
                int caixas = (int)Math.Max(12, Math.Min(45, Math.Sqrt(valores.Length)));
                double lo = valores.Min(), hi = valores.Max();
                if (hi <= lo) hi = lo + 1;
                ax.Histograma(valores, Mat.Linspace(lo, hi, caixas + 1), true, p["dados"], 0.25f, "Simulação", 2);
                double[] x = Mat.Linspace(media - 4.5 * desvio, media + 4.5 * desvio, 300);
                ax.Linha(x, x.Select(v => Estatistica.PdfNormal(v, media, desvio)).ToArray(), p["teoria"], 1.6f, null,
                         "Aproximação normal da binomial", 3);
            }
            ax.VLinha(media, p["destaque"], 1.2f, TracoMedio, "N₀·q = " + Fmt.Auto(media), 4);
            ax.RotuloX = "Núcleos remanescentes em t = " + instante;
            ax.RotuloY = "Probabilidade";
            ax.PosLegenda = "upper right";
            return fig;
        }

        public static Figura McEscala(EscalaFlutuacao esc, Paleta p)
        {
            var fig = new Figura();
            var ax = fig.NovoEixo();
            ax.LogX = true;
            ax.LogY = true;
            ax.Linha(esc.N0s, esc.CvTeorico, p["teoria"], 1.6f, null, "Teoria: √[(1 − q) / (N₀·q)]", 2);
            ax.Pontos(esc.N0s, esc.CvObservado, p["dados"], 5f, "Simulação", 3);
            ax.Texto(0.03, 0.06, "Inclinação ajustada: " + Fmt.Num(esc.Inclinacao, 3) + "  (teoria: −0,5)", Alinh.Inicio, Alinh.Fim, p["tinta2"]);
            ax.RotuloX = "Quantidade inicial de núcleos, N₀";
            ax.RotuloY = "Desvio relativo de N(t)  (desvio ÷ média)";
            ax.PosLegenda = "upper right";
            return fig;
        }

        // ------------------------------------------------------------------ cadeias

        static Color[] CoresCadeia(Paleta p) { return new[] { p["dados"], p["filho"], p["final"] }; }

        static void Amostrar(double[] t, double[] y, int maximo, out double[] ts, out double[] ys)
        {
            int passo = Math.Max(1, t.Length / maximo);
            var a = new List<double>();
            var b = new List<double>();
            for (int i = 0; i < t.Length; i += passo) { a.Add(t[i]); b.Add(y[i]); }
            ts = a.ToArray();
            ys = b.ToArray();
        }

        static double[] Col(double[][] m, int c) { return m.Select(l => l[c]).ToArray(); }
        static double[] Col(long[][] m, int c) { return m.Select(l => (double)l[c]).ToArray(); }

        public static Figura CadeiaPopulacoes(ResultadoCadeia r, Paleta p, string[] nomes, ICollection<string> metodos, bool log)
        {
            var fig = new Figura();
            var ax = fig.NovoEixo();
            ax.LogY = log;
            var cfg = r.Cfg;
            double[] denso = Mat.Linspace(0, cfg.Duracao, 800);
            double[][] exata = Cadeias.Bateman(cfg, denso);
            Color[] cores = CoresCadeia(p);
            var todas = new List<double[]>();
            for (int i = 0; i < 3; i++)
            {
                double[] y = Col(exata, i);
                todas.Add(y);
                ax.Linha(denso, y, cores[i], 1.6f, null, null, 4);
                if (metodos.Contains("estocastico"))
                {
                    double[] ts, ys;
                    Amostrar(r.T, Col(r.Estocastico, i), 110, out ts, out ys);
                    ax.Pontos(ts, ys, cores[i], 2.4f, null, 3, 0.55f);
                }
                if (metodos.Contains("rk4"))
                    ax.Linha(r.T, Col(r.Rk4, i), cores[i], 2.2f, PontilhadoCadeia, null, 5, 0.9f);
            }
            ax.XMin = 0;
            ax.XMax = cfg.Duracao;
            LimitesY(ax, todas, log, cfg.N0, 1.32);
            ax.RotuloX = RotuloTempo(cfg.Unidade);
            ax.RotuloY = "Número de núcleos";
            if (r.TMax <= cfg.Duracao)
                ax.Construir(r.TMax, r.NbMax, "máximo do filho em " + Fmt.Auto(r.TMax) + " " + Unidades.Nome(cfg.Unidade), p["filho"]);
            var itens = new List<ItemLegenda>();
            for (int i = 0; i < 3; i++) itens.Add(new ItemLegenda { Rotulo = nomes[i], Cor = cores[i], Largura = 2.2f });
            itens.Add(new ItemLegenda { Rotulo = "Bateman (analítica)", Cor = p["tinta2"], Largura = 1.6f });
            if (metodos.Contains("estocastico"))
                itens.Add(new ItemLegenda { Rotulo = "Simulação estocástica", Cor = p["tinta2"], Linha = false, Marcador = 'o', TamMarcador = 3.5f });
            if (metodos.Contains("rk4"))
                itens.Add(new ItemLegenda { Rotulo = "Runge–Kutta de 4ª ordem", Cor = p["tinta2"], Largura = 2f, Traco = new[] { 1f, 2f } });
            ax.LegendaManual = itens;
            ax.PosLegenda = "upper center";
            ax.ColunasLegenda = 3;
            ax.EspacoColunas = 1.6f;
            return fig;
        }

        public static Figura CadeiaAtividades(ResultadoCadeia r, Paleta p, string[] nomes, ICollection<string> metodos, bool log)
        {
            var fig = new Figura();
            var ax = fig.NovoEixo();
            ax.LogY = log;
            var cfg = r.Cfg;
            double[] denso = Mat.Linspace(0, cfg.Duracao, 800);
            double[][] ativ = Cadeias.Bateman(cfg, denso).Select(r.Atividades).ToArray();
            double[][] sorteio = r.Estocastico.Select(l => r.Atividades(new double[] { l[0], l[1], l[2] })).ToArray();
            Color[] cores = CoresCadeia(p);
            var todas = new List<double[]>();
            double maximo = 0;
            for (int i = 0; i < 2; i++)
            {
                double[] y = Col(ativ, i);
                todas.Add(y);
                maximo = Math.Max(maximo, y.Max());
                ax.Linha(denso, y, cores[i], 1.7f, null, "Atividade de " + nomes[i], 4);
                if (metodos.Contains("estocastico"))
                {
                    double[] ts, ys;
                    Amostrar(r.T, Col(sorteio, i), 110, out ts, out ys);
                    ax.Pontos(ts, ys, cores[i], 2.4f, null, 3, 0.55f);
                }
            }
            ax.XMin = 0;
            ax.XMax = cfg.Duracao;
            LimitesY(ax, todas, log, maximo);
            ax.RotuloX = RotuloTempo(cfg.Unidade);
            ax.RotuloY = "Atividade (decaimentos por " + Unidades.Singular(cfg.Unidade) + ")";
            ax.PosLegenda = "upper right";
            return fig;
        }

        public static Figura CadeiaRazao(ResultadoCadeia r, Paleta p, string[] nomes)
        {
            var fig = new Figura();
            var ax = fig.NovoEixo();
            var cfg = r.Cfg;
            double[] denso = Mat.Linspace(0, cfg.Duracao, 800).Skip(1).ToArray();
            double[] razao = Cadeias.Bateman(cfg, denso).Select(l => { var a = r.Atividades(l); return a[1] / a[0]; }).ToArray();
            ax.Linha(denso, razao, p["filho"], 1.8f, null, "A(" + nomes[1] + ") ÷ A(" + nomes[0] + ")", 2);
            double req = r.RazaoEquilibrio ?? 0;
            if (r.RazaoEquilibrio.HasValue)
                ax.HLinha(req, p["teoria"], 1.2f, TracoMedio, "Valor de equilíbrio: b·λB/(λB − λA) = " + Fmt.Num(req, 4));
            ax.XMin = 0;
            ax.XMax = cfg.Duracao;
            double maxRazao = razao.Where(v => !double.IsNaN(v) && !double.IsInfinity(v)).DefaultIfEmpty(1).Max();
            ax.YMin = 0;
            ax.YMax = Math.Max(maxRazao, req) * 1.12;
            ax.RotuloX = RotuloTempo(cfg.Unidade);
            ax.RotuloY = "Razão entre as atividades";
            ax.PosLegenda = "lower right";
            return fig;
        }

        // ------------------------------------------------------------------ calculadora e animação

        public static Figura Calculo(Calculo c, Paleta p)
        {
            var fig = new Figura();
            var ax = fig.NovoEixo();
            ax.Linha(c.CurvaX, c.CurvaY, p["teoria"], 1.8f, null, null, 2);
            ax.XMin = 0;
            ax.XMax = c.CurvaX.Max();
            ax.YMin = 0;
            ax.YMax = c.CurvaY.Max() * 1.06;
            ax.RotuloX = c.EixoX;
            ax.RotuloY = c.EixoY;
            if (c.PontoX.HasValue && c.PontoY.HasValue) ax.Construir(c.PontoX.Value, c.PontoY.Value, c.RotuloPonto, p["destaque"]);
            return fig;
        }

        public static Figura Animacao(IList<int> historico, int n, double prob, Paleta p)
        {
            var fig = new Figura();
            var ax = fig.NovoEixo();
            int limite = Math.Max(historico.Count + 5, (int)(5 * Mat.LN2 / -Mat.Log1p(-prob)) + 1);
            double[] k = Enumerable.Range(0, limite + 1).Select(i => (double)i).ToArray();
            ax.Linha(k, k.Select(i => n * Math.Pow(1 - prob, i)).ToArray(), p["teoria"], 1.4f, TracoMedio, "Esperado: N₀(1 − p)ᵏ", 2);
            var s = ax.Linha(Enumerable.Range(0, historico.Count).Select(i => (double)i).ToArray(),
                             historico.Select(v => (double)v).ToArray(), p["dados"], 1.6f, null, "Contagem na tela", 3);
            s.Marcador = 'o';
            s.TamMarcador = 2.6f;
            ax.XMin = 0;
            ax.XMax = limite;
            ax.YMin = 0;
            ax.YMax = n * 1.05;
            ax.RotuloX = "Passo";
            ax.RotuloY = "Restantes";
            ax.PosLegenda = "upper right";
            return fig;
        }
    }
}
