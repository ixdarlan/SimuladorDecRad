using System;
using System.Collections.Generic;

namespace DecRad.Fisica
{
    /// <summary>Um nuclídeo do catálogo. Meias-vidas: valores arredondados das avaliações do ENSDF (NNDC/IAEA).</summary>
    public sealed class Isotopo
    {
        public readonly string Chave;      // "C-14"
        public readonly string Nome;       // "Carbono-14"
        public readonly string Elemento;   // "C"
        public readonly int Massa;         // 14
        public readonly double MeiaVida;   // na unidade abaixo (infinito para estável)
        public readonly string Unidade;    // "s", "min", "h", "d" ou "a"
        public readonly string Modo;       // chave de Catalogo.Modos
        public readonly string Produto;    // chave do produto
        public readonly string Uso;        // contexto curto, mostrado na interface
        public readonly bool Metaestavel;

        public Isotopo(string chave, string nome, string elemento, int massa, double meiaVida, string unidade,
                       string modo, string produto, string uso, bool metaestavel = false)
        {
            Chave = chave; Nome = nome; Elemento = elemento; Massa = massa; MeiaVida = meiaVida;
            Unidade = unidade; Modo = modo; Produto = produto; Uso = uso; Metaestavel = metaestavel;
        }

        public double MeiaVidaS { get { return MeiaVida * Unidades.Segundos(Unidade); } }

        public bool Estavel { get { return Modo == "estavel"; } }

        public string RotuloMassa { get { return Massa + (Metaestavel ? "m" : ""); } }

        public string Rotulo { get { return Nome + " (" + Elemento + "-" + RotuloMassa + ")"; } }

        /// <summary>"Carbono-14" vira "carbono-14", para usar no meio de uma frase.</summary>
        public string NomeMinusculo { get { return char.ToLower(Nome[0]) + Nome.Substring(1); } }

        public string Simbolo { get { return Elemento + "-" + RotuloMassa; } }
    }

    /// <summary>Cadeia pai → filho → produto final usada como predefinição.</summary>
    public sealed class Cadeia
    {
        public readonly string Chave, Pai, Filho, Final, Unidade, Descricao;
        public readonly double Ramificacao, Duracao;
        public readonly int Passos;

        public Cadeia(string chave, string pai, string filho, string final, double ramificacao, string unidade,
                      double duracao, int passos, string descricao)
        {
            Chave = chave; Pai = pai; Filho = filho; Final = final; Ramificacao = ramificacao;
            Unidade = unidade; Duracao = duracao; Passos = passos; Descricao = descricao;
        }

        public string Rotulo
        {
            get
            {
                return Catalogo.Todos[Pai].Simbolo + " → " + Catalogo.Todos[Filho].Simbolo + " → " +
                       Catalogo.Todos[Final].Simbolo;
            }
        }
    }

    public static class Catalogo
    {
        public static readonly Dictionary<string, string> Modos = new Dictionary<string, string>
        {
            { "alfa", "α" }, { "beta-", "β⁻" }, { "beta+", "β⁺/CE" }, { "ti", "TI" }, { "estavel", "estável" }
        };

        public static readonly Dictionary<string, string> NomesModos = new Dictionary<string, string>
        {
            { "alfa", "decaimento alfa" },
            { "beta-", "decaimento beta menos" },
            { "beta+", "decaimento beta mais / captura eletrônica" },
            { "ti", "transição isomérica" },
            { "estavel", "estável" }
        };

