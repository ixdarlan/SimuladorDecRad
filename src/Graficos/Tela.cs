using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Text;

namespace DecRad.Graficos
{
    public enum Alinh { Inicio, Centro, Fim }

    public struct EstiloTexto
    {
        public float Pt;
        public bool Negrito, Mono, Italico;

        public EstiloTexto(float pt, bool negrito = false, bool mono = false, bool italico = false)
        {
            Pt = pt; Negrito = negrito; Mono = mono; Italico = italico;
        }

        public FontStyle Estilo
        {
            get { return (Negrito ? FontStyle.Bold : FontStyle.Regular) | (Italico ? FontStyle.Italic : FontStyle.Regular); }
        }

        public FontFamily Familia { get { return Mono ? Fontes.Mono : Fontes.Interface; } }
    }

    /// <summary>Superfície de desenho em pixels. Tamanhos de texto e espessuras de linha são dados em pontos.</summary>
    public interface ITela
    {
        float K { get; }   // pixels por ponto
        void Fundo(Color cor, float largura, float altura);
        void Polilinha(PointF[] pts, Color cor, float larguraPt, float[] traco, float alfa);
        void Poligono(PointF[] pts, Color cor, float alfa);
        void Retangulo(RectangleF r, Color? preenchimento, float alfaPreenchimento, Color? borda, float larguraBordaPt, float alfaBorda);
        void Circulo(PointF centro, float raio, Color? preenchimento, Color? borda, float larguraBordaPt, float alfa);
        void Texto(string texto, float x, float y, EstiloTexto e, Color cor, Alinh h, Alinh v, bool vertical);
        SizeF Medir(string texto, EstiloTexto e);
        void Recortar(RectangleF r);
        void SemRecorte();
    }

    static class Cor
    {
        public static Color Alfa(Color c, float alfa)
        {
            int a = (int)Math.Round(Math.Max(0, Math.Min(1, alfa)) * c.A);
            return Color.FromArgb(a, c.R, c.G, c.B);
        }

