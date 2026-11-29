using System;
using System.Security.Cryptography;

namespace DecRad.Fisica
{
    /// <summary>Erro de entrada do usuário (equivale ao ValueError da versão em Python).</summary>
    public class ErroEntrada : Exception
    {
        public ErroEntrada(string mensagem) : base(mensagem) { }
    }

    /// <summary>Funções que o .NET Framework não oferece com a precisão necessária.</summary>
    public static class Mat
    {
        public const double LN2 = 0.69314718055994530942;

        /// <summary>ln(1 + x) sem perder precisão para x pequeno.</summary>
        public static double Log1p(double x)
        {
            if (double.IsNaN(x)) return x;
            if (x == -1) return double.NegativeInfinity;
            if (x < -1) return double.NaN;
            if (double.IsPositiveInfinity(x)) return x;
            double u = 1.0 + x;
            if (u == 1.0) return x;
            return Math.Log(u) * x / (u - 1.0);
        }

        /// <summary>e^x − 1 sem perder precisão para x pequeno.</summary>
        public static double Expm1(double x)
        {
            if (double.IsNaN(x)) return x;
            if (Math.Abs(x) < 1e-5) return x + 0.5 * x * x + x * x * x / 6.0;
            double u = Math.Exp(x);
            if (double.IsInfinity(u)) return u;
            if (u == 1.0) return x;
            double um1 = u - 1.0;
            if (um1 == -1.0) return -1.0;
            return um1 * x / Math.Log(u);
        }

        static readonly double[] Lanczos =
        {
            0.99999999999980993, 676.5203681218851, -1259.1392167224028, 771.32342877765313,
            -176.61502916214059, 12.507343278686905, -0.13857109526572012, 9.9843695780195716e-6,
            1.5056327351493116e-7
        };

        /// <summary>ln Γ(x) pela aproximação de Lanczos (g = 7).</summary>
        public static double LGamma(double x)
        {
            if (x < 0.5) return Math.Log(Math.PI / Math.Abs(Math.Sin(Math.PI * x))) - LGamma(1 - x);
            x -= 1;
            double a = Lanczos[0];
            double t = x + 7.5;
            for (int i = 1; i < 9; i++) a += Lanczos[i] / (x + i);
            return 0.5 * Math.Log(2 * Math.PI) + (x + 0.5) * Math.Log(t) - t + Math.Log(a);
        }

        public static double[] Linspace(double inicio, double fim, int n)
        {
            var r = new double[n];
            if (n == 1) { r[0] = inicio; return r; }
            double passo = (fim - inicio) / (n - 1);
            for (int i = 0; i < n; i++) r[i] = inicio + i * passo;
            r[n - 1] = fim;
            return r;
        }

        public static double Max(double[] v)
        {
            double m = double.NegativeInfinity;
            foreach (double x in v) if (x > m) m = x;
            return m;
        }

        public static double Min(double[] v)
        {
            double m = double.PositiveInfinity;
            foreach (double x in v) if (x < m) m = x;
            return m;
        }

        public static double Media(double[] v)
        {
            double s = 0;
            foreach (double x in v) s += x;
            return s / v.Length;
        }

        /// <summary>Desvio-padrão amostral (ddof = 1).</summary>
        public static double Desvio(double[] v)
        {
            if (v.Length < 2) return double.NaN;
            double m = Media(v), s = 0;
            foreach (double x in v) s += (x - m) * (x - m);
            return Math.Sqrt(s / (v.Length - 1));
        }

        /// <summary>Percentil com interpolação linear (mesmo critério padrão do NumPy). O vetor precisa estar ordenado.</summary>
        public static double PercentilOrdenado(double[] ordenado, double percentil)
        {
            if (ordenado.Length == 0) return double.NaN;
            double pos = percentil / 100.0 * (ordenado.Length - 1);
            int baixo = (int)Math.Floor(pos);
            int alto = Math.Min(baixo + 1, ordenado.Length - 1);
            double frac = pos - baixo;
            return ordenado[baixo] + (ordenado[alto] - ordenado[baixo]) * frac;
        }
    }

