using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace DecRad.Fisica
{
    /// <summary>Repetição da simulação estocástica (método de Monte Carlo) e análise das flutuações.</summary>
    public sealed class ResultadoMonteCarlo
    {
        public const long LimitePontos = 2000000; // repetições × (passos + 1)

        public readonly Configuracao Cfg;
        public readonly int Repeticoes;
        public readonly long Semente;
        public readonly double[] T, Analitico;
        public readonly long[][] Trajetorias;     // [repetição][passo]
        public readonly double[] LamEstimados;    // λ ajustado em cada repetição
        public readonly double TempoCalculo;

        double[] media, desvio, baixo95, alto95, meiasVidas;

        public ResultadoMonteCarlo(Configuracao cfg, int repeticoes, long semente, double[] t, long[][] trajetorias,
                                   double[] analitico, double[] lam, double tempo)
        {
            Cfg = cfg; Repeticoes = repeticoes; Semente = semente; T = t; Trajetorias = trajetorias;
            Analitico = analitico; LamEstimados = lam; TempoCalculo = tempo;
        }

        public double[] Coluna(int indice)
        {
            var c = new double[Repeticoes];
            for (int r = 0; r < Repeticoes; r++) c[r] = Trajetorias[r][indice];
            return c;
        }

        void CalcularMomentos()
        {
            int n = T.Length;
            media = new double[n]; desvio = new double[n]; baixo95 = new double[n]; alto95 = new double[n];
            for (int k = 0; k < n; k++)
            {
                double[] c = Coluna(k);
                media[k] = Mat.Media(c);
                desvio[k] = Mat.Desvio(c);
                Array.Sort(c);
                baixo95[k] = Mat.PercentilOrdenado(c, 2.5);
                alto95[k] = Mat.PercentilOrdenado(c, 97.5);
            }
        }

        public double[] Media { get { if (media == null) CalcularMomentos(); return media; } }
        public double[] Desvio { get { if (desvio == null) CalcularMomentos(); return desvio; } }
        public double[] Baixo95 { get { if (baixo95 == null) CalcularMomentos(); return baixo95; } }
        public double[] Alto95 { get { if (alto95 == null) CalcularMomentos(); return alto95; } }

        public double[] MeiasVidas
        {
            get
            {
                if (meiasVidas == null)
                {
                    var lista = new List<double>();
                    foreach (double lam in LamEstimados)
                        if (!double.IsNaN(lam) && !double.IsInfinity(lam) && lam > 0) lista.Add(Mat.LN2 / lam);
                    meiasVidas = lista.ToArray();
                }
                return meiasVidas;
            }
        }

        public double MediaMeiaVida { get { return MeiasVidas.Length > 0 ? Mat.Media(MeiasVidas) : double.NaN; } }

        public double DesvioMeiaVida { get { return MeiasVidas.Length > 1 ? Mat.Desvio(MeiasVidas) : double.NaN; } }

        public double ErroPadrao
        {
            get
            {
                int n = MeiasVidas.Length;
                return n > 1 ? DesvioMeiaVida / Math.Sqrt(n) : double.NaN;
            }
        }

        public double Ic95Baixo { get { return MediaMeiaVida - Estatistica.Z95 * ErroPadrao; } }
        public double Ic95Alto { get { return MediaMeiaVida + Estatistica.Z95 * ErroPadrao; } }

        /// <summary>Probabilidade de um núcleo sobreviver até T[indice].</summary>
        public double Q(int indice) { return Math.Exp(-Cfg.Lam * T[indice]); }

        public double CvObservado(int indice)
        {
            double m = Media[indice];
            return m > 0 ? Desvio[indice] / m : double.NaN;
        }

        public double CvTeorico(int indice)
        {
            double q = Q(indice);
            return q > 0 ? Math.Sqrt((1 - q) / (Cfg.N0 * q)) : double.NaN;
        }

        public int IndiceMaisProximo(double instante)
        {
            int i = (int)Math.Round(instante / Cfg.Dt);
            return Math.Max(0, Math.Min(Cfg.Passos, i));
        }
    }

    public sealed class EscalaFlutuacao
    {
        public double[] N0s, CvObservado, CvTeorico;
        public double Q, Instante;
        public double Inclinacao; // expoente ajustado em log(cv) × log(N₀); a teoria prevê −1/2
    }

    public static class MonteCarlo
    {
        public static void ValidarTamanho(long repeticoes, int passos)
        {
            if (repeticoes < 10 || repeticoes > 10000) throw new ErroEntrada("Use entre 10 e 10.000 repetições.");
            if (repeticoes * (long)(passos + 1) > ResultadoMonteCarlo.LimitePontos)
                throw new ErroEntrada("Simulação grande demais para a memória: reduza as repetições " +
                                      "ou os passos (repetições × passos até 2 milhões).");
        }

        public static ResultadoMonteCarlo Executar(Configuracao cfg, long repeticoes)
        {
            cfg.Validar();
            ValidarTamanho(repeticoes, cfg.Passos);
            int rep = (int)repeticoes;
            var relogio = Stopwatch.StartNew();
            long semente;
            var rng = Gerador.Novo(cfg.Semente, out semente);
            double p = cfg.P;
            var matriz = new long[rep][];
            for (int r = 0; r < rep; r++) matriz[r] = Decaimento.Estocastico(cfg.N0, p, cfg.Passos, rng);
            double[] t = cfg.Tempos();
            var lam = new double[rep];
            for (int r = 0; r < rep; r++) lam[r] = Estatistica.LamPonderado(t, matriz[r]);
            return new ResultadoMonteCarlo(cfg, rep, semente, t, matriz, Decaimento.Analitico(cfg.N0, cfg.Lam, t),
                                           lam, relogio.Elapsed.TotalSeconds);
        }

        /// <summary>
        /// Desvio relativo de N(t*) em função de N₀. Para cada N₀ sorteamos diretamente
        /// N(t*) ~ Binomial(N₀, q), com q = e^(−λt*).
        /// </summary>
        public static EscalaFlutuacao Escala(double meiaVida, double instante, int repeticoes, long? semente)
        {
            var n0s = new List<double>();
            for (int i = 0; i < 16; i++)
            {
                double v = Math.Round(Math.Pow(10, 1 + 5.0 * i / 15.0));
                if (!n0s.Contains(v)) n0s.Add(v);
            }
            long usada;
            var rng = Gerador.Novo(semente, out usada);
            double q = Math.Exp(-Mat.LN2 / meiaVida * instante);
            if (!(q > 0 && q < 1))
                throw new ErroEntrada("Escolha um instante maior que zero e dentro do intervalo simulado.");
            var obs = new double[n0s.Count];
            var teo = new double[n0s.Count];
            for (int j = 0; j < n0s.Count; j++)
            {
                long n0 = (long)n0s[j];
                var amostra = new double[repeticoes];
                for (int r = 0; r < repeticoes; r++) amostra[r] = rng.Binomial(n0, q);
                double m = Mat.Media(amostra);
                obs[j] = m > 0 ? Mat.Desvio(amostra) / m : double.NaN;
                teo[j] = Math.Sqrt((1 - q) / (n0 * q));
            }
            var lx = new List<double>();
            var ly = new List<double>();
            for (int j = 0; j < obs.Length; j++)
            {
                if (!double.IsNaN(obs[j]) && !double.IsInfinity(obs[j]) && obs[j] > 0)
                {
                    lx.Add(Math.Log(n0s[j]));
                    ly.Add(Math.Log(obs[j]));
                }
            }
            double inclinacao = lx.Count >= 2 ? Estatistica.Inclinacao(lx.ToArray(), ly.ToArray()) : double.NaN;
            return new EscalaFlutuacao
            {
                N0s = n0s.ToArray(), CvObservado = obs, CvTeorico = teo, Q = q, Instante = instante,
                Inclinacao = inclinacao
            };
        }
    }
}