        /// <summary>Isótopos que aparecem na lista de escolha, em ordem crescente de meia-vida.</summary>
        public static readonly List<Isotopo> Lista = new List<Isotopo>
        {
            new Isotopo("F-18", "Flúor-18", "F", 18, 109.77, "min", "beta+", "O-18", "Radiofármaco do exame PET (FDG)"),
            new Isotopo("Tc-99m", "Tecnécio-99m", "Tc", 99, 6.0067, "h", "ti", "Tc-99",
                        "Exames de imagem em medicina nuclear", true),
            new Isotopo("Y-90", "Ítrio-90", "Y", 90, 64.05, "h", "beta-", "Zr-90", "Radioterapia interna"),
            new Isotopo("Mo-99", "Molibdênio-99", "Mo", 99, 65.976, "h", "beta-", "Tc-99m",
                        "Gerador de tecnécio-99m nos hospitais"),
            new Isotopo("Rn-222", "Radônio-222", "Rn", 222, 3.8235, "d", "alfa", "Po-218",
                        "Gás natural que se acumula em ambientes fechados"),
            new Isotopo("Bi-210", "Bismuto-210", "Bi", 210, 5.012, "d", "beta-", "Po-210", "Membro da série do urânio-238"),
            new Isotopo("I-131", "Iodo-131", "I", 131, 8.0252, "d", "beta-", "Xe-131", "Tratamento de doenças da tireoide"),
            new Isotopo("Po-210", "Polônio-210", "Po", 210, 138.376, "d", "alfa", "Pb-206", "Emissor alfa da série do urânio-238"),
            new Isotopo("Co-60", "Cobalto-60", "Co", 60, 5.2714, "a", "beta-", "Ni-60", "Radioterapia e esterilização"),
            new Isotopo("H-3", "Trítio (hidrogênio-3)", "H", 3, 12.32, "a", "beta-", "He-3", "Sinalização luminosa e pesquisa em fusão"),
            new Isotopo("Sr-90", "Estrôncio-90", "Sr", 90, 28.91, "a", "beta-", "Y-90", "Produto de fissão em reatores"),
            new Isotopo("Cs-137", "Césio-137", "Cs", 137, 30.08, "a", "beta-", "Ba-137m",
                        "Material do acidente radiológico de Goiânia (1987)"),
            new Isotopo("Am-241", "Amerício-241", "Am", 241, 432.6, "a", "alfa", "Np-237", "Detectores de fumaça"),
            new Isotopo("Ra-226", "Rádio-226", "Ra", 226, 1600.0, "a", "alfa", "Rn-222", "Descoberto pelo casal Curie em 1898"),
            new Isotopo("C-14", "Carbono-14", "C", 14, 5730.0, "a", "beta-", "N-14", "Datação de materiais orgânicos"),
            new Isotopo("Pu-239", "Plutônio-239", "Pu", 239, 24110.0, "a", "alfa", "U-235", "Combustível nuclear"),
            new Isotopo("U-235", "Urânio-235", "U", 235, 7.04e8, "a", "alfa", "Th-231", "Combustível de reatores"),
            new Isotopo("K-40", "Potássio-40", "K", 40, 1.248e9, "a", "beta-", "Ca-40", "Datação de rochas (método K–Ar)"),
            new Isotopo("U-238", "Urânio-238", "U", 238, 4.468e9, "a", "alfa", "Th-234", "Datação geológica e idade da Terra"),
        };

        /// <summary>Produtos que aparecem nas cadeias (não entram na lista de escolha da simulação simples).</summary>
        static readonly List<Isotopo> produtos = new List<Isotopo>
        {
            new Isotopo("Zr-90", "Zircônio-90", "Zr", 90, double.PositiveInfinity, "a", "estavel", "", "Estável"),
            new Isotopo("Tc-99", "Tecnécio-99", "Tc", 99, 2.111e5, "a", "beta-", "Ru-99",
                        "Meia-vida longa: praticamente estável na escala da cadeia"),
            new Isotopo("Pb-206", "Chumbo-206", "Pb", 206, double.PositiveInfinity, "a", "estavel", "",
                        "Estável, fim da série do urânio-238"),
        };

        public static readonly Dictionary<string, Isotopo> Isotopos = new Dictionary<string, Isotopo>();
        public static readonly Dictionary<string, Isotopo> Todos = new Dictionary<string, Isotopo>();

        public static readonly List<Cadeia> Cadeias = new List<Cadeia>
        {
            new Cadeia("Sr-90", "Sr-90", "Y-90", "Zr-90", 1.0, "d", 25.0, 500,
                       "O pai vive muito mais que o filho. Depois de alguns dias o ítrio-90 " +
                       "passa a decair no mesmo ritmo em que é produzido: equilíbrio secular."),
            new Cadeia("Mo-99", "Mo-99", "Tc-99m", "Tc-99", 0.876, "h", 120.0, 480,
                       "Gerador usado em hospitais. Cerca de 88 % dos decaimentos do molibdênio " +
                       "produzem tecnécio-99m, que entra em equilíbrio transiente com o pai."),
            new Cadeia("Bi-210", "Bi-210", "Po-210", "Pb-206", 1.0, "d", 300.0, 600,
                       "O filho vive mais que o pai, então não há equilíbrio: o polônio-210 " +
                       "se acumula e depois decai no próprio ritmo."),
        };

        static Catalogo()
        {
            foreach (var i in Lista) { Isotopos[i.Chave] = i; Todos[i.Chave] = i; }
            foreach (var i in produtos) Todos[i.Chave] = i;
        }

        public static Isotopo PorRotulo(string rotulo)
        {
            foreach (var i in Lista)
                if (i.Rotulo == rotulo) return i;
            return null;
        }

        public static Isotopo Buscar(string chave)
        {
            Isotopo i;
            return Todos.TryGetValue(chave, out i) ? i : null;
        }
    }
}