    /// <summary>
    /// Gerador xoshiro256** com sementes de 64 bits, mais as distribuições binomial e multinomial.
    /// A binomial usa inversão para n·p pequeno e o algoritmo BTPE (Kachitvichyanukul e Schmeiser, 1988)
    /// para n·p grande, os mesmos métodos do NumPy, de modo que o sorteio é exato até 10¹² núcleos.
    /// </summary>
    public sealed class Gerador
    {
        ulong s0, s1, s2, s3;

        public Gerador(long semente)
        {
            ulong z = unchecked((ulong)semente);
            s0 = SplitMix(ref z);
            s1 = SplitMix(ref z);
            s2 = SplitMix(ref z);
            s3 = SplitMix(ref z);
        }

        /// <summary>Semente de 6 dígitos, para que qualquer resultado possa ser reproduzido.</summary>
        public static long NovaSemente()
        {
            var bytes = new byte[8];
            using (var rng = new RNGCryptoServiceProvider()) rng.GetBytes(bytes);
            ulong v = BitConverter.ToUInt64(bytes, 0);
            return (long)(v % 1000000UL);
        }

        /// <summary>Equivale a novo_gerador: sem semente, sorteia uma.</summary>
        public static Gerador Novo(long? semente, out long usada)
        {
            usada = semente.HasValue ? semente.Value : NovaSemente();
            return new Gerador(usada);
        }