        public static string Hex(Color c) { return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B); }
    }

    /// <summary>Desenho com GDI+ (tela, PNG e figuras do relatório).</summary>
    public sealed class GdiTela : ITela
    {
        readonly Graphics g;
        readonly float k;
        static readonly StringFormat formato;

        static GdiTela()
        {
            formato = (StringFormat)StringFormat.GenericTypographic.Clone();
            formato.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
        }

        public GdiTela(Graphics g, float pixelsPorPonto)
        {
            this.g = g;
            k = pixelsPorPonto;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.CompositingQuality = CompositingQuality.HighQuality;
        }

        public float K { get { return k; } }

        Font Fonte(EstiloTexto e) { return Fontes.Criar(e.Familia, e.Pt * k, e.Estilo); }

        static float Ascendente(Font f)
        {
            var fam = f.FontFamily;
            return f.Size * fam.GetCellAscent(f.Style) / fam.GetEmHeight(f.Style);
        }

        static float Altura(Font f)
        {
            var fam = f.FontFamily;
            return f.Size * (fam.GetCellAscent(f.Style) + fam.GetCellDescent(f.Style)) / fam.GetEmHeight(f.Style);
        }

        public void Fundo(Color cor, float largura, float altura)
        {
            using (var b = new SolidBrush(cor)) g.FillRectangle(b, 0, 0, largura, altura);
        }

        Pen Caneta(Color cor, float larguraPt, float[] traco, float alfa)
        {
            var p = new Pen(Cor.Alfa(cor, alfa), Math.Max(0.5f, larguraPt * k));
            p.LineJoin = LineJoin.Round;
            if (traco != null && traco.Length > 0) p.DashPattern = traco;
            return p;
        }

        public void Polilinha(PointF[] pts, Color cor, float larguraPt, float[] traco, float alfa)
        {
            if (pts.Length < 2) return;
            using (var p = Caneta(cor, larguraPt, traco, alfa)) g.DrawLines(p, pts);
        }

        public void Poligono(PointF[] pts, Color cor, float alfa)
        {
            if (pts.Length < 3) return;
            using (var b = new SolidBrush(Cor.Alfa(cor, alfa))) g.FillPolygon(b, pts);
        }

        public void Retangulo(RectangleF r, Color? preenchimento, float alfaPreenchimento, Color? borda, float larguraBordaPt, float alfaBorda)
        {
            if (preenchimento.HasValue)
                using (var b = new SolidBrush(Cor.Alfa(preenchimento.Value, alfaPreenchimento))) g.FillRectangle(b, r);
            if (borda.HasValue && larguraBordaPt > 0)
                using (var p = Caneta(borda.Value, larguraBordaPt, null, alfaBorda)) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
        }

        public void Circulo(PointF c, float raio, Color? preenchimento, Color? borda, float larguraBordaPt, float alfa)
        {
            var r = new RectangleF(c.X - raio, c.Y - raio, 2 * raio, 2 * raio);
            if (preenchimento.HasValue)
                using (var b = new SolidBrush(Cor.Alfa(preenchimento.Value, alfa))) g.FillEllipse(b, r);
            if (borda.HasValue && larguraBordaPt > 0)
                using (var p = Caneta(borda.Value, larguraBordaPt, null, alfa)) g.DrawEllipse(p, r);
        }

        public SizeF Medir(string texto, EstiloTexto e)
        {
            var f = Fonte(e);
            float largura = string.IsNullOrEmpty(texto) ? 0 : g.MeasureString(texto, f, PointF.Empty, formato).Width;
            return new SizeF(largura, Altura(f));
        }

        public void Texto(string texto, float x, float y, EstiloTexto e, Color cor, Alinh h, Alinh v, bool vertical)
        {
            if (string.IsNullOrEmpty(texto)) return;
            var f = Fonte(e);
            SizeF s = Medir(texto, e);
            float dx = h == Alinh.Inicio ? 0 : h == Alinh.Centro ? -s.Width / 2 : -s.Width;
            float dy = v == Alinh.Inicio ? 0 : v == Alinh.Centro ? -s.Height / 2 : -s.Height;
            using (var b = new SolidBrush(cor))
            {
                if (!vertical)
                {
                    g.DrawString(texto, f, b, x + dx, y + dy, formato);
                    return;
                }
                var estado = g.Save();
                g.TranslateTransform(x, y);
                g.RotateTransform(-90);
                g.DrawString(texto, f, b, dx, dy, formato);
                g.Restore(estado);
            }
        }

        public void Recortar(RectangleF r) { g.SetClip(r); }
        public void SemRecorte() { g.ResetClip(); }
    }

    /// <summary>Desenho em SVG, com as mesmas medidas de texto do GDI+.</summary>
    public sealed class SvgTela : ITela
    {
        readonly StringBuilder sb = new StringBuilder();
        readonly float k;
        readonly Graphics medidor;
        readonly Bitmap bitmapMedidor;
        int recortes;
        bool recortado;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public SvgTela(float pixelsPorPonto)
        {
            k = pixelsPorPonto;
            bitmapMedidor = new Bitmap(1, 1);
            medidor = Graphics.FromImage(bitmapMedidor);
        }

        public float K { get { return k; } }

        static string N(float v) { return v.ToString("0.##", Inv); }

        static string Esc(string s)
        {
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        static string Preenchimento(Color c, float alfa)
        {
            string s = "fill=\"" + Cor.Hex(c) + "\"";
            float a = alfa * c.A / 255f;
            if (a < 0.999f) s += " fill-opacity=\"" + N(a) + "\"";
            return s;
        }

        static string Traco(Color c, float largura, float alfa)
        {
            string s = "stroke=\"" + Cor.Hex(c) + "\" stroke-width=\"" + N(largura) + "\"";
            float a = alfa * c.A / 255f;
            if (a < 0.999f) s += " stroke-opacity=\"" + N(a) + "\"";
            return s;
        }

        public void Fundo(Color cor, float largura, float altura)
        {
            sb.AppendFormat("<rect x=\"0\" y=\"0\" width=\"{0}\" height=\"{1}\" {2}/>\n", N(largura), N(altura), Preenchimento(cor, 1));
        }

        public void Polilinha(PointF[] pts, Color cor, float larguraPt, float[] traco, float alfa)
        {
            if (pts.Length < 2) return;
            float w = Math.Max(0.5f, larguraPt * k);
            sb.Append("<polyline fill=\"none\" stroke-linejoin=\"round\" ").Append(Traco(cor, w, alfa));
            if (traco != null && traco.Length > 0)
            {
                sb.Append(" stroke-dasharray=\"");
                for (int i = 0; i < traco.Length; i++) sb.Append(i > 0 ? " " : "").Append(N(traco[i] * w));
                sb.Append("\"");
            }
            sb.Append(" points=\"");
            foreach (var p in pts) sb.Append(N(p.X)).Append(',').Append(N(p.Y)).Append(' ');
            sb.Append("\"/>\n");
        }

        public void Poligono(PointF[] pts, Color cor, float alfa)
        {
            if (pts.Length < 3) return;
            sb.Append("<polygon ").Append(Preenchimento(cor, alfa)).Append(" points=\"");
            foreach (var p in pts) sb.Append(N(p.X)).Append(',').Append(N(p.Y)).Append(' ');
            sb.Append("\"/>\n");
        }

        public void Retangulo(RectangleF r, Color? preenchimento, float alfaPreenchimento, Color? borda, float larguraBordaPt, float alfaBorda)
        {
            sb.AppendFormat("<rect x=\"{0}\" y=\"{1}\" width=\"{2}\" height=\"{3}\" ", N(r.X), N(r.Y), N(r.Width), N(r.Height));
            sb.Append(preenchimento.HasValue ? Preenchimento(preenchimento.Value, alfaPreenchimento) : "fill=\"none\"");
            if (borda.HasValue && larguraBordaPt > 0) sb.Append(' ').Append(Traco(borda.Value, larguraBordaPt * k, alfaBorda));
            sb.Append("/>\n");
        }

        public void Circulo(PointF c, float raio, Color? preenchimento, Color? borda, float larguraBordaPt, float alfa)
        {
            sb.AppendFormat("<circle cx=\"{0}\" cy=\"{1}\" r=\"{2}\" ", N(c.X), N(c.Y), N(raio));
            sb.Append(preenchimento.HasValue ? Preenchimento(preenchimento.Value, alfa) : "fill=\"none\"");
            if (borda.HasValue && larguraBordaPt > 0) sb.Append(' ').Append(Traco(borda.Value, larguraBordaPt * k, alfa));
            sb.Append("/>\n");
        }

        Font Fonte(EstiloTexto e) { return Fontes.Criar(e.Familia, e.Pt * k, e.Estilo); }

        public SizeF Medir(string texto, EstiloTexto e)
        {
            return new GdiTela(medidor, k).Medir(texto, e);
        }

        public void Texto(string texto, float x, float y, EstiloTexto e, Color cor, Alinh h, Alinh v, bool vertical)
        {
            if (string.IsNullOrEmpty(texto)) return;
            var f = Fonte(e);
            SizeF s = Medir(texto, e);
            float asc = f.Size * f.FontFamily.GetCellAscent(f.Style) / f.FontFamily.GetEmHeight(f.Style);
            float dx = h == Alinh.Inicio ? 0 : h == Alinh.Centro ? -s.Width / 2 : -s.Width;
            float dy = v == Alinh.Inicio ? 0 : v == Alinh.Centro ? -s.Height / 2 : -s.Height;
            string familia = e.Mono ? "'B612 Mono', monospace" : "B612, sans-serif";
            sb.AppendFormat("<text x=\"{0}\" y=\"{1}\" font-family=\"{2}\" font-size=\"{3}\" {4}",
                            N(vertical ? dx : x + dx), N(vertical ? dy + asc : y + dy + asc), familia, N(f.Size), Preenchimento(cor, 1));
            if (e.Negrito) sb.Append(" font-weight=\"bold\"");
            if (e.Italico) sb.Append(" font-style=\"italic\"");
            if (vertical) sb.AppendFormat(" transform=\"translate({0} {1}) rotate(-90)\"", N(x), N(y));
            sb.Append(" xml:space=\"preserve\">").Append(Esc(texto)).Append("</text>\n");
        }

        public void Recortar(RectangleF r)
        {
            SemRecorte();
            recortes++;
            sb.AppendFormat("<clipPath id=\"r{0}\"><rect x=\"{1}\" y=\"{2}\" width=\"{3}\" height=\"{4}\"/></clipPath>\n",
                            recortes, N(r.X), N(r.Y), N(r.Width), N(r.Height));
            sb.AppendFormat("<g clip-path=\"url(#r{0})\">\n", recortes);
            recortado = true;
        }

        public void SemRecorte()
        {
            if (recortado) sb.Append("</g>\n");
            recortado = false;
        }

        public string Documento(float largura, float altura)
        {
            SemRecorte();
            return "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
                   string.Format("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{0}\" height=\"{1}\" viewBox=\"0 0 {0} {1}\">\n",
                                 N(largura), N(altura)) + sb + "</svg>\n";
        }
    }
}
