using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DecRad;
using DecRad.Fisica;

namespace DecRad.Testes
{
    /// <summary>Executor mínimo de testes: cada método público estático cujo nome começa com "Teste" é um teste.</summary>
    public static class Executor
    {
        public static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            var metodos = new List<MethodInfo>();
            foreach (var tipo in typeof(Executor).Assembly.GetTypes())
                foreach (var m in tipo.GetMethods(BindingFlags.Public | BindingFlags.Static))
                    if (m.Name.StartsWith("Teste") && m.GetParameters().Length == 0) metodos.Add(m);
            int falhas = 0;
            foreach (var m in metodos.OrderBy(x => x.DeclaringType.Name).ThenBy(x => x.MetadataToken))
            {
                string nome = m.DeclaringType.Name + "." + m.Name;
                try
                {
                    m.Invoke(null, null);
                    Console.WriteLine("ok      " + nome);
                }
                catch (TargetInvocationException e)
                {
                    falhas++;
                    Console.WriteLine("FALHOU  " + nome + ": " + e.InnerException.Message);
                }
            }
            Console.WriteLine();
            Console.WriteLine("{0} testes, {1} falhas.", metodos.Count, falhas);
            return falhas == 0 ? 0 : 1;
        }
    }

    public static class Afirmar
    {
        public static void Verdade(bool condicao, string mensagem = "condição falsa")
        {
            if (!condicao) throw new Exception(mensagem);
        }

        public static void Perto(double obtido, double esperado, double rel = 1e-6, double abs = 0, string contexto = "")
        {
            double tolerancia = Math.Max(rel * Math.Abs(esperado), abs);
            if (!(Math.Abs(obtido - esperado) <= tolerancia))
                throw new Exception(string.Format("{0} esperado {1}, obtido {2}", contexto, esperado, obtido));
        }

        public static void Igual(object esperado, object obtido)
        {
            if (!Equals(esperado, obtido))
                throw new Exception(string.Format("esperado «{0}», obtido «{1}»", esperado, obtido));
        }

        public static void Lanca(Action acao, string trecho = null)
        {
            try
            {
                acao();
            }
            catch (ErroEntrada e)
            {
                if (trecho != null && !e.Message.Contains(trecho))
                    throw new Exception("mensagem sem «" + trecho + "»: " + e.Message);
                return;
            }
            throw new Exception("era esperado um erro de entrada");
        }
    }

    public static class TestesFisica
    {
        public static void TesteConversaoDeUnidades()
        {
            Afirmar.Perto(Unidades.Converter(1, "d", "h"), 24);
            Afirmar.Perto(Unidades.Converter(1, "a", "d"), 365.25);
            Afirmar.Igual("h", Unidades.UnidadeAdequada(7200));
        }

        public static void TesteCatalogoCoerente()
        {
            foreach (var iso in Catalogo.Lista)
            {
                Afirmar.Verdade(iso.MeiaVida > 0);
                Afirmar.Verdade(Catalogo.Modos.ContainsKey(iso.Modo));
            }
            foreach (var c in Catalogo.Cadeias)
            {
                Afirmar.Verdade(Catalogo.Todos.ContainsKey(c.Pai) && Catalogo.Todos.ContainsKey(c.Filho) &&
                                Catalogo.Todos.ContainsKey(c.Final));
                Afirmar.Verdade(c.Ramificacao > 0 && c.Ramificacao <= 1);
            }
            Afirmar.Igual(19, Catalogo.Lista.Count);
        }

        public static void TesteEstocasticoMonotonoEReprodutivel()
        {
            var cfg = new Configuracao(1000, 5.0, 30.0, 60, "a", 123);
            var a = Decaimento.Simular(cfg);
            var b = Decaimento.Simular(cfg);
            Afirmar.Igual(123L, a.Semente);
            Afirmar.Verdade(a.Estocastico.SequenceEqual(b.Estocastico), "mesma semente deveria repetir o sorteio");
            Afirmar.Igual(1000L, a.Estocastico[0]);
            for (int i = 1; i < a.Estocastico.Length; i++) Afirmar.Verdade(a.Estocastico[i] <= a.Estocastico[i - 1]);
        }

        public static void TesteMediaEVarianciaDoModeloBinomial()
        {
            var mc = MonteCarlo.Executar(new Configuracao(10000, 2.0, 2.0, 4, "a", 7), 4000);
            Afirmar.Perto(mc.Media[4], 5000, 0.01, 0, "média");
            Afirmar.Perto(mc.Desvio[4] * mc.Desvio[4], 2500, 0.1, 0, "variância");
        }

        public static void TesteBinomialGrandeTemMediaEVarianciaCertas()
        {
            var g = new Gerador(99);
            const int n = 20000;
            var v = new double[n];
            for (int i = 0; i < n; i++) v[i] = g.Binomial(1000000, 0.3);
            Afirmar.Perto(Mat.Media(v), 300000, 1e-4, 0, "média BTPE");
            Afirmar.Perto(Mat.Desvio(v) * Mat.Desvio(v), 210000, 0.05, 0, "variância BTPE");
            for (int i = 0; i < n; i++) v[i] = g.Binomial(40, 0.2);
            Afirmar.Perto(Mat.Media(v), 8, 0.02, 0, "média inversão");
            Afirmar.Perto(Mat.Desvio(v) * Mat.Desvio(v), 6.4, 0.05, 0, "variância inversão");
        }

        public static void TesteAmostraEnormeERapida()
        {
            var r = Decaimento.Simular(new Configuracao(1000000000000L, 1.0, 10.0, 1000, "a", 1));
            Afirmar.Perto(r.Restantes, 1e12 * Math.Pow(2, -10), 1e-3);
            Afirmar.Verdade(r.TempoCalculo < 2, "demorou " + r.TempoCalculo + " s");
        }

        public static void TesteMeiaVidaObservadaProximaDaTeorica()
        {
            var r = Decaimento.Simular(new Configuracao(1000000, 6.0, 30.0, 300, "a", 5));
            Afirmar.Perto(r.MeiaVidaObservada.Value, 6.0, 0.01);
            Afirmar.Perto(r.Ajuste.MeiaVida, 6.0, 0.01);
        }

        static double ErroFinal(bool euler, int passos)
        {
            var r = Decaimento.Simular(new Configuracao(1000, 1.0, 5.0, passos, "a", 0));
            double[] s = euler ? r.Euler : r.Rk4;
            return Math.Abs(s[s.Length - 1] - r.Analitico[r.Analitico.Length - 1]);
        }

        public static void TesteOrdemDeConvergenciaEulerERk4()
        {
            Afirmar.Perto(ErroFinal(true, 100) / ErroFinal(true, 200), 2, 0.05);
            Afirmar.Perto(ErroFinal(false, 20) / ErroFinal(false, 40), 16, 0.1);
        }

        public static void TesteEulerInstavelComPassoGrande()
        {
            var r = Decaimento.Simular(new Configuracao(1000, 1.0, 20.0, 5, "a", 0));
            Afirmar.Verdade(r.EulerInstavel);
            Afirmar.Verdade(Mat.Min(r.Euler) < 0);
        }

        public static void TesteValidacao()
        {
            Afirmar.Lanca(() => Decaimento.Simular(new Configuracao(0, 1, 1, 10)), "pelo menos 1");
            Afirmar.Lanca(() => Decaimento.Simular(new Configuracao(10, 0, 1, 10)), "meia-vida");
            Afirmar.Lanca(() => Decaimento.Simular(new Configuracao(10, 1, 0, 10)), "duração");
            Afirmar.Lanca(() => Decaimento.Simular(new Configuracao(10, 1, 1, 0)), "passos");
        }

        public static void TesteAjusteRecuperaLambdaEmDadosExatos()
        {
            double[] t = Mat.Linspace(0, 10, 50);
            var n = t.Select(x => 1e6 * Math.Exp(-0.3 * x)).ToArray();
            var a = Estatistica.AjustarExponencial(t, n);
            Afirmar.Perto(a.Lam, 0.3, 1e-9);
            Afirmar.Perto(a.R2, 1.0, 1e-9);
            Afirmar.Perto(a.N0, 1e6, 1e-6);
        }

        public static void TesteAjusteEmLoteIgualAoIndividual()
        {
            var g = new Gerador(0);
            double[] t = Mat.Linspace(0, 10, 30);
            for (int r = 0; r < 5; r++)
            {
                var linha = new long[30];
                for (int i = 0; i < 30; i++) linha[i] = g.Binomial(2000, 0.5 * Math.Exp(-0.2 * t[i]));
                Afirmar.Perto(Estatistica.LamPonderado(t, linha), Estatistica.AjustarExponencial(t, linha).Lam, 1e-9);
            }
        }

        public static void TesteIntervaloDeConfiancaContemValorVerdadeiro()
        {
            var mc = MonteCarlo.Executar(new Configuracao(5000, 3.0, 15.0, 60, "a", 11), 800);
            Afirmar.Verdade(mc.Ic95Baixo < 3.0 && 3.0 < mc.Ic95Alto,
                            string.Format("IC95 = [{0}; {1}]", mc.Ic95Baixo, mc.Ic95Alto));
            Afirmar.Perto(mc.CvObservado(20), mc.CvTeorico(20), 0.15);
        }

        public static void TesteFlutuacaoCaiComRaizDeN0()
        {
            var e = MonteCarlo.Escala(1.0, 1.0, 400, 3);
            Afirmar.Perto(e.Inclinacao, -0.5, 0, 0.06);
        }

        public static void TesteLimiteDeMemoriaDoMonteCarlo()
        {
            Afirmar.Lanca(() => MonteCarlo.Executar(new Configuracao(100, 1, 1, 5000), 1000), "grande demais");
        }

        public static void TestePmfBinomialSomaUm()
        {
            double soma = 0;
            for (int k = 0; k <= 50; k++) soma += Estatistica.PmfBinomial(50, 0.3, k);
            Afirmar.Perto(soma, 1.0, 1e-9);
        }

        static ConfigCadeia Cadeia(long n0 = 100000, double b = 1.0, double duracao = 30.0, int passos = 300)
        {
            return new ConfigCadeia(n0, 10.0, 1.0, b, duracao, passos, "d", 2);
        }

        public static void TesteBatemanConservaNucleosEBateComRk4()
        {
            var r = Cadeias.Simular(Cadeia());
            for (int i = 0; i < r.T.Length; i++)
            {
                Afirmar.Perto(r.Analitico[i].Sum(), 100000, 1e-9);
                Afirmar.Igual(100000L, r.Estocastico[i].Sum());
            }
            Afirmar.Verdade(r.ErroRk4Max < 1e-6);
        }

        public static void TesteTempoDoMaximoDoFilho()
        {
            var r = Cadeias.Simular(Cadeia());
            double[] t = Mat.Linspace(0, 30, 300001);
            double[][] densa = Cadeias.Bateman(r.Cfg, t);
            int melhor = 0;
            for (int i = 1; i < t.Length; i++) if (densa[i][1] > densa[melhor][1]) melhor = i;
            Afirmar.Perto(r.TMax, t[melhor], 0, 1e-3);
        }

        public static void TesteEstocasticoDaCadeiaSegueAMedia()
        {
            var r = Cadeias.Simular(Cadeia(1000000000L, 0.876));
            for (int i = 0; i < r.T.Length; i++)
                for (int j = 0; j < 2; j++)
                    Afirmar.Verdade(Math.Abs(r.Estocastico[i][j] - r.Analitico[i][j]) <= 200 + 1e-3 * Math.Abs(r.Analitico[i][j]),
                                    "passo " + i);
        }

        public static void TesteClassificacaoDosEquilibrios()
        {
            Afirmar.Igual("secular", Cadeias.Classificar(28.91 * 365.25, 64.05 / 24));
            Afirmar.Igual("transiente", Cadeias.Classificar(65.976, 6.0067));
            Afirmar.Igual("sem_equilibrio", Cadeias.Classificar(5.012, 138.376));
        }

        public static void TesteRazaoNoEquilibrioTransiente()
        {
            var r = Cadeias.Simular(Cadeia(100000, 0.876, 200.0, 2000));
            double[] ativ = r.Atividades(r.Analitico[r.Analitico.Length - 1]);
            Afirmar.Perto(ativ[1] / ativ[0], r.RazaoEquilibrio.Value, 1e-4);
        }

        public static void TesteDatacaoComCarbono14()
        {
            Afirmar.Perto(Calculadora.Idade(25.0, 0.0, 5730.0, "a").Valor, 2 * 5730.0);
        }

        public static void TesteIncertezaDaDatacao()
        {
            var c = Calculadora.Idade(50.0, 1.0, 5730.0, "a");
            double lam = Mat.LN2 / 5730;
            Afirmar.Perto(c.Incerteza.Value, 0.01 / (lam * 0.5));
        }

        public static void TesteAtividadeDeUmGramaDeRadioEQuaseUmCurie()
        {
            var c = Calculadora.Atividade(1.0, Catalogo.Isotopos["Ra-226"]);
            Afirmar.Perto(c.Valor / Calculadora.Curie, 0.989, 0, 0.002);
        }

        public static void TesteRestanteEMeiaVidaSaoInversos()
        {
            Afirmar.Perto(Calculadora.Restante(1000, 3, "d", 1.5, "d").Valor, 250);
            Afirmar.Perto(Calculadora.MeiaVida(1000, 250, 3, "d").Valor, 1.5);
        }

        public static void TesteDatacaoRejeitaEntradasInvalidas()
        {
            Afirmar.Lanca(() => Calculadora.Idade(0, 1, 5730, "a"));
            Afirmar.Lanca(() => Calculadora.Idade(100, 1, 5730, "a"));
            Afirmar.Lanca(() => Calculadora.Idade(50, -1, 5730, "a"));
        }
    }

    public static class TestesFormatacao
    {
        public static void TesteLeituraDeNumeros()
        {
            Afirmar.Perto(Fmt.LerNumero("10000", inteiro: true), 10000);
            Afirmar.Perto(Fmt.LerNumero("10.000", inteiro: true), 10000);
            Afirmar.Perto(Fmt.LerNumero("1e6", inteiro: true), 1000000);
            Afirmar.Perto(Fmt.LerNumero("0,25"), 0.25);
            Afirmar.Perto(Fmt.LerNumero("1.234,5"), 1234.5);
            Afirmar.Perto(Fmt.LerNumero("6,02e23"), 6.02e23);
            Afirmar.Perto(Fmt.LerNumero(" 12 ", inteiro: true), 12);
        }

        public static void TesteLeituraRejeitaTextoInvalido()
        {
            Afirmar.Lanca(() => Fmt.LerNumero("", "quantidade", true));
            Afirmar.Lanca(() => Fmt.LerNumero("abc", "quantidade", true));
            Afirmar.Lanca(() => Fmt.LerNumero("1,5", "quantidade", true));
        }

        public static void TesteFormatacaoBrasileira()
        {
            Afirmar.Igual("1.234,50", Fmt.Num(1234.5, 2));
            Afirmar.Igual("10.000", Fmt.Inteiro(10000));
            Afirmar.Igual("−1.234,5", Fmt.Num(-1234.5, 1));
            Afirmar.Igual("1,21 × 10⁻⁴", Fmt.Sci(0.000121, 3));
            Afirmar.Igual("0,1054", Fmt.Auto(0.1054));
            Afirmar.Igual("3,700 × 10¹⁰", Fmt.Auto(3.7e10));
            Afirmar.Igual("4,2 %", Fmt.Pct(0.0417));
            Afirmar.Igual("5.730", Fmt.Auto(5730));
            Afirmar.Igual("109,8", Fmt.Auto(109.77));
        }

        public static void TesteValorComIncerteza()
        {
            Afirmar.Igual("6,573 ± 0,081 a", Fmt.ComIncerteza(6.5734, 0.0812, "a"));
            Afirmar.Igual("11.460 ± 165", Fmt.ComIncerteza(11460.0, 165.0));
        }

        public static void TesteFormatoDeEntrada()
        {
            Afirmar.Igual("5730", Fmt.Entrada(5730));
            Afirmar.Igual("8,0252", Fmt.Entrada(8.0252));
            Afirmar.Igual("7,04e8", Fmt.Entrada(7.04e8));
            Afirmar.Igual("1234567", Fmt.Entrada(1234567));
            Afirmar.Igual("0,876", Fmt.Entrada(0.876));
        }
    }
}