        static ulong SplitMix(ref ulong x)
        {
            unchecked
            {
                x += 0x9E3779B97F4A7C15UL;
                ulong z = x;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        static ulong Rotl(ulong x, int k)
        {
            return (x << k) | (x >> (64 - k));
        }

        public ulong Proximo()
        {
            unchecked
            {
                ulong resultado = Rotl(s1 * 5, 7) * 9;
                ulong t = s1 << 17;
                s2 ^= s0;
                s3 ^= s1;
                s1 ^= s2;
                s0 ^= s3;
                s2 ^= t;
                s3 = Rotl(s3, 45);
                return resultado;
            }
        }

        /// <summary>Número uniforme em [0, 1).</summary>
        public double Uniforme()
        {
            return (Proximo() >> 11) * (1.0 / 9007199254740992.0);
        }

        public long Binomial(long n, double p)
        {
            if (n <= 0 || p <= 0) return 0;
            if (p >= 1) return n;
            if (p <= 0.5)
                return p * n <= 30.0 ? Inversao(n, p) : Btpe(n, p);
            double q = 1.0 - p;
            return n - (q * n <= 30.0 ? Inversao(n, q) : Btpe(n, q));
        }

        /// <summary>Sorteio multinomial por binomiais sucessivas (como o NumPy).</summary>
        public long[] Multinomial(long n, double[] probabilidades)
        {
            int k = probabilidades.Length;
            var saida = new long[k];
            long resto = n;
            double pRestante = 1.0;
            for (int i = 0; i < k - 1; i++)
            {
                if (resto <= 0) break;
                double pi = pRestante > 0 ? probabilidades[i] / pRestante : 0;
                if (pi > 1) pi = 1;
                if (pi < 0) pi = 0;
                long x = Binomial(resto, pi);
                saida[i] = x;
                resto -= x;
                pRestante -= probabilidades[i];
            }
            saida[k - 1] += resto;
            return saida;
        }

        long Inversao(long n, double p)
        {
            double q = 1.0 - p;
            double qn = Math.Exp(n * Mat.Log1p(-p));
            double np = n * p;
            long limite = (long)Math.Min(n, np + 10.0 * Math.Sqrt(np * q + 1));
            long x = 0;
            double px = qn;
            double u = Uniforme();
            while (u > px)
            {
                x++;
                if (x > limite)
                {
                    x = 0;
                    px = qn;
                    u = Uniforme();
                }
                else
                {
                    u -= px;
                    px = ((n - x + 1) * p * px) / (x * q);
                }
            }
            return x;
        }

        long Btpe(long n, double p)
        {
            double r = Math.Min(p, 1.0 - p);
            double q = 1.0 - r;
            double fm = n * r + r;
            long m = (long)Math.Floor(fm);
            double p1 = Math.Floor(2.195 * Math.Sqrt(n * r * q) - 4.6 * q) + 0.5;
            double xm = m + 0.5;
            double xl = xm - p1;
            double xr = xm + p1;
            double c = 0.134 + 20.5 / (15.3 + m);
            double a = (fm - xl) / (fm - xl * r);
            double laml = a * (1.0 + a / 2.0);
            a = (xr - fm) / (xr * q);
            double lamr = a * (1.0 + a / 2.0);
            double p2 = p1 * (1.0 + 2.0 * c);
            double p3 = p2 + c / laml;
            double p4 = p3 + c / lamr;
            double nrq = n * r * q;

            double u, v, x;
            long y, k;

        Passo10:
            u = Uniforme() * p4;
            v = Uniforme();
            if (u > p1) goto Passo20;
            y = (long)Math.Floor(xm - p1 * v + u);
            goto Passo60;

        Passo20:
            if (u > p2) goto Passo30;
            x = xl + (u - p1) / c;
            v = v * c + 1.0 - Math.Abs(m - x + 0.5) / p1;
            if (v > 1.0) goto Passo10;
            y = (long)Math.Floor(x);
            goto Passo50;

        Passo30:
            if (u > p3) goto Passo40;
            y = (long)Math.Floor(xl + Math.Log(v) / laml);
            if (y < 0 || v == 0.0) goto Passo10;
            v = v * (u - p2) * laml;
            goto Passo50;

        Passo40:
            y = (long)Math.Floor(xr - Math.Log(v) / lamr);
            if (y > n || v == 0.0) goto Passo10;
            v = v * (u - p3) * lamr;

        Passo50:
            k = Math.Abs(y - m);
            if (k > 20 && k < nrq / 2.0 - 1) goto Passo52;
            {
                double s = r / q;
                double aa = s * (n + 1);
                double f = 1.0;
                if (m < y)
                {
                    for (long i = m + 1; i <= y; i++) f *= (aa / i - s);
                }
                else if (m > y)
                {
                    for (long i = y + 1; i <= m; i++) f /= (aa / i - s);
                }
                if (v > f) goto Passo10;
                goto Passo60;
            }

        Passo52:
            {
                double rho = (k / nrq) * ((k * (k / 3.0 + 0.625) + 0.16666666666666666) / nrq + 0.5);
                double t = -(double)k * k / (2 * nrq);
                double aLog = Math.Log(v);
                if (aLog < t - rho) goto Passo60;
                if (aLog > t + rho) goto Passo10;
                double x1 = y + 1;
                double f1 = m + 1;
                double z = n + 1 - m;
                double w = n - y + 1;
                double x2 = x1 * x1, f2 = f1 * f1, z2 = z * z, w2 = w * w;
                double limite = xm * Math.Log(f1 / x1) + (n - m + 0.5) * Math.Log(z / w)
                    + (y - m) * Math.Log(w * r / (x1 * q))
                    + (13680.0 - (462.0 - (132.0 - (99.0 - 140.0 / f2) / f2) / f2) / f2) / f1 / 166320.0
                    + (13680.0 - (462.0 - (132.0 - (99.0 - 140.0 / z2) / z2) / z2) / z2) / z / 166320.0
                    + (13680.0 - (462.0 - (132.0 - (99.0 - 140.0 / x2) / x2) / x2) / x2) / x1 / 166320.0
                    + (13680.0 - (462.0 - (132.0 - (99.0 - 140.0 / w2) / w2) / w2) / w2) / w / 166320.0;
                if (aLog > limite) goto Passo10;
            }

        Passo60:
            if (p > 0.5) y = n - y;
            return y;
        }
    }
}
