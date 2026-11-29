using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

namespace DecRad.Graficos
{
    /// <summary>Paletas "Papel" (papel milimetrado) e "Lousa" (quadro-negro com cores de giz).</summary>
    public sealed class Paleta
    {
        public readonly string Nome;
        public readonly bool Escura;
        readonly Dictionary<string, Color> cores = new Dictionary<string, Color>();

        Paleta(string nome, bool escura, params string[] pares)
        {
            Nome = nome;
            Escura = escura;
            for (int i = 0; i < pares.Length; i += 2) cores[pares[i]] = ColorTranslator.FromHtml(pares[i + 1]);
        }

        public Color this[string chave] { get { return cores[chave]; } }

        public static readonly Paleta Papel = new Paleta("papel", false,
            "bancada", "#D9DEE3", "painel", "#F4F6F8", "papel", "#FFFFFF", "campo", "#FFFFFF",
            "tinta", "#1E2329", "tinta2", "#59616B", "linha", "#C5CCD3",
            "grade_menor", "#F9E1D1", "grade_maior", "#F0B793",
            "dados", "#1F3C99",      // caneta azul
            "teoria", "#30353C",     // grafite
            "metodo1", "#2E7D4F",    // caneta verde
            "metodo2", "#6B3FA0",    // caneta roxa
            "destaque", "#C0392B",   // caneta vermelha (marcações)
            "filho", "#C0392B", "final", "#30353C",
            "controle", "#E7EBEF", "acao", "#1E2329", "acao_hover", "#3A414A", "acao_texto", "#FFFFFF",
            "selecao", "#DCE4F7", "erro", "#B03A2E", "ok", "#2E7D4F");

        public static readonly Paleta Lousa = new Paleta("lousa", true,
            "bancada", "#121916", "painel", "#18211D", "papel", "#22312A", "campo", "#1C2A23",
            "tinta", "#EDEBE3", "tinta2", "#A7B0AA", "linha", "#34463C",
            "grade_menor", "#2A3B32", "grade_maior", "#3D5347",
            "dados", "#F2D480",      // giz amarelo
            "teoria", "#EDEBE3",     // giz branco
            "metodo1", "#A3DDB2",    // giz verde
            "metodo2", "#CDB8F2",    // giz lilás
            "destaque", "#F2A3B3",   // giz rosa (marcações)
            "filho", "#F2A3B3", "final", "#EDEBE3",
            "controle", "#243129", "acao", "#EDEBE3", "acao_hover", "#D3D1C8", "acao_texto", "#18211D",
            "selecao", "#34463C", "erro", "#F2A3B3", "ok", "#A3DDB2");
    }

    /// <summary>Convenção da Carta de Nuclídeos de Karlsruhe: cor de fundo e do texto por modo de decaimento.</summary>
    public static class Karlsruhe
    {
        static readonly Dictionary<string, Color[]> cores = new Dictionary<string, Color[]>
        {
            { "alfa", new[] { ColorTranslator.FromHtml("#F2D33E"), ColorTranslator.FromHtml("#1E2329") } },
            { "beta-", new[] { ColorTranslator.FromHtml("#5EA8DF"), ColorTranslator.FromHtml("#1E2329") } },
            { "beta+", new[] { ColorTranslator.FromHtml("#E3667A"), ColorTranslator.FromHtml("#1E2329") } },
            { "ti", new[] { ColorTranslator.FromHtml("#FFFFFF"), ColorTranslator.FromHtml("#1E2329") } },
            { "estavel", new[] { ColorTranslator.FromHtml("#1F2124"), ColorTranslator.FromHtml("#FFFFFF") } },
        };

        public static Color Fundo(string modo) { return cores[modo][0]; }
        public static Color Texto(string modo) { return cores[modo][1]; }
    }

    /// <summary>
    /// Fontes B612 (Airbus, Intactile e ENAC, licença SIL OFL) embutidas no executável. Na primeira execução
    /// são copiadas para %LOCALAPPDATA%\DecRad\fontes e registradas só para este processo.
    /// </summary>
    public static class Fontes
    {
        public static readonly string[] Arquivos = { "B612-Regular.ttf", "B612-Bold.ttf", "B612-Italic.ttf", "B612Mono-Regular.ttf" };

        static PrivateFontCollection colecao;
        static FontFamily b612, b612Mono, texto, matematica;
        static readonly Dictionary<string, Font> cache = new Dictionary<string, Font>();

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        static extern int AddFontResourceEx(string arquivo, uint flags, IntPtr reservado);
        const uint FR_PRIVATE = 0x10;

        public static byte[] Bytes(string arquivo)
        {
            var asm = typeof(Fontes).Assembly;
            using (var s = asm.GetManifestResourceStream("fontes." + arquivo))
            {
                if (s == null) return null;
                var ms = new MemoryStream();
                s.CopyTo(ms);
                return ms.ToArray();
            }
        }

        public static void Carregar()
        {
            if (colecao != null) return;
            colecao = new PrivateFontCollection();
            string[] pastas =
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DecRad", "fontes"),
                Path.Combine(Path.GetTempPath(), "DecRad-fontes")
            };
            foreach (string arquivo in Arquivos)
            {
                byte[] dados = Bytes(arquivo);
                if (dados == null) continue;
                foreach (string pasta in pastas)
                {
                    try
                    {
                        Directory.CreateDirectory(pasta);
                        string caminho = Path.Combine(pasta, arquivo);
                        if (!File.Exists(caminho) || new FileInfo(caminho).Length != dados.Length)
                            File.WriteAllBytes(caminho, dados);
                        colecao.AddFontFile(caminho);
                        AddFontResourceEx(caminho, FR_PRIVATE, IntPtr.Zero);
                        break;
                    }
                    catch (Exception)
                    {
                        // tenta a pasta seguinte
                    }
                }
            }
            foreach (FontFamily f in colecao.Families)
            {
                if (f.Name == "B612") b612 = f;
                else if (f.Name == "B612 Mono") b612Mono = f;
            }
            texto = Existe("Cambria") ?? Existe("Georgia") ?? FontFamily.GenericSerif;
            matematica = Existe("Cambria Math") ?? texto;
        }

        static FontFamily Existe(string nome)
        {
            try
            {
                var f = new FontFamily(nome);
                return f.Name == nome ? f : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public static FontFamily Interface { get { Carregar(); return b612 ?? SystemFonts.MessageBoxFont.FontFamily; } }
        public static FontFamily Mono { get { Carregar(); return b612Mono ?? FontFamily.GenericMonospace; } }
        public static FontFamily Texto { get { Carregar(); return texto; } }
        public static FontFamily Matematica { get { Carregar(); return matematica; } }

        /// <summary>Fonte com tamanho em pixels (já na escala da tela, se for o caso).</summary>
        public static Font Criar(FontFamily familia, float px, FontStyle estilo)
        {
            if (px < 1) px = 1;
            string chave = familia.Name + "|" + Math.Round(px, 2) + "|" + (int)estilo;
            Font f;
            if (!cache.TryGetValue(chave, out f))
            {
                if (!familia.IsStyleAvailable(estilo)) estilo = FontStyle.Regular;
                f = new Font(familia, px, estilo, GraphicsUnit.Pixel);
                cache[chave] = f;
            }
            return f;
        }

        public static Font Ui(float px, bool negrito = false)
        {
            return Criar(Interface, px, negrito ? FontStyle.Bold : FontStyle.Regular);
        }
    }
}
