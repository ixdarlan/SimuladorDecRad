using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using DecRad.Fisica;

namespace DecRad
{
    /// <summary>Leitura e formatação de números no padrão brasileiro (vírgula decimal, ponto de milhar).</summary>
    public static class Fmt
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        const string Digitos = "0123456789-+";
        const string Sobrescritos = "⁰¹²³⁴⁵⁶⁷⁸⁹⁻⁺";
        static readonly Regex MilharPonto = new Regex(@"^[+-]?\d{1,3}(\.\d{3})+$");

        public static string Sobrescrito(string texto)
        {
            var sb = new StringBuilder(texto.Length);
            foreach (char c in texto)
            {
                int i = Digitos.IndexOf(c);
                sb.Append(i >= 0 ? Sobrescritos[i] : c);
            }
            return sb.ToString();
        }

        public static string Sobrescrito(long n) { return Sobrescrito(n.ToString(Inv)); }

        static string Agrupar(string parteInteira)
        {
            string sinal = parteInteira.StartsWith("-") ? "−" : "";
            string digitos = parteInteira.TrimStart('-');
            var sb = new StringBuilder();
            int primeiro = digitos.Length % 3;
            if (primeiro == 0) primeiro = 3;
            sb.Append(digitos.Substring(0, Math.Min(primeiro, digitos.Length)));
            for (int i = primeiro; i < digitos.Length; i += 3) sb.Append('.').Append(digitos.Substring(i, 3));
            return sinal + sb;
        }

        /// <summary>1234.5 → "1.234,50".</summary>
        public static string Num(double x, int casas = 2)
        {
            if (double.IsNaN(x)) return "—";
            if (double.IsInfinity(x)) return x > 0 ? "∞" : "−∞";
            string texto = x.ToString("F" + casas, Inv);
            int ponto = texto.IndexOf('.');
            if (ponto >= 0) return Agrupar(texto.Substring(0, ponto)) + "," + texto.Substring(ponto + 1);
            return Agrupar(texto);
        }

        public static string Num(double? x, int casas = 2)
        {
            return x.HasValue ? Num(x.Value, casas) : "—";
        }

        public static string Inteiro(double n) { return Num(Math.Round(n), 0); }

        /// <summary>0.000121 → "1,21 × 10⁻⁴".</summary>
        public static string Sci(double x, int significativos = 3)
        {
            if (x == 0) return "0";
            if (double.IsNaN(x) || double.IsInfinity(x)) return Num(x);
            int expoente = (int)Math.Floor(Math.Log10(Math.Abs(x)));
            double mantissa = x / Math.Pow(10, expoente);
            if (Math.Round(Math.Abs(mantissa), significativos - 1) >= 10)
            {
                mantissa /= 10;
                expoente += 1;
            }
            return Num(mantissa, significativos - 1) + " × 10" + Sobrescrito(expoente);
        }

        /// <summary>Escolhe entre notação comum e científica conforme a ordem de grandeza.</summary>
        public static string Auto(double x, int significativos = 4)
        {
            if (double.IsNaN(x) || double.IsInfinity(x)) return Num(x);
            if (x == 0) return "0";
            int ordem = (int)Math.Floor(Math.Log10(Math.Abs(x)));
            if (ordem >= 7 || ordem <= -4) return Sci(x, significativos);
            if (x == Math.Floor(x) && Math.Abs(x) >= 1) return Inteiro(x);
            int casas = Math.Max(0, significativos - 1 - ordem);
            return Num(x, Math.Min(casas, 6));
        }

        public static string Auto(double? x, int significativos = 4)
        {
            return x.HasValue ? Auto(x.Value, significativos) : "—";
        }

        public static string Pct(double fracao, int casas = 1)
        {
            return Num(fracao * 100, casas) + " %";
        }

        /// <summary>Arredonda a incerteza para 2 algarismos e o valor na mesma casa decimal.</summary>
        public static string ComIncerteza(double valor, double incerteza, string unidade = "")
        {
            string sufixo = string.IsNullOrEmpty(unidade) ? "" : " " + unidade;
            if (double.IsNaN(incerteza) || double.IsInfinity(incerteza) || incerteza <= 0 ||
                double.IsNaN(valor) || double.IsInfinity(valor))
                return Auto(valor) + sufixo;
            int ordem = (int)Math.Floor(Math.Log10(incerteza));
            int casas = Math.Max(0, 1 - ordem);
            if (Math.Abs(valor) >= 1e7 || Math.Abs(valor) < 1e-3)
            {
                int expoente = valor != 0 ? (int)Math.Floor(Math.Log10(Math.Abs(valor))) : 0;
                double escala = Math.Pow(10, expoente);
                int casasM = Math.Max(0, 1 - (int)Math.Floor(Math.Log10(incerteza / escala)));
                return "(" + Num(valor / escala, casasM) + " ± " + Num(incerteza / escala, casasM) + ") × 10" +
                       Sobrescrito(expoente) + sufixo;
            }
            return Num(valor, casas) + " ± " + Num(incerteza, casas) + sufixo;
        }

        /// <summary>Aceita "10000", "10.000", "1e6", "0,25", "1.234,5" e "6,02e23".</summary>
        public static double LerNumero(string texto, string nome = "valor", bool inteiro = false)
        {
            string bruto = (texto ?? "").Trim().Replace(" ", "").Replace("_", "").Replace(" ", "").Replace(" ", "");
            if (bruto.Length == 0) throw new ErroEntrada("Preencha o campo " + nome + ".");
            if (bruto.Contains(",") && bruto.Contains(".")) bruto = bruto.Replace(".", "").Replace(",", ".");
            else if (bruto.Contains(",")) bruto = bruto.Replace(",", ".");
            else if (MilharPonto.IsMatch(bruto)) bruto = bruto.Replace(".", "");
            double valor;
            if (!double.TryParse(bruto, NumberStyles.Float, Inv, out valor))
                throw new ErroEntrada("O campo " + nome + " precisa ser um número (exemplos: 0,25 ou 1e6).");
            if (double.IsNaN(valor) || double.IsInfinity(valor))
                throw new ErroEntrada("O campo " + nome + " precisa ser um número finito.");
            if (inteiro)
            {
                if (Math.Abs(valor - Math.Round(valor)) > 1e-9)
                    throw new ErroEntrada("O campo " + nome + " precisa ser um número inteiro.");
                return Math.Round(valor);
            }
            return valor;
        }

        /// <summary>Formato para caixas de texto: sem separador de milhar, vírgula decimal e "e" no expoente.</summary>
        public static string Entrada(double x)
        {
            if (x == 0) return "0";
            if (Math.Abs(x) >= 1e-4 && Math.Abs(x) < 1e7)
            {
                string texto = x.ToString("G6", Inv);
                if (texto.Contains("E"))
                {
                    texto = x.ToString("F8", Inv);
                    if (texto.Contains(".")) texto = texto.TrimEnd('0').TrimEnd('.');
                }
                return texto.Replace('.', ',');
            }
            string e = x.ToString("E5", Inv);
            int p = e.IndexOf('E');
            string mantissa = e.Substring(0, p);
            int expoente = int.Parse(e.Substring(p + 1), Inv);
            if (mantissa.Contains(".")) mantissa = mantissa.TrimEnd('0').TrimEnd('.');
            return mantissa.Replace('.', ',') + "e" + expoente.ToString(Inv);
        }
    }
}
