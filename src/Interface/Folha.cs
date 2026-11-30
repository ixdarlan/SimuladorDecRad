using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using DecRad.Exportacao;
using DecRad.Graficos;

namespace DecRad.Interface
{
    /// <summary>Gráfico desenhado pelo <see cref="Desenhista"/>, com leitura das coordenadas sob o cursor.</summary>
    public class PainelGrafico : Controle
    {
        Func<Paleta, Figura> desenho;
        Figura figura;
        Bitmap cache;
        public Func<double, double, int, string> FormatoCursor;
        public event Action<string> CursorMudou;

        public Func<Paleta, Figura> Desenho
        {
            get { return desenho; }
            set { desenho = value; Redesenhar(); }
        }

        public void Redesenhar()
        {
            figura = null;
            if (cache != null) { cache.Dispose(); cache = null; }
            Invalidate();
        }

        public override void AplicarTema() { Redesenhar(); }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (cache != null) { cache.Dispose(); cache = null; }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (desenho == null || Width < 40 || Height < 40) return;
            if (cache == null)
            {
                cache = new Bitmap(Width, Height);
                using (var g = Graphics.FromImage(cache))
                {
                    try
                    {
                        figura = desenho(Tema.P);
                        Desenhista.Desenhar(figura, new GdiTela(g, Tema.KGrafico), Width, Height, Tema.P);
                    }
                    catch (Exception erro)
                    {
                        figura = null;
                        g.Clear(Tema.C("papel"));
                        TextRenderer.DrawText(g, "Não foi possível desenhar o gráfico: " + erro.Message, Tema.Fonte(12),
                                              new Rectangle(0, 0, Width, Height), Tema.C("erro"),
                                              TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                    }
                }
            }
            e.Graphics.DrawImageUnscaled(cache, 0, 0);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (cache == null) base.OnPaintBackground(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (CursorMudou == null) return;
            string texto = "";
            if (figura != null && FormatoCursor != null)
            {
                for (int i = 0; i < figura.Eixos.Count; i++)
                {
                    var ax = figura.Eixos[i];
                    if (!ax.Area.Contains(e.Location)) continue;
                    try { texto = FormatoCursor(ax.DadoX(e.X), ax.DadoY(e.Y), i) ?? ""; }
                    catch (Exception) { texto = ""; }
                    break;
                }
            }
            CursorMudou(texto);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (CursorMudou != null) CursorMudou("");
        }

        public Size TamanhoLogico
        {
            get { return new Size((int)Math.Round(Width / Tema.E), (int)Math.Round(Height / Tema.E)); }
        }
    }

    /// <summary>Tabela de valores (modo virtual: aguenta as 20 mil linhas de uma simulação longa).</summary>
    public class TabelaDados : DataGridView, ITematico
    {
        List<string[]> linhas = new List<string[]>();

        public TabelaDados()
        {
            VirtualMode = true;
            ReadOnly = true;
            AllowUserToAddRows = false;
            AllowUserToDeleteRows = false;
            AllowUserToResizeRows = false;
            RowHeadersVisible = false;
            BorderStyle = BorderStyle.None;
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            EnableHeadersVisualStyles = false;
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            ColumnHeadersHeight = Tema.Px(34);
            SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            RowTemplate.Height = Tema.Px(25);
            typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(this, true, null);
            CellValueNeeded += (s, e) =>
            {
                if (e.RowIndex < linhas.Count && e.ColumnIndex < linhas[e.RowIndex].Length) e.Value = linhas[e.RowIndex][e.ColumnIndex];
            };
            AplicarTema();
        }

        public void Preencher(IList<string> colunas, List<string[]> dados)
        {
            RowCount = 0;
            Columns.Clear();
            foreach (string c in colunas)
            {
                var col = new DataGridViewTextBoxColumn { HeaderText = c, SortMode = DataGridViewColumnSortMode.NotSortable };
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                Columns.Add(col);
            }
            linhas = dados;
            RowCount = dados.Count;
        }

