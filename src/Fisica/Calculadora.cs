using System;
using System.Collections.Generic;

namespace DecRad.Fisica
{
    /// <summary>Resultado de um cálculo direto, com o desenvolvimento passo a passo e os dados do gráfico.</summary>
    public sealed class Calculo
    {
        public string Titulo, Resultado;
        public List<string> Desenvolvimento = new List<string>();
        public List<KeyValuePair<string, string>> Extras = new List<KeyValuePair<string, string>>();
        public string EixoX = "", EixoY = "";
        public double[] CurvaX, CurvaY;
        public double? PontoX, PontoY;
        public string RotuloPonto = "";
        public double Valor = double.NaN;
        public double? Incerteza;
    }

    /// <summary>Cálculos diretos com a lei do decaimento.</summary>
    public static class Calculadora
    {
        public const double Avogadro = 6.02214076e23; // mol⁻¹ (valor exato no SI desde 2019)
        public const double Curie = 3.7e10;           // Bq

        static KeyValuePair<string, string> Par(string a, string b) { return new KeyValuePair<string, string>(a, b); }

        static void CurvaFracao(Calculo c, double meiaVida, double ate)
        {
            c.CurvaX = Mat.Linspace(0, ate, 400);
            c.CurvaY = new double[400];
            for (int i = 0; i < 400; i++) c.CurvaY[i] = 100 * Math.Exp(-Mat.LN2 / meiaVida * c.CurvaX[i]);
        }

        /// <summary>Datação: tempo decorrido a partir da fração restante N/N₀.</summary>
        public static Calculo Idade(double fracaoPct, double incertezaPct, double meiaVida, string unidade,
                                    double incertezaMeiaVida = 0.0)
        {
            if (!(fracaoPct > 0 && fracaoPct < 100)) throw new ErroEntrada("A fração restante precisa estar entre 0 e 100 %.");
            if (incertezaPct < 0 || incertezaMeiaVida < 0) throw new ErroEntrada("As incertezas não podem ser negativas.");
            if (meiaVida <= 0) throw new ErroEntrada("A meia-vida precisa ser maior que zero.");
            string nome = Unidades.Nome(unidade);
            double f = fracaoPct / 100, sf = incertezaPct / 100;
            double lam = Mat.LN2 / meiaVida;
            double t = -Math.Log(f) / lam;
            // propagação de incertezas: ∂t/∂f = −1/(λf) e ∂t/∂t½ = t/t½
            double a = sf / (lam * f), b = t * incertezaMeiaVida / meiaVida;
            double st = Math.Sqrt(a * a + b * b);
            var c = new Calculo { Titulo = "Idade da amostra" };
            c.Desenvolvimento.Add("Constante de decaimento: λ = ln 2 / t½ = 0,6931 / " + Fmt.Auto(meiaVida) + " " + nome +
                                  " = " + Fmt.Auto(lam) + " " + unidade + "⁻¹");
            c.Desenvolvimento.Add("Da lei N = N₀·e^(−λt), isolando o tempo: t = −ln(N/N₀) / λ");
            c.Desenvolvimento.Add("t = −ln(" + Fmt.Num(f, 4) + ") / " + Fmt.Auto(lam) + " = " + Fmt.Auto(t) + " " + nome);
            c.Desenvolvimento.Add("Meias-vidas decorridas: t / t½ = " + Fmt.Num(t / meiaVida, 3));
            if (st > 0)
                c.Desenvolvimento.Add("Incerteza propagada: σt = √[(σf / λf)² + (t·σt½ / t½)²] = " + Fmt.Auto(st) + " " + nome);
            c.Resultado = st > 0 ? Fmt.ComIncerteza(t, st, nome) : Fmt.Auto(t) + " " + nome;
            CurvaFracao(c, meiaVida, Math.Max(1.6 * t, 3 * meiaVida));
            c.Extras.Add(Par("Constante λ", Fmt.Auto(lam) + " " + unidade + "⁻¹"));
            c.Extras.Add(Par("Meias-vidas decorridas", Fmt.Num(t / meiaVida, 3)));
            c.EixoX = "Tempo (" + nome + ")";
            c.EixoY = "Fração restante (%)";
            c.PontoX = t; c.PontoY = fracaoPct;
            c.RotuloPonto = Fmt.Auto(t) + " " + nome;
            c.Valor = t;
            c.Incerteza = st > 0 ? (double?)st : null;
            return c;
        }

        public static Calculo Restante(double quantidade, double tempo, string unidadeTempo, double meiaVida,
                                       string unidadeMeiaVida)
        {
            if (quantidade <= 0) throw new ErroEntrada("A quantidade inicial precisa ser maior que zero.");
            if (tempo < 0) throw new ErroEntrada("O tempo decorrido não pode ser negativo.");
            if (meiaVida <= 0) throw new ErroEntrada("A meia-vida precisa ser maior que zero.");
            double tMv = tempo * Unidades.Segundos(unidadeTempo) / Unidades.Segundos(unidadeMeiaVida);
            string nome = Unidades.Nome(unidadeMeiaVida);
            double razao = tMv / meiaVida;
            double n = quantidade * Math.Pow(2, -razao);
            var c = new Calculo { Titulo = "Quantidade restante", Resultado = Fmt.Auto(n) };
            c.Desenvolvimento.Add("Tempo na unidade da meia-vida: t = " + Fmt.Auto(tMv) + " " + nome);
            c.Desenvolvimento.Add("Meias-vidas decorridas: t / t½ = " + Fmt.Auto(tMv) + " / " + Fmt.Auto(meiaVida) + " = " +
                                  Fmt.Num(razao, 4));
            c.Desenvolvimento.Add("Lei do decaimento escrita com a meia-vida: N = N₀ · 2^(−t/t½)");
            c.Desenvolvimento.Add("N = " + Fmt.Auto(quantidade) + " × 2^(−" + Fmt.Num(razao, 4) + ") = " + Fmt.Auto(n));
            CurvaFracao(c, meiaVida, Math.Max(1.6 * tMv, 3 * meiaVida));
            c.Extras.Add(Par("Fração restante", Fmt.Pct(n / quantidade, 2)));
            c.Extras.Add(Par("Já decaiu", Fmt.Auto(quantidade - n)));
            c.Extras.Add(Par("Meias-vidas decorridas", Fmt.Num(razao, 3)));
            c.EixoX = "Tempo (" + nome + ")";
            c.EixoY = "Fração restante (%)";
            c.PontoX = tMv; c.PontoY = 100 * n / quantidade;
            c.RotuloPonto = Fmt.Pct(n / quantidade, 1);
            c.Valor = n;
            return c;
        }

