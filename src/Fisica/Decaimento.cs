using System;
using System.Diagnostics;

namespace DecRad.Fisica
{
    /// <summary>
    /// Parâmetros de uma simulação de um único nuclídeo. O tempo é medido na unidade escolhida
    /// pelo usuário: λ, Δt e a duração usam essa mesma unidade.
    /// </summary>
    public sealed class Configuracao
    {
        public const long LimiteN0 = 1000000000000L;
        public const int LimitePassos = 20000;

        public readonly long N0;
        public readonly double MeiaVida, Duracao;
        public readonly int Passos;
        public readonly string Unidade;
        public readonly long? Semente;

        public Configuracao(long n0, double meiaVida, double duracao, int passos, string unidade = "a", long? semente = null)
        {
            N0 = n0; MeiaVida = meiaVida; Duracao = duracao; Passos = passos; Unidade = unidade; Semente = semente;
        }

        public double Lam { get { return Mat.LN2 / MeiaVida; } }
        public double Dt { get { return Duracao / Passos; } }
        public double LamDt { get { return Lam * Dt; } }

        /// <summary>Probabilidade de um núcleo decair durante um passo: 1 − e^(−λΔt).</summary>
        public double P { get { return -Mat.Expm1(-LamDt); } }

        public double LamPorSegundo { get { return Mat.LN2 / (MeiaVida * Unidades.Segundos(Unidade)); } }

        public double[] Tempos() { return Mat.Linspace(0.0, Duracao, Passos + 1); }

        public void Validar()
        {
            if (N0 < 1) throw new ErroEntrada("A amostra precisa ter pelo menos 1 núcleo.");
            if (N0 > LimiteN0) throw new ErroEntrada("Use no máximo 10¹² núcleos.");
            if (!(MeiaVida > 0 && !double.IsInfinity(MeiaVida)))
                throw new ErroEntrada("A meia-vida precisa ser um número positivo.");
            if (!(Duracao > 0 && !double.IsInfinity(Duracao)))
                throw new ErroEntrada("A duração precisa ser maior que zero.");
            if (Passos < 1 || Passos > LimitePassos) throw new ErroEntrada("Use entre 1 e 20.000 passos.");
        }
    }

    public static class Decaimento
    {
        /// <summary>
        /// Cada núcleo sobrevive a um passo com probabilidade 1 − p, de forma independente. O número de
        /// decaimentos no passo é Binomial(N, p); como a sobrevivência ao longo de Δt é exatamente e^(−λΔt),
        /// a amostragem é exata para qualquer tamanho de passo.
        /// </summary>
        public static long[] Estocastico(long n0, double p, int passos, Gerador rng)
        {
            var serie = new long[passos + 1];
            long n = n0;
            serie[0] = n;
            for (int k = 1; k <= passos; k++)
            {
                if (n > 0) n -= rng.Binomial(n, p);
                serie[k] = n;
            }
            return serie;
        }

        /// <summary>N(t) = N₀·e^(−λt).</summary>
        public static double[] Analitico(double n0, double lam, double[] t)
        {
            var r = new double[t.Length];
            for (int i = 0; i < t.Length; i++) r[i] = n0 * Math.Exp(-lam * t[i]);
            return r;
        }

        static double[] Produto(double[,] m, double[] y)
        {
            int n = y.Length;
            var r = new double[n];
            for (int i = 0; i < n; i++)
            {
                double s = 0;
                for (int j = 0; j < n; j++) s += m[i, j] * y[j];
                r[i] = s;
            }
            return r;
        }

        static double[] Soma(double[] a, double fator, double[] b)
        {
            var r = new double[a.Length];
            for (int i = 0; i < a.Length; i++) r[i] = a[i] + fator * b[i];
            return r;
        }

        /// <summary>Euler explícito para dy/dt = M·y. Erro global O(Δt).</summary>
        public static double[][] EulerLinear(double[,] m, double[] y0, double dt, int passos)
        {
            var saida = new double[passos + 1][];
            var y = (double[])y0.Clone();
            saida[0] = y;
            for (int k = 0; k < passos; k++)
            {
                y = Soma(y, dt, Produto(m, y));
                saida[k + 1] = y;
            }
            return saida;
        }

        /// <summary>Runge–Kutta clássico de 4ª ordem para dy/dt = M·y. Erro global O(Δt⁴).</summary>
        public static double[][] Rk4Linear(double[,] m, double[] y0, double dt, int passos)
        {
            var saida = new double[passos + 1][];
            var y = (double[])y0.Clone();
            saida[0] = y;
            double meio = dt / 2;
            for (int k = 0; k < passos; k++)
            {
                var k1 = Produto(m, y);
                var k2 = Produto(m, Soma(y, meio, k1));
                var k3 = Produto(m, Soma(y, meio, k2));
                var k4 = Produto(m, Soma(y, dt, k3));
                var novo = new double[y.Length];
                for (int i = 0; i < y.Length; i++)
                    novo[i] = y[i] + dt / 6 * (k1[i] + 2 * k2[i] + 2 * k3[i] + k4[i]);
                y = novo;
                saida[k + 1] = y;
            }
            return saida;
        }

