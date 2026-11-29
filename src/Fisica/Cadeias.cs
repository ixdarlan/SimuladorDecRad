using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace DecRad.Fisica
{
    /// <summary>
    /// Cadeia de dois decaimentos: pai (A) → filho (B) → produto final (C). Uma fração b dos decaimentos
    /// do pai produz o filho; o restante vai direto para C.
    /// </summary>
    public sealed class ConfigCadeia
    {
        public readonly long N0;
        public readonly double MeiaVidaPai, MeiaVidaFilho, Ramificacao, Duracao;
        public readonly int Passos;
        public readonly string Unidade;
        public readonly long? Semente;

        public ConfigCadeia(long n0, double meiaVidaPai, double meiaVidaFilho, double ramificacao, double duracao,
                            int passos, string unidade = "d", long? semente = null)
        {
            N0 = n0; MeiaVidaPai = meiaVidaPai; MeiaVidaFilho = meiaVidaFilho; Ramificacao = ramificacao;
            Duracao = duracao; Passos = passos; Unidade = unidade; Semente = semente;
        }

        public double LamA { get { return Mat.LN2 / MeiaVidaPai; } }
        public double LamB { get { return Mat.LN2 / MeiaVidaFilho; } }
        public double Dt { get { return Duracao / Passos; } }

        public double[] Tempos() { return Mat.Linspace(0.0, Duracao, Passos + 1); }

        public double[,] Matriz()
        {
            double la = LamA, lb = LamB, b = Ramificacao;
            return new double[,]
            {
                { -la, 0.0, 0.0 },
                { b * la, -lb, 0.0 },
                { (1 - b) * la, lb, 0.0 }
            };
        }

        public void Validar()
        {
            if (N0 < 1 || N0 > Configuracao.LimiteN0)
                throw new ErroEntrada("A quantidade inicial do pai precisa estar entre 1 e 10¹² núcleos.");
            if (!(MeiaVidaPai > 0 && !double.IsInfinity(MeiaVidaPai)))
                throw new ErroEntrada("A meia-vida do pai precisa ser um número positivo.");
            if (!(MeiaVidaFilho > 0 && !double.IsInfinity(MeiaVidaFilho)))
                throw new ErroEntrada("A meia-vida do filho precisa ser um número positivo.");
            if (!(Ramificacao > 0 && Ramificacao <= 1))
                throw new ErroEntrada("A razão de ramificação precisa estar entre 0 (exclusive) e 1.");
            if (!(Duracao > 0 && !double.IsInfinity(Duracao)))
                throw new ErroEntrada("A duração precisa ser maior que zero.");
            if (Passos < 1 || Passos > Configuracao.LimitePassos)
                throw new ErroEntrada("Use entre 1 e 20.000 passos.");
        }
    }

    public static class Cadeias
    {
        public static readonly Dictionary<string, string> Classificacoes = new Dictionary<string, string>
        {
            { "secular", "Equilíbrio secular" },
            { "transiente", "Equilíbrio transiente" },
            { "sem_equilibrio", "Sem equilíbrio" }
        };

        public static bool Iguais(double la, double lb)
        {
            return Math.Abs(la - lb) <= 1e-12 * Math.Max(la, lb);
        }

        /// <summary>Solução analítica (equações de Bateman) com N_B(0) = N_C(0) = 0. Colunas A, B, C.</summary>
        public static double[][] Bateman(ConfigCadeia cfg, double[] t)
        {
            double la = cfg.LamA, lb = cfg.LamB, b = cfg.Ramificacao, n0 = cfg.N0;
            var r = new double[t.Length][];
            for (int i = 0; i < t.Length; i++)
            {
                double a = n0 * Math.Exp(-la * t[i]);
                double bb = Iguais(la, lb)
                    ? b * la * n0 * t[i] * Math.Exp(-la * t[i])
                    : b * la * n0 / (lb - la) * (Math.Exp(-la * t[i]) - Math.Exp(-lb * t[i]));
                r[i] = new[] { a, bb, n0 - a - bb };
            }
            return r;
        }

        /// <summary>
        /// Probabilidades exatas de transição em um passo Δt. Um núcleo do pai termina o passo como pai (p_aa),
        /// como filho (p_ab) ou como produto final; um núcleo do filho permanece filho com probabilidade p_bb.
        /// </summary>
        public static double[] ProbabilidadesPasso(ConfigCadeia cfg)
        {
            double la = cfg.LamA, lb = cfg.LamB, b = cfg.Ramificacao, dt = cfg.Dt;
            double paa = Math.Exp(-la * dt);
            double pab = Iguais(la, lb)
                ? b * la * dt * Math.Exp(-la * dt)
                : b * la / (lb - la) * (Math.Exp(-la * dt) - Math.Exp(-lb * dt));
            pab = Math.Min(Math.Max(pab, 0.0), 1.0 - paa);
            double pac = Math.Max(0.0, 1.0 - paa - pab);
            double pbb = Math.Exp(-lb * dt);
            return new[] { paa, pab, pac, pbb };
        }

        /// <summary>Cadeia de Markov exata amostrada a cada Δt (multinomial para o pai, binomial para o filho).</summary>
        public static long[][] Estocastico(ConfigCadeia cfg, Gerador rng)
        {
            double[] pr = ProbabilidadesPasso(cfg);
            var pvals = new[] { pr[0], pr[1], pr[2] };
            double pbb = pr[3];
            var saida = new long[cfg.Passos + 1][];
            long a = cfg.N0, b = 0, c = 0;
            saida[0] = new[] { a, b, c };
            for (int k = 1; k <= cfg.Passos; k++)
            {
                long[] m = a > 0 ? rng.Multinomial(a, pvals) : new long[3];
                long ficaB = b > 0 ? rng.Binomial(b, pbb) : 0;
                c += m[2] + (b - ficaB);
                a = m[0];
                b = m[1] + ficaB;
                saida[k] = new[] { a, b, c };
            }
            return saida;
        }

        /// <summary>Secular se o pai vive 100 vezes mais que o filho; transiente se vive mais; senão, sem equilíbrio.</summary>
        public static string Classificar(double meiaVidaPai, double meiaVidaFilho)
        {
            if (meiaVidaPai <= meiaVidaFilho) return "sem_equilibrio";
            if (meiaVidaPai / meiaVidaFilho >= 100) return "secular";
            return "transiente";
        }

        public static ResultadoCadeia Simular(ConfigCadeia cfg)
        {
            cfg.Validar();
            var relogio = Stopwatch.StartNew();
            long semente;
            var rng = Gerador.Novo(cfg.Semente, out semente);
            double[] t = cfg.Tempos();
            double[][] exata = Bateman(cfg, t);
            long[][] sorteio = Estocastico(cfg, rng);
            double[][] numerico = Decaimento.Rk4Linear(cfg.Matriz(), new double[] { cfg.N0, 0.0, 0.0 }, cfg.Dt, cfg.Passos);
            return new ResultadoCadeia(cfg, semente, t, exata, sorteio, numerico, relogio.Elapsed.TotalSeconds);
        }
    }

    public sealed class ResultadoCadeia
    {
        public readonly ConfigCadeia Cfg;
        public readonly long Semente;
        public readonly double[] T;
        public readonly double[][] Analitico, Rk4;
        public readonly long[][] Estocastico;
        public readonly double TempoCalculo;

        public ResultadoCadeia(ConfigCadeia cfg, long semente, double[] t, double[][] analitico, long[][] estocastico,
                               double[][] rk4, double tempo)
        {
            Cfg = cfg; Semente = semente; T = t; Analitico = analitico; Estocastico = estocastico; Rk4 = rk4;
            TempoCalculo = tempo;
        }

        public string Classificacao { get { return Cadeias.Classificar(Cfg.MeiaVidaPai, Cfg.MeiaVidaFilho); } }

        /// <summary>Instante em que a população do filho é máxima: ln(λB/λA)/(λB − λA).</summary>
        public double TMax
        {
            get
            {
                double la = Cfg.LamA, lb = Cfg.LamB;
                if (Cadeias.Iguais(la, lb)) return 1 / la;
                return Math.Log(lb / la) / (lb - la);
            }
        }

        public double NbMax { get { return Cadeias.Bateman(Cfg, new[] { TMax })[0][1]; } }

        /// <summary>Razão A_B/A_A para t grande, quando há equilíbrio: b·λB/(λB − λA).</summary>
        public double? RazaoEquilibrio
        {
            get
            {
                double la = Cfg.LamA, lb = Cfg.LamB;
                if (lb <= la) return null;
                return Cfg.Ramificacao * lb / (lb - la);
            }
        }

        /// <summary>Atividade do pai e do filho, em decaimentos por unidade de tempo.</summary>
        public double[] Atividades(double[] populacoes)
        {
            return new[] { Cfg.LamA * populacoes[0], Cfg.LamB * populacoes[1] };
        }

        public double ErroRk4Max
        {
            get
            {
                double maior = 0;
                bool algum = false;
                for (int i = 0; i < T.Length; i++)
                {
                    for (int j = 0; j < 2; j++)
                    {
                        double referencia = Analitico[i][j];
                        if (referencia > 1e-9 * Cfg.N0)
                        {
                            double e = Math.Abs(Rk4[i][j] - referencia) / referencia;
                            if (e > maior) maior = e;
                            algum = true;
                        }
                    }
                }
                return algum ? maior : 0.0;
            }
        }
    }
}