        public void AplicarTema()
        {
            BackgroundColor = Tema.C("papel");
            GridColor = Tema.C("controle");
            DefaultCellStyle.BackColor = Tema.C("papel");
            DefaultCellStyle.ForeColor = Tema.C("tinta");
            DefaultCellStyle.SelectionBackColor = Tema.C("selecao");
            DefaultCellStyle.SelectionForeColor = Tema.C("tinta");
            DefaultCellStyle.Font = Tema.FonteMono(12);
            DefaultCellStyle.Padding = new Padding(Tema.Px(6), 0, Tema.Px(8), 0);
            ColumnHeadersDefaultCellStyle.BackColor = Tema.C("painel");
            ColumnHeadersDefaultCellStyle.ForeColor = Tema.C("tinta");
            ColumnHeadersDefaultCellStyle.SelectionBackColor = Tema.C("painel");
            ColumnHeadersDefaultCellStyle.Font = Tema.Fonte(12, true);
            ColumnHeadersDefaultCellStyle.Padding = new Padding(Tema.Px(6), 0, Tema.Px(8), 0);
            Tema.BarrasNativas(this);
            Invalidate();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Tema.BarrasNativas(this);
        }
    }

    /// <summary>Bloco "Desenvolvimento" abaixo do gráfico da calculadora.</summary>
    public class TextoExtra : Controle, IAltura
    {
        List<string> linhas = new List<string>();
        const TextFormatFlags Flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

        public void Definir(List<string> l) { linhas = l ?? new List<string>(); Invalidate(); }

        IEnumerable<KeyValuePair<string, Font>> Itens()
        {
            yield return new KeyValuePair<string, Font>("Desenvolvimento", Tema.Fonte(13, true));
            for (int i = 0; i < linhas.Count; i++)
                yield return new KeyValuePair<string, Font>((i + 1) + ". " + linhas[i], Tema.Fonte(13));
        }

        public int AlturaPara(int largura)
        {
            int h = Tema.Px(6);
            foreach (var it in Itens())
                h += TextRenderer.MeasureText(it.Key, it.Value, new Size(Math.Max(1, largura), int.MaxValue), Flags).Height + Tema.Px(6);
            return h;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            int y = Tema.Px(6);
            foreach (var it in Itens())
            {
                var s = TextRenderer.MeasureText(it.Key, it.Value, new Size(Width, int.MaxValue), Flags);
                TextRenderer.DrawText(e.Graphics, it.Key, it.Value, new Rectangle(0, y, Width, s.Height), Tema.C("tinta"), Flags);
                y += s.Height + Tema.Px(6);
            }
        }
    }

    /// <summary>Folha onde fica a figura: título acima, fonte abaixo (como pede a ABNT) e leitura do cursor.</summary>
    public class Folha : Controle
    {
        public readonly Rotulo Titulo, FonteTexto, LeituraCursor;
        public readonly Controle Area;
        public readonly PainelGrafico Grafico;
        public readonly TabelaDados Tabela;
        public readonly Rotulo Aviso;
        public readonly TextoExtra Extra;
        public string Modo;
        bool extraVisivel;

        public Folha()
        {
            Titulo = new Rotulo("", 14, true);
            FonteTexto = new Rotulo("", 12, false, true) { SemQuebra = true };
            LeituraCursor = new Rotulo("", 12, false, true) { SemQuebra = true, DireitaAlinhado = true };
            Area = new Controle();
            Grafico = new PainelGrafico();
            Grafico.CursorMudou += t => LeituraCursor.Text = t;
            Tabela = new TabelaDados { Visible = false };
            Aviso = new Rotulo("", 13, false, true) { Centralizado = true, Visible = false };
            Extra = new TextoExtra { Visible = false };
            Area.Controls.Add(Grafico);
            Area.Controls.Add(Tabela);
            Area.Controls.Add(Aviso);
            Grafico.Dock = DockStyle.Fill;
            Tabela.Dock = DockStyle.Fill;
            Aviso.Dock = DockStyle.Fill;
            Controls.Add(Titulo);
            Controls.Add(Area);
            Controls.Add(Extra);
            Controls.Add(FonteTexto);
            Controls.Add(LeituraCursor);
            BackColor = Tema.C("papel");
        }