        static double[] Coluna(double[][] m, int c)
        {
            var r = new double[m.Length];
            for (int i = 0; i < m.Length; i++) r[i] = m[i][c];
            return r;
        }

        public static ResultadoSimulacao Simular(Configuracao cfg)
        {
            cfg.Validar();
            var relogio = Stopwatch.StartNew();
            long semente;
            var rng = Gerador.Novo(cfg.Semente, out semente);
            double[] t = cfg.Tempos();
            long[] serie = Estocastico(cfg.N0, cfg.P, cfg.Passos, rng);
            double[] exata = Analitico(cfg.N0, cfg.Lam, t);
            var matriz = new double[,] { { -cfg.Lam } };
            double[] euler = Coluna(EulerLinear(matriz, new double[] { cfg.N0 }, cfg.Dt, cfg.Passos), 0);
            double[] rk4 = Coluna(Rk4Linear(matriz, new double[] { cfg.N0 }, cfg.Dt, cfg.Passos), 0);
            Ajuste ajuste = Estatistica.AjustarExponencial(t, serie);
            return new ResultadoSimulacao(cfg, semente, t, serie, exata, euler, rk4, ajuste,
                                          relogio.Elapsed.TotalSeconds);
        }
    }

    public sealed class ResultadoSimulacao
    {
        public readonly Configuracao Cfg;
        public readonly long Semente;
        public readonly double[] T, Analitico, Euler, Rk4;
        public readonly long[] Estocastico;
        public readonly Ajuste Ajuste;
        public readonly double TempoCalculo;

        public ResultadoSimulacao(Configuracao cfg, long semente, double[] t, long[] estocastico, double[] analitico,
                                  double[] euler, double[] rk4, Ajuste ajuste, double tempoCalculo)
        {
            Cfg = cfg; Semente = semente; T = t; Estocastico = estocastico; Analitico = analitico;
            Euler = euler; Rk4 = rk4; Ajuste = ajuste; TempoCalculo = tempoCalculo;
        }

        public long Restantes { get { return Estocastico[Estocastico.Length - 1]; } }

        public double FracaoRestante { get { return (double)Restantes / Cfg.N0; } }

        /// <summary>Instante, interpolado linearmente, em que a amostra simulada chegou à metade.</summary>
        public double? MeiaVidaObservada
        {
            get
            {
                double alvo = Cfg.N0 / 2.0;
                for (int i = 0; i < Estocastico.Length; i++)
                {
                    if (Estocastico[i] > alvo) continue;
                    if (i == 0) return 0.0;
                    double a = Estocastico[i - 1], b = Estocastico[i];
                    if (a == b) return T[i];
                    return T[i - 1] + (a - alvo) / (a - b) * Cfg.Dt;
                }
                return null;
            }
        }

        /// <summary>λ·N(t), em decaimentos por unidade de tempo.</summary>
        public double[] AtividadeTeorica
        {
            get
            {
                var r = new double[Analitico.Length];
                for (int i = 0; i < r.Length; i++) r[i] = Cfg.Lam * Analitico[i];
                return r;
            }
        }

        /// <summary>Decaimentos contados em cada passo divididos por Δt, no meio do intervalo.</summary>
        public void AtividadeEmpirica(out double[] meio, out double[] contagem)
        {
            int n = T.Length - 1;
            meio = new double[n];
            contagem = new double[n];
            for (int i = 0; i < n; i++)
            {
                meio[i] = T[i] + Cfg.Dt / 2;
                contagem[i] = (Estocastico[i] - Estocastico[i + 1]) / Cfg.Dt;
            }
        }

        public double AtividadeInicialBq { get { return Cfg.LamPorSegundo * Cfg.N0; } }

        double[] ErroRelativo(double[] serie)
        {
            var r = new double[serie.Length];
            for (int i = 0; i < r.Length; i++) r[i] = Math.Abs(serie[i] - Analitico[i]) / Analitico[i];
            return r;
        }

        public double[] ErroEuler { get { return ErroRelativo(Euler); } }

        public double[] ErroRk4 { get { return ErroRelativo(Rk4); } }

        /// <summary>Com λΔt > 1 o fator (1 − λΔt) fica negativo e o Euler gera populações negativas.</summary>
        public bool EulerInstavel { get { return Cfg.LamDt > 1; } }

        public double[] EstocasticoDouble
        {
            get
            {
                var r = new double[Estocastico.Length];
                for (int i = 0; i < r.Length; i++) r[i] = Estocastico[i];
                return r;
            }
        }
    }
}
