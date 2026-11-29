using System;
using System.Collections.Generic;

namespace DecRad.Fisica
{
    /// <summary>Reta ln N = a − λ·t ajustada aos pontos de uma trajetória.</summary>
    public sealed class Ajuste
    {
        public double Lam, SigmaLam, Intercepto, R2;
        public int Pontos;

        public double MeiaVida { get { return Lam > 0 ? Mat.LN2 / Lam : double.PositiveInfinity; } }

        public double SigmaMeiaVida
        {
            get { return Lam > 0 ? Mat.LN2 * SigmaLam / (Lam * Lam) : double.PositiveInfinity; }
        }

        public double N0 { get { return Math.Exp(Intercepto); } }

        public double Reta(double t) { return Intercepto - Lam * t; }
    }

    /// <summary>Ajuste exponencial por mínimos quadrados ponderados e distribuições de probabilidade.</summary>
    public static class Estatistica
    {
        public const double Z95 = 1.959963984540054; // quantil 97,5 % da normal padrão

        /// <summary>
        /// Mínimos quadrados em ln N com peso N (a variância de ln N cai como 1/N).
        /// Pontos com N = 0 são descartados. Devolve null se sobrarem menos de 3 pontos.
        /// </summary>
        public static Ajuste AjustarExponencial(double[] t, double[] n)
        {
            var x = new List<double>();
            var y = new List<double>();
            var w = new List<double>();
            for (int i = 0; i < t.Length; i++)
            {
                if (n[i] > 0)
                {
                    x.Add(t[i]);
                    y.Add(Math.Log(n[i]));
                    w.Add(n[i]);
                }
            }
            int k = x.Count;
            if (k < 3) return null;
            double somaW = 0, sx = 0, sy = 0;
            for (int i = 0; i < k; i++) { somaW += w[i]; sx += w[i] * x[i]; sy += w[i] * y[i]; }
            double xm = sx / somaW, ym = sy / somaW;
            double sxx = 0, sxy = 0, syy = 0;
            for (int i = 0; i < k; i++)
            {
                double dx = x[i] - xm, dy = y[i] - ym;
                sxx += w[i] * dx * dx;
                sxy += w[i] * dx * dy;
                syy += w[i] * dy * dy;
            }
            if (!(sxx > 0)) return null;
            double inclinacao = sxy / sxx;
            double intercepto = ym - inclinacao * xm;
            double somaRes = 0;
            for (int i = 0; i < k; i++)
            {
                double r = y[i] - (intercepto + inclinacao * x[i]);
                somaRes += w[i] * r * r;
            }
            double s2 = k > 2 ? somaRes / (k - 2) : 0.0;
            double sigma = s2 > 0 ? Math.Sqrt(s2 / sxx) : 0.0;
            double r2 = syy > 0 ? 1 - somaRes / syy : 1.0;
            return new Ajuste { Lam = -inclinacao, SigmaLam = sigma, Intercepto = intercepto, R2 = r2, Pontos = k };
        }

        public static Ajuste AjustarExponencial(double[] t, long[] n)
        {
            var d = new double[n.Length];
            for (int i = 0; i < n.Length; i++) d[i] = n[i];
            return AjustarExponencial(t, d);
        }

        /// <summary>Mesmo ajuste para uma linha da matriz do Monte Carlo, devolvendo só λ (NaN se não houver pontos).</summary>
        public static double LamPonderado(double[] t, long[] n)
        {
            double somaW = 0, sx = 0, sy = 0;
            int contagem = 0;
            for (int i = 0; i < t.Length; i++)
            {
                if (n[i] <= 0) continue;
                double w = n[i];
                somaW += w;
                sx += w * t[i];
                sy += w * Math.Log(w);
                contagem++;
            }
            if (contagem < 3) return double.NaN;
            double xm = sx / somaW, ym = sy / somaW, sxx = 0, sxy = 0;
            for (int i = 0; i < t.Length; i++)
            {
                if (n[i] <= 0) continue;
                double w = n[i], dx = t[i] - xm;
                sxx += w * dx * dx;
                sxy += w * dx * (Math.Log(w) - ym);
            }
            if (!(sxx > 0)) return double.NaN;
            return -sxy / sxx;
        }

        /// <summary>P(X = k) para X ~ Binomial(n, q), calculada em escala logarítmica.</summary>
        public static double PmfBinomial(long n, double q, long k)
        {
            if (k < 0 || k > n) return 0;
            if (q <= 0) return k == 0 ? 1 : 0;
            if (q >= 1) return k == n ? 1 : 0;
            double logComb = Mat.LGamma(n + 1.0) - Mat.LGamma(k + 1.0) - Mat.LGamma(n - k + 1.0);
            return Math.Exp(logComb + k * Math.Log(q) + (n - k) * Mat.Log1p(-q));
        }

        public static double PdfNormal(double x, double media, double desvio)
        {
            double z = (x - media) / desvio;
            return Math.Exp(-0.5 * z * z) / (desvio * Math.Sqrt(2 * Math.PI));
        }

        /// <summary>Inclinação da reta de mínimos quadrados (polinômio de grau 1).</summary>
        public static double Inclinacao(double[] x, double[] y)
        {
            int n = x.Length;
            double mx = 0, my = 0;
            for (int i = 0; i < n; i++) { mx += x[i]; my += y[i]; }
            mx /= n; my /= n;
            double sxx = 0, sxy = 0;
            for (int i = 0; i < n; i++) { sxx += (x[i] - mx) * (x[i] - mx); sxy += (x[i] - mx) * (y[i] - my); }
            return sxy / sxx;
        }
    }
}