        public override void AplicarTema()
        {
            BackColor = Tema.C("papel");
            base.AplicarTema();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Control pai = Parent;
            while (pai != null && pai.BackColor.A < 255) pai = pai.Parent;
            e.Graphics.Clear(pai != null ? pai.BackColor : Tema.C("bancada"));
            AntiSerrilhado(e.Graphics);
            using (var caminho = Tema.Arredondado(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Tema.Px(4)))
            {
                using (var b = new SolidBrush(Tema.C("papel"))) e.Graphics.FillPath(b, caminho);
                using (var p = new Pen(Tema.C("linha"))) e.Graphics.DrawPath(p, caminho);
            }
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            int m = Tema.Px(22), w = Width - 2 * m;
            int hTitulo = Titulo.AlturaPara(w);
            Titulo.SetBounds(m, Tema.Px(16), w, hTitulo);
            int hRodape = Math.Max(FonteTexto.AlturaPara(w), Tema.Px(18));
            int yRodape = Height - Tema.Px(14) - hRodape;
            int wCursor = Math.Min(LeituraCursor.LarguraNatural() + Tema.Px(4), w / 2);
            FonteTexto.SetBounds(m, yRodape, w - wCursor - Tema.Px(10), hRodape);
            LeituraCursor.SetBounds(m + w - wCursor, yRodape, wCursor, hRodape);
            int fimArea = yRodape - Tema.Px(2);
            if (extraVisivel)
            {
                int hExtra = Extra.AlturaPara(w);
                Extra.SetBounds(m, yRodape - Tema.Px(4) - hExtra, w, hExtra);
                fimArea = Extra.Top - Tema.Px(4);
            }
            int topoArea = Titulo.Bottom + Tema.Px(6);
            Area.SetBounds(Tema.Px(12), topoArea, Width - Tema.Px(24), Math.Max(10, fimArea - topoArea));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PerformLayout();
        }

        void Cabecalho(string titulo, string fonte)
        {
            Titulo.Text = titulo ?? "";
            FonteTexto.Text = string.IsNullOrEmpty(fonte) ? "" : "Fonte: " + fonte;
            PerformLayout();
        }

        void Mostrar(string modo)
        {
            Modo = modo;
            Grafico.Visible = modo == "figura";
            Tabela.Visible = modo == "tabela";
            Aviso.Visible = modo == "aviso";
        }

        public void Figura(Func<Paleta, Figura> desenho, string titulo, string fonte, Func<double, double, int, string> cursor)
        {
            Cabecalho(titulo, fonte);
            Grafico.FormatoCursor = cursor;
            Mostrar("figura");
            Grafico.Desenho = desenho;
        }

        public void TabelaDeDados(IList<string> colunas, List<string[]> linhas, string titulo, string fonte)
        {
            Cabecalho(titulo, fonte);
            Tabela.Preencher(colunas, linhas);
            Mostrar("tabela");
        }

        public void Mensagem(string texto, string titulo = "")
        {
            Cabecalho(titulo, "");
            Aviso.Text = texto;
            Mostrar("aviso");
        }

        public void TextoExtra(List<string> linhas)
        {
            extraVisivel = linhas != null;
            Extra.Visible = extraVisivel;
            Extra.Definir(linhas);
            PerformLayout();
        }

        public void Salvar(string caminho)
        {
            var t = Grafico.TamanhoLogico;
            ExportarFigura.Salvar(caminho, Grafico.Desenho, Tema.P, t.Width, t.Height);
        }
    }
}
