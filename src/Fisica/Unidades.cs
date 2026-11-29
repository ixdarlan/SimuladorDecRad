using System;
using System.Collections.Generic;

namespace DecRad.Fisica
{
    /// <summary>Unidades de tempo usadas no programa.</summary>
    public static class Unidades
    {
        public const double AnoJuliano = 365.25 * 86400.0;

        public static readonly string[] Ordem = { "s", "min", "h", "d", "a" };

        static readonly Dictionary<string, double> segundos = new Dictionary<string, double>
        {
            { "s", 1.0 }, { "min", 60.0 }, { "h", 3600.0 }, { "d", 86400.0 }, { "a", AnoJuliano }
        };

        static readonly Dictionary<string, string> nomes = new Dictionary<string, string>
        {
            { "s", "segundos" }, { "min", "minutos" }, { "h", "horas" }, { "d", "dias" }, { "a", "anos" }
        };

        static readonly Dictionary<string, string> singular = new Dictionary<string, string>
        {
            { "s", "segundo" }, { "min", "minuto" }, { "h", "hora" }, { "d", "dia" }, { "a", "ano" }
        };

        public static double Segundos(string chave) { return segundos[chave]; }

        public static string Nome(string chave) { return nomes[chave]; }

        public static string Singular(string chave) { return singular[chave]; }

        public static string PorNome(string nome)
        {
            foreach (var par in nomes)
                if (par.Value == nome) return par.Key;
            throw new ArgumentException("Unidade desconhecida: " + nome);
        }

        public static double Converter(double valor, string de, string para)
        {
            return valor * segundos[de] / segundos[para];
        }

        /// <summary>Maior unidade em que o valor fica maior ou igual a 1.</summary>
        public static string UnidadeAdequada(double emSegundos)
        {
            for (int i = Ordem.Length - 1; i >= 0; i--)
                if (emSegundos >= segundos[Ordem[i]]) return Ordem[i];
            return "s";
        }

        /// <summary>Unidade de taxa, por exemplo "a⁻¹".</summary>
        public static string Inversa(string chave) { return chave + "⁻¹"; }
    }
}