        public static Calculo MeiaVida(double n0, double n, double tempo, string unidade)
        {
            if (n0 <= 0 || n <= 0) throw new ErroEntrada("As quantidades precisam ser maiores que zero.");
            if (n >= n0) throw new ErroEntrada("A quantidade final precisa ser menor que a inicial.");
            if (tempo <= 0) throw new ErroEntrada("O tempo decorrido precisa ser maior que zero.");
            string nome = Unidades.Nome(unidade);
            double lam = Math.Log(n0 / n) / tempo;
            double t12 = Mat.LN2 / lam;
            var c = new Calculo { Titulo = "Meia-vida", Resultado = Fmt.Auto(t12) + " " + nome };
            c.Desenvolvimento.Add("Da lei N = N₀·e^(−λt): λ = ln(N₀/N) / t");
            c.Desenvolvimento.Add("λ = ln(" + Fmt.Auto(n0) + " / " + Fmt.Auto(n) + ") / " + Fmt.Auto(tempo) + " = " +
                                  Fmt.Auto(lam) + " " + unidade + "⁻¹");
            c.Desenvolvimento.Add("Meia-vida: t½ = ln 2 / λ = 0,6931 / " + Fmt.Auto(lam) + " = " + Fmt.Auto(t12) + " " + nome);
            c.Desenvolvimento.Add("Vida média: τ = 1/λ = " + Fmt.Auto(1 / lam) + " " + nome);
            CurvaFracao(c, t12, Math.Max(1.6 * tempo, 3 * t12));
            c.Extras.Add(Par("Constante λ", Fmt.Auto(lam) + " " + unidade + "⁻¹"));
            c.Extras.Add(Par("Vida média τ", Fmt.Auto(1 / lam) + " " + nome));
            c.EixoX = "Tempo (" + nome + ")";
            c.EixoY = "Fração restante (%)";
            c.PontoX = tempo; c.PontoY = 100 * n / n0;
            c.RotuloPonto = Fmt.Auto(tempo) + " " + nome;
            c.Valor = t12;
            return c;
        }

        /// <summary>Atividade de uma massa pura do isótopo. Massa molar aproximada pelo número de massa.</summary>
        public static Calculo Atividade(double massaG, Isotopo iso)
        {
            if (massaG <= 0) throw new ErroEntrada("A massa precisa ser maior que zero.");
            double n = massaG * Avogadro / iso.Massa;
            double lamS = Mat.LN2 / iso.MeiaVidaS;
            double aBq = lamS * n;
            string nome = Unidades.Nome(iso.Unidade);
            var c = new Calculo { Titulo = "Atividade de uma massa", Resultado = Fmt.Auto(aBq) + " Bq" };
            c.Desenvolvimento.Add("Número de núcleos: N = m·N_A / M = " + Fmt.Auto(massaG) + " g × 6,022 × 10²³ mol⁻¹ / " +
                                  iso.Massa + " g/mol = " + Fmt.Auto(n));
            c.Desenvolvimento.Add("Meia-vida em segundos: t½ = " + Fmt.Auto(iso.MeiaVida) + " " + nome + " = " +
                                  Fmt.Auto(iso.MeiaVidaS) + " s");
            c.Desenvolvimento.Add("Constante de decaimento: λ = ln 2 / t½ = " + Fmt.Auto(lamS) + " s⁻¹");
            c.Desenvolvimento.Add("Atividade: A = λ·N = " + Fmt.Auto(aBq) + " Bq");
            c.Desenvolvimento.Add("Em curies (1 Ci = 3,7 × 10¹⁰ Bq): A = " + Fmt.Auto(aBq / Curie) + " Ci");
            double lamU = Mat.LN2 / iso.MeiaVida;
            c.CurvaX = Mat.Linspace(0, 5 * iso.MeiaVida, 400);
            c.CurvaY = new double[400];
            for (int i = 0; i < 400; i++) c.CurvaY[i] = aBq * Math.Exp(-lamU * c.CurvaX[i]);
            c.Extras.Add(Par("Em curies", Fmt.Auto(aBq / Curie) + " Ci"));
            c.Extras.Add(Par("Núcleos na amostra", Fmt.Auto(n)));
            c.Extras.Add(Par("Atividade específica", Fmt.Auto(aBq / massaG) + " Bq/g"));
            c.EixoX = "Tempo (" + nome + ")";
            c.EixoY = "Atividade (Bq)";
            c.PontoX = iso.MeiaVida; c.PontoY = aBq / 2;
            c.RotuloPonto = "metade da atividade";
            c.Valor = aBq;
            return c;
        }
    }
}
