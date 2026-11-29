using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using DecRad.Graficos;

namespace DecRad.Exportacao
{
    /// <summary>Salva uma figura em PNG (alta resolução), SVG (vetorial) ou PDF.</summary>
    public static class ExportarFigura
    {
        /// <summary>Tamanho lógico em pixels de 96 ppp (o mesmo da tela em 100 %).</summary>
        public static void Salvar(string caminho, Func<Paleta, Figura> desenho, Paleta p, int largura, int altura)
        {
            largura = Math.Max(largura, 320);
            altura = Math.Max(altura, 220);
            const float k96 = 96f / 72f;
            string ext = Path.GetExtension(caminho).ToLowerInvariant();
            if (ext == ".svg")
            {
                var tela = new SvgTela(k96);
                Desenhista.Desenhar(desenho(p), tela, largura, altura, p);
                File.WriteAllText(caminho, tela.Documento(largura, altura), new UTF8Encoding(false));
                return;
            }
            float escala = ext == ".pdf" ? 3f : 200f / 96f;
            int w = (int)Math.Round(largura * escala), h = (int)Math.Round(altura * escala);
            using (var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(bmp))
                    Desenhista.Desenhar(desenho(p), new GdiTela(g, k96 * escala), w, h, p);
                if (ext == ".pdf")
                {
                    var pdf = new PdfDocumento(largura * 0.75f, altura * 0.75f);
                    pdf.NovaPagina().Imagem(bmp, 0, 0, largura * 0.75f, altura * 0.75f);
                    pdf.Salvar(caminho, Path.GetFileNameWithoutExtension(caminho), "Figura do " + Programa.Nome,
                               Programa.Nome + " " + Programa.Versao);
                }
                else
                {
                    bmp.SetResolution(200, 200);
                    bmp.Save(caminho, ImageFormat.Png);
                }
            }
        }
    }
}
