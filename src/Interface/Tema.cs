using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using DecRad.Graficos;

namespace DecRad.Interface
{
    /// <summary>Cores e escala da interface, nos dois temas (Papel e Lousa).</summary>
    public static class Tema
    {
        /// <summary>Escala da tela (1 = 96 ppp).</summary>
        public static float E = 1f;
        public static Paleta P = Paleta.Papel;

        public static int Px(float v) { return (int)Math.Round(v * E); }

        public static Color C(string chave) { return P[chave]; }

        public static Font Fonte(float px, bool negrito = false) { return Fontes.Ui(px * E, negrito); }

        public static Font FonteMono(float px) { return Fontes.Criar(Fontes.Mono, px * E, FontStyle.Regular); }

        /// <summary>Pixels por ponto nos gráficos da tela.</summary>
        public static float KGrafico { get { return 1.36f * E; } }

        public static GraphicsPath Arredondado(RectangleF r, float raio)
        {
            var g = new GraphicsPath();
            float d = Math.Min(raio * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f)
            {
                g.AddRectangle(r);
                return g;
            }
            g.AddArc(r.X, r.Y, d, d, 180, 90);
            g.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            g.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            g.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            g.CloseFigure();
            return g;
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr hwnd, string app, string idList);

        /// <summary>Barras de rolagem nativas no tom do tema (Windows 10 1809 ou mais novo).</summary>
        public static void BarrasNativas(Control c)
        {
            try
            {
                if (c.IsHandleCreated) SetWindowTheme(c.Handle, P.Escura ? "DarkMode_Explorer" : "Explorer", null);
            }
            catch (Exception)
            {
                // sem efeito em versões antigas do Windows
            }
        }
    }

    /// <summary>Preferências guardadas entre execuções (tema e última pasta usada), no mesmo arquivo da versão anterior.</summary>
    public static class Preferencias
    {
        public static string TemaSalvo = "Papel";
        public static string Pasta = "";

        static string Arquivo
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DecRad", "preferencias.json");
            }
        }

        static string Ler(string json, string chave)
        {
            var m = Regex.Match(json, "\"" + chave + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            return m.Success ? Regex.Unescape(m.Groups[1].Value) : null;
        }

        static string Esc(string s) { return s.Replace("\\", "\\\\").Replace("\"", "\\\""); }

        public static void Carregar()
        {
            try
            {
                if (!File.Exists(Arquivo)) return;
                string json = File.ReadAllText(Arquivo, Encoding.UTF8);
                TemaSalvo = Ler(json, "tema") ?? TemaSalvo;
                Pasta = Ler(json, "pasta") ?? "";
            }
            catch (Exception)
            {
                // preferências corrompidas: segue com os valores padrão
            }
        }

        public static void Salvar()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Arquivo));
                File.WriteAllText(Arquivo, "{\n  \"tema\": \"" + Esc(TemaSalvo) + "\",\n  \"pasta\": \"" + Esc(Pasta) + "\"\n}",
                                  new UTF8Encoding(false));
            }
            catch (Exception)
            {
                // sem permissão de escrita: ignora
            }
        }

        public static string PastaInicial()
        {
            return !string.IsNullOrEmpty(Pasta) && Directory.Exists(Pasta)
                ? Pasta
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        public static void LembrarPasta(string caminho)
        {
            Pasta = Path.GetDirectoryName(caminho) ?? "";
            Salvar();
        }
    }
}
