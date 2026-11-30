using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using DecRad.Fisica;
using DecRad.Graficos;

namespace DecRad.Interface
{
    /// <summary>Componente que sabe a própria altura para uma largura dada (usado pela Pilha).</summary>
    public interface IAltura { int AlturaPara(int largura); }

    /// <summary>Componente que redesenha ou recolore quando o tema muda.</summary>
    public interface ITematico { void AplicarTema(); }

    /// <summary>Área que rola com a roda do mouse.</summary>
    public interface IRolavel { void Rolar(int delta); }

    /// <summary>Base dos componentes desenhados à mão: fundo herdado do contêiner e buffer duplo.</summary>
    public class Controle : Control, ITematico
    {
        public Controle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Margin = Padding.Empty;
        }

        public Color Fundo
        {
            get
            {
                Control c = this;
                while (c != null && c.BackColor.A < 255) c = c.Parent;
                return c != null ? c.BackColor : Tema.C("painel");
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (var b = new SolidBrush(Fundo)) e.Graphics.FillRectangle(b, ClientRectangle);
        }

        public virtual void AplicarTema() { Invalidate(); }

        protected static void AntiSerrilhado(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }
    }

    /// <summary>Empilha os filhos na vertical, esticados na largura. A própria altura acompanha o conteúdo.</summary>
    public class Pilha : Controle
    {
        readonly HashSet<Control> ocultos = new HashSet<Control>();
        public bool AjustarAltura = true;

        public void Exibir(Control c, bool visivel)
        {
            c.Visible = visivel;
            if (visivel) ocultos.Remove(c); else ocultos.Add(c);
            PerformLayout();
        }

        public bool Oculto(Control c) { return ocultos.Contains(c); }

        public T Adicionar<T>(T c, int espacoAcima = 0) where T : Control
        {
            c.Margin = new Padding(c.Margin.Left, Tema.Px(espacoAcima), c.Margin.Right, c.Margin.Bottom);
            Controls.Add(c);
            return c;
        }

        protected override void OnControlRemoved(ControlEventArgs e)
        {
            base.OnControlRemoved(e);
            ocultos.Remove(e.Control);
        }

        public int AlturaConteudo(int largura)
        {
            int y = Padding.Top;
            int w = largura - Padding.Horizontal;
            foreach (Control c in Controls)
            {
                if (ocultos.Contains(c)) continue;
                y += c.Margin.Top;
                var ia = c as IAltura;
                y += (ia != null ? ia.AlturaPara(w - c.Margin.Horizontal) : c.Height) + c.Margin.Bottom;
            }
            return y + Padding.Bottom;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            int y = Padding.Top;
            int w = ClientSize.Width - Padding.Horizontal;
            foreach (Control c in Controls)
            {
                if (ocultos.Contains(c)) continue;
                y += c.Margin.Top;
                var ia = c as IAltura;
                int h = ia != null ? ia.AlturaPara(w - c.Margin.Horizontal) : c.Height;
                c.SetBounds(Padding.Left + c.Margin.Left, y, Math.Max(0, w - c.Margin.Horizontal), h);
                y += h + c.Margin.Bottom;
            }
            y += Padding.Bottom;
            if (AjustarAltura && Height != y) Height = y;
        }
    }

    /// <summary>Texto com quebra de linha automática.</summary>
    public class Rotulo : Controle, IAltura
    {
        float tamanho;
        bool negrito;
        public bool Suave;
        public string CorFixa;           // chave da paleta, por exemplo "erro"
        public bool Centralizado;
        public bool DireitaAlinhado;
        public bool SemQuebra;

        public Rotulo(string texto, float tamanho = 13, bool negrito = false, bool suave = false)
        {
            this.tamanho = tamanho;
            this.negrito = negrito;
            Suave = suave;
            Font = Tema.Fonte(tamanho, negrito);
            Text = texto ?? "";
            Height = AlturaPara(Tema.Px(240));
        }

        public float Tamanho
        {
            get { return tamanho; }
            set { tamanho = value; Font = Tema.Fonte(tamanho, negrito); }
        }

        TextFormatFlags Flags
        {
            get
            {
                var f = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
                f |= SemQuebra ? TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis : TextFormatFlags.WordBreak;
                if (Centralizado) f |= TextFormatFlags.HorizontalCenter;
                else if (DireitaAlinhado) f |= TextFormatFlags.Right;
                return f;
            }
        }

        public Color Cor { get { return CorFixa != null ? Tema.C(CorFixa) : Tema.C(Suave ? "tinta2" : "tinta"); } }

        public int AlturaPara(int largura)
        {
            if (string.IsNullOrEmpty(Text)) return 0;
            var s = TextRenderer.MeasureText(Text, Font, new Size(Math.Max(1, largura), int.MaxValue), Flags);
            return s.Height + Tema.Px(1);
        }

        public int LarguraNatural()
        {
            if (string.IsNullOrEmpty(Text)) return 0;
            return TextRenderer.MeasureText(Text, Font, new Size(int.MaxValue, int.MaxValue),
                                            TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width + Tema.Px(2);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            if (Parent != null) Parent.PerformLayout();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (string.IsNullOrEmpty(Text)) return;
            var f = Flags;
            if (Centralizado && !SemQuebra)
            {
                var s = TextRenderer.MeasureText(Text, Font, new Size(Width, int.MaxValue), f);
                var r = new Rectangle(0, Math.Max(0, (Height - s.Height) / 2), Width, s.Height);
                TextRenderer.DrawText(e.Graphics, Text, Font, r, Cor, f);
                return;
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Cor, f);
        }
    }

    public class Botao : Controle
    {
        public bool Primario, SemBorda, TextoEsquerda;
        bool sobre;

        public Botao(string texto, Action aoClicar, bool primario = false)
        {
            Text = texto;
            Primario = primario;
            Font = Tema.Fonte(13, primario);
            Height = Tema.Px(primario ? 38 : 34);
            Cursor = Cursors.Hand;
            if (aoClicar != null) Click += (s, e) => aoClicar();
        }

        public int LarguraNatural()
        {
            return TextRenderer.MeasureText(Text, Font).Width + Tema.Px(SemBorda ? 16 : 28);
        }

        protected override void OnMouseEnter(EventArgs e) { sobre = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { sobre = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            AntiSerrilhado(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var caminho = Tema.Arredondado(r, Tema.Px(6)))
            {
                Color? preenchimento = Primario ? Tema.C(sobre ? "acao_hover" : "acao") : sobre ? Tema.C("controle") : (Color?)null;
                if (preenchimento.HasValue)
                    using (var b = new SolidBrush(preenchimento.Value)) g.FillPath(b, caminho);
                if (!Primario && !SemBorda)
                    using (var p = new Pen(Tema.C("linha"), 1)) g.DrawPath(p, caminho);
            }
            var rt = TextoEsquerda ? new Rectangle(Tema.Px(8), 0, Width - Tema.Px(8), Height) : ClientRectangle;
            TextRenderer.DrawText(g, Text, Font, rt, Tema.C(Primario ? "acao_texto" : "tinta"),
                                  (TextoEsquerda ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter) | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Abas de texto com um traço sob a ativa (navegação principal e troca de gráfico).</summary>
    public class AbasTexto : Controle
    {
        readonly List<string> opcoes;
        readonly float tamanho;
        readonly Action<string> comando;
        readonly List<Rectangle> caixas = new List<Rectangle>();
        public string Atual;
        int sobre = -1;

        public AbasTexto(IEnumerable<string> opcoes, Action<string> comando, float tamanho = 13.5f)
        {
            this.opcoes = opcoes.ToList();
            this.comando = comando;
            this.tamanho = tamanho;
            Font = Tema.Fonte(tamanho);
            Height = Tema.Px(38);
            Cursor = Cursors.Hand;
            Medir();
        }

        void Medir()
        {
            caixas.Clear();
            int x = 0;
            foreach (string o in opcoes)
            {
                int w = TextRenderer.MeasureText(o, Font).Width + Tema.Px(18);
                caixas.Add(new Rectangle(x, 0, w, Tema.Px(32)));
                x += w + Tema.Px(4);
            }
            Width = x;
        }

        public IList<string> Opcoes { get { return opcoes.AsReadOnly(); } }

        public void Selecionar(string opcao, bool avisar = false)
        {
            Atual = opcao;
            Invalidate();
            if (avisar && comando != null) comando(opcao);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = caixas.FindIndex(c => c.Contains(e.Location));
            if (i != sobre) { sobre = i; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e) { sobre = -1; Invalidate(); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int i = caixas.FindIndex(c => c.Contains(e.Location));
            if (i >= 0) Selecionar(opcoes[i], true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            AntiSerrilhado(g);
            for (int i = 0; i < opcoes.Count; i++)
            {
                var r = caixas[i];
                if (i == sobre)
                    using (var caminho = Tema.Arredondado(r, Tema.Px(6)))
                    using (var b = new SolidBrush(Tema.C("controle")))
                        g.FillPath(b, caminho);
                bool ativo = opcoes[i] == Atual;
                TextRenderer.DrawText(g, opcoes[i], Font, r, Tema.C(ativo ? "tinta" : "tinta2"),
                                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                if (ativo)
                    using (var b = new SolidBrush(Tema.C("dados")))
                        g.FillRectangle(b, r.X + Tema.Px(9), r.Bottom + Tema.Px(1), r.Width - Tema.Px(18), Tema.Px(3));
            }
        }
    }

    /// <summary>Botões segmentados (Meia-vida | λ | p por passo; Papel | Lousa).</summary>
    public class Segmentado : Controle
    {
        readonly List<string> valores;
        readonly Action<string> comando;
        public string Valor;
        int sobre = -1;

        public Segmentado(IEnumerable<string> valores, Action<string> comando)
        {
            this.valores = valores.ToList();
            this.comando = comando;
            Valor = this.valores[0];
            Font = Tema.Fonte(12.5f);
            Height = Tema.Px(32);
            Cursor = Cursors.Hand;
        }

        public void Definir(string valor) { Valor = valor; Invalidate(); }

        Rectangle Segmento(int i)
        {
            int pad = Tema.Px(3);
            float w = (Width - 2f * pad) / valores.Count;
            return new Rectangle((int)(pad + i * w), pad, (int)w, Height - 2 * pad);
        }

        int Indice(Point p)
        {
            for (int i = 0; i < valores.Count; i++) if (Segmento(i).Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = Indice(e.Location);
            if (i != sobre) { sobre = i; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e) { sobre = -1; Invalidate(); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int i = Indice(e.Location);
            if (i < 0) return;
            Valor = valores[i];
            Invalidate();
            if (comando != null) comando(Valor);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            AntiSerrilhado(g);
            using (var caminho = Tema.Arredondado(new RectangleF(0, 0, Width - 1, Height - 1), Tema.Px(6)))
            using (var b = new SolidBrush(Tema.C("controle")))
                g.FillPath(b, caminho);
            for (int i = 0; i < valores.Count; i++)
            {
                var r = Segmento(i);
                bool sel = valores[i] == Valor;
                if (sel || i == sobre)
                    using (var caminho = Tema.Arredondado(r, Tema.Px(5)))
                    using (var b = new SolidBrush(Tema.C(sel ? "papel" : "linha")))
                        g.FillPath(b, caminho);
                TextRenderer.DrawText(g, valores[i], Font, r, Tema.C("tinta"),
                                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }

    /// <summary>Caixa de seleção.</summary>
    public class CaixaSelecao : Controle
    {
        bool marcado;
        public event Action Mudou;

        public CaixaSelecao(string texto, bool marcado, Action aoMudar = null)
        {
            Text = texto;
            this.marcado = marcado;
            Font = Tema.Fonte(13);
            Height = Tema.Px(28);
            Cursor = Cursors.Hand;
            if (aoMudar != null) Mudou += aoMudar;
        }

        public bool Marcado
        {
            get { return marcado; }
            set { marcado = value; Invalidate(); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            marcado = !marcado;
            Invalidate();
            if (Mudou != null) Mudou();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            AntiSerrilhado(g);
            int lado = Tema.Px(18);
            var r = new RectangleF(1, (Height - lado) / 2f, lado - 1, lado - 1);
            using (var caminho = Tema.Arredondado(r, Tema.Px(4)))
            {
                if (marcado)
                {
                    using (var b = new SolidBrush(Tema.C("acao"))) g.FillPath(b, caminho);
                    using (var p = new Pen(Tema.C("acao_texto"), Math.Max(1.5f, 2 * Tema.E)))
                    {
                        p.StartCap = p.EndCap = LineCap.Round;
                        g.DrawLines(p, new[]
                        {
                            new PointF(r.X + r.Width * 0.24f, r.Y + r.Height * 0.52f),
                            new PointF(r.X + r.Width * 0.43f, r.Y + r.Height * 0.72f),
                            new PointF(r.X + r.Width * 0.77f, r.Y + r.Height * 0.30f)
                        });
                    }
                }
                else
                {
                    using (var p = new Pen(Tema.C("tinta2"), 2 * Tema.E)) g.DrawPath(p, caminho);
                }
            }
            var rt = new Rectangle(lado + Tema.Px(8), 0, Width - lado - Tema.Px(8), Height);
            TextRenderer.DrawText(g, Text, Font, rt, Tema.C("tinta"), TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
        }
    }

    /// <summary>Botão de opção (a exclusividade fica por conta de quem usa).</summary>
    public class Opcao : Controle
    {
        bool marcada;
        public readonly string Chave;
        public event Action<string> Escolhida;

        public Opcao(string chave, string texto)
        {
            Chave = chave;
            Text = texto;
            Font = Tema.Fonte(13);
            Height = Tema.Px(30);
            Cursor = Cursors.Hand;
        }

        public bool Marcada
        {
            get { return marcada; }
            set { marcada = value; Invalidate(); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (Escolhida != null) Escolhida(Chave);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            AntiSerrilhado(g);
            float lado = Tema.Px(18);
            var r = new RectangleF(1, (Height - lado) / 2f, lado - 1, lado - 1);
            if (marcada)
            {
                using (var b = new SolidBrush(Tema.C("acao"))) g.FillEllipse(b, r);
                float m = lado * 0.33f;
                using (var b = new SolidBrush(Fundo)) g.FillEllipse(b, RectangleF.Inflate(r, -m, -m));
            }
            else
            {
                using (var p = new Pen(Tema.C("tinta2"), 2 * Tema.E)) g.DrawEllipse(p, RectangleF.Inflate(r, -Tema.E, -Tema.E));
            }
            var rt = new Rectangle((int)lado + Tema.Px(8), 0, Width - (int)lado - Tema.Px(8), Height);
            TextRenderer.DrawText(g, Text, Font, rt, Tema.C("tinta"), TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Controle deslizante com passos discretos.</summary>
    public class Deslizante : Controle
    {
        readonly double de, ate;
        readonly int passos;
        double valor;
        bool arrastando;
        public event Action<double> Mudou;

        public Deslizante(double de, double ate, int passos, Action<double> aoMudar)
        {
            this.de = de;
            this.ate = ate;
            this.passos = passos;
            valor = de;
            Height = Tema.Px(22);
            Cursor = Cursors.Hand;
            if (aoMudar != null) Mudou += aoMudar;
        }

        public double Valor
        {
            get { return valor; }
            set { valor = Math.Max(de, Math.Min(ate, value)); Invalidate(); }
        }

        float Raio { get { return Tema.Px(8); } }

        void Mover(int x)
        {
            float x0 = Raio, x1 = Width - Raio;
            double f = Math.Max(0, Math.Min(1, (x - x0) / (x1 - x0)));
            f = Math.Round(f * passos) / passos;
            double novo = de + f * (ate - de);
            if (Math.Abs(novo - valor) < 1e-12) return;
            valor = novo;
            Invalidate();
            if (Mudou != null) Mudou(valor);
        }

        protected override void OnMouseDown(MouseEventArgs e) { arrastando = true; Capture = true; Mover(e.X); }
        protected override void OnMouseMove(MouseEventArgs e) { if (arrastando) Mover(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { arrastando = false; Capture = false; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            AntiSerrilhado(g);
            float x0 = Raio, x1 = Width - Raio, yc = Height / 2f;
            float f = (float)((valor - de) / (ate - de));
            float xv = x0 + f * (x1 - x0);
            float esp = Tema.Px(4);
            using (var caminho = Tema.Arredondado(new RectangleF(x0, yc - esp / 2, x1 - x0, esp), esp / 2))
            using (var b = new SolidBrush(Tema.C("controle")))
                g.FillPath(b, caminho);
            if (xv > x0)
                using (var caminho = Tema.Arredondado(new RectangleF(x0, yc - esp / 2, xv - x0, esp), esp / 2))
                using (var b = new SolidBrush(Tema.C("tinta2")))
                    g.FillPath(b, caminho);
            using (var b = new SolidBrush(Tema.C("acao"))) g.FillEllipse(b, xv - Raio, yc - Raio, 2 * Raio, 2 * Raio);
        }
    }

    sealed class CoresMenu : ProfessionalColorTable
    {
        public override Color MenuItemSelected { get { return Tema.C("controle"); } }
        public override Color MenuItemBorder { get { return Tema.C("controle"); } }
        public override Color MenuBorder { get { return Tema.C("linha"); } }
        public override Color ToolStripDropDownBackground { get { return Tema.C("papel"); } }
        public override Color ImageMarginGradientBegin { get { return Tema.C("papel"); } }
        public override Color ImageMarginGradientMiddle { get { return Tema.C("papel"); } }
        public override Color ImageMarginGradientEnd { get { return Tema.C("papel"); } }
        public override Color MenuItemSelectedGradientBegin { get { return Tema.C("controle"); } }
        public override Color MenuItemSelectedGradientEnd { get { return Tema.C("controle"); } }
        public override Color MenuItemPressedGradientBegin { get { return Tema.C("controle"); } }
        public override Color MenuItemPressedGradientEnd { get { return Tema.C("controle"); } }
    }

    sealed class RenderizadorMenu : ToolStripProfessionalRenderer
    {
        public RenderizadorMenu() : base(new CoresMenu()) { RoundedEdges = false; }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = Tema.C("tinta");
            base.OnRenderItemText(e);
        }
    }

    /// <summary>Menu de opções (lista suspensa) desenhado no estilo do programa.</summary>
    public class MenuOpcoes : Controle
    {
        List<string> valores;
        readonly Action<string> comando;
        string valor;
        bool sobre;

        public MenuOpcoes(IEnumerable<string> valores, Action<string> comando)
        {
            this.valores = valores.ToList();
            this.comando = comando;
            valor = this.valores.Count > 0 ? this.valores[0] : "";
            Font = Tema.Fonte(13);
            Height = Tema.Px(34);
            Cursor = Cursors.Hand;
        }

        public string Valor { get { return valor; } }

        /// <summary>Muda o valor mostrado sem avisar (como o set do CTkOptionMenu).</summary>
        public void Definir(string v) { valor = v; Invalidate(); }

        protected override void OnMouseEnter(EventArgs e) { sobre = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { sobre = false; Invalidate(); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            var lista = new ContextMenuStrip
            {
                Renderer = new RenderizadorMenu(),
                ShowImageMargin = false,
                ShowCheckMargin = false,
                Font = Font,
                BackColor = Tema.C("papel"),
                MinimumSize = new Size(Width, 0)
            };
            foreach (string v in valores)
            {
                string escolhido = v;
                var item = new ToolStripMenuItem(v)
                {
                    ForeColor = Tema.C("tinta"),
                    Font = v == valor ? Tema.Fonte(13, true) : Font,
                    Padding = new Padding(Tema.Px(4), Tema.Px(5), Tema.Px(4), Tema.Px(5))
                };
                item.Click += (s, a) =>
                {
                    valor = escolhido;
                    Invalidate();
                    if (comando != null) comando(escolhido);
                };
                lista.Items.Add(item);
            }
            lista.Closed += (s, a) => BeginInvoke(new Action(lista.Dispose));
            lista.Show(this, new Point(0, Height + Tema.Px(2)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            AntiSerrilhado(g);
            using (var caminho = Tema.Arredondado(new RectangleF(0, 0, Width - 1, Height - 1), Tema.Px(6)))
            using (var b = new SolidBrush(Tema.C(sobre ? "linha" : "controle")))
                g.FillPath(b, caminho);
            int seta = Tema.Px(26);
            var rt = new Rectangle(Tema.Px(10), 0, Width - Tema.Px(10) - seta, Height);
            TextRenderer.DrawText(g, valor, Font, rt, Tema.C("tinta"),
                                  TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            float cx = Width - seta / 2f - Tema.Px(4), cy = Height / 2f, l = Tema.Px(4);
            using (var p = new Pen(Tema.C("tinta"), 1.6f * Tema.E))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawLines(p, new[] { new PointF(cx - l, cy - l / 2), new PointF(cx, cy + l / 2), new PointF(cx + l, cy - l / 2) });
            }
        }
    }

    /// <summary>Caixa de texto com borda arredondada.</summary>
    public class CampoTexto : Controle
    {
        public readonly TextBox Caixa;
        bool erro, programatico;
        public event Action Editou, Confirmou;

        public CampoTexto(string valor)
        {
            Height = Tema.Px(34);
            Caixa = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Tema.Fonte(13),
                Text = valor ?? ""
            };
            Caixa.TextChanged += (s, e) => { if (!programatico && Editou != null) Editou(); };
            Caixa.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && !e.Control)
                {
                    e.SuppressKeyPress = true;
                    if (Confirmou != null) Confirmou();
                }
            };
            Controls.Add(Caixa);
            Cursor = Cursors.IBeam;
            AplicarTema();
        }

        protected override void OnMouseDown(MouseEventArgs e) { Caixa.Focus(); }

        public void Definir(string texto)
        {
            programatico = true;
            Caixa.Text = texto;
            programatico = false;
        }

        public bool Erro
        {
            get { return erro; }
            set { if (erro != value) { erro = value; Invalidate(); } }
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            if (Caixa == null) return;
            int m = Tema.Px(10);
            Caixa.SetBounds(m, (Height - Caixa.Height) / 2, Math.Max(10, Width - 2 * m), Caixa.Height);
        }

        public override void AplicarTema()
        {
            Caixa.BackColor = Tema.C("campo");
            Caixa.ForeColor = Tema.C("tinta");
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            AntiSerrilhado(g);
            float w = erro ? 2 * Tema.E : 1;
            var r = new RectangleF(w / 2, w / 2, Width - w - 0.5f, Height - w - 0.5f);
            using (var caminho = Tema.Arredondado(r, Tema.Px(6)))
            {
                using (var b = new SolidBrush(Tema.C("campo"))) g.FillPath(b, caminho);
                using (var p = new Pen(Tema.C(erro ? "erro" : "linha"), w)) g.DrawPath(p, caminho);
            }
        }
    }

    /// <summary>Rótulo, caixa de texto e, opcionalmente, menu de unidade de tempo.</summary>
    public class Campo : Pilha
    {
        readonly Rotulo titulo, dica;
        readonly LinhaCampo linha;
        public readonly CampoTexto Entrada;
        readonly MenuOpcoes unidade;
        public event Action Editado, Confirmado;

        sealed class LinhaCampo : Controle, IAltura
        {
            public CampoTexto Entrada;
            public MenuOpcoes Unidade;
            public bool MostrarUnidade = true;

            public int AlturaPara(int largura) { return Tema.Px(34); }

            protected override void OnLayout(LayoutEventArgs e)
            {
                if (Entrada == null) return;
                bool comUnidade = Unidade != null && MostrarUnidade;
                int wu = comUnidade ? Tema.Px(104) : 0, gap = comUnidade ? Tema.Px(6) : 0;
                Entrada.SetBounds(0, 0, Width - wu - gap, Height);
                if (Unidade != null)
                {
                    Unidade.Visible = comUnidade;
                    Unidade.SetBounds(Width - wu, 0, wu, Height);
                }
            }
        }

        public Campo(string tituloTexto, string valor = "", string unidadeChave = null, string dicaTexto = null,
                     Action aoEditar = null, Action aoConfirmar = null)
        {
            titulo = Adicionar(new Rotulo(tituloTexto, 12.5f, false, true));
            Entrada = new CampoTexto(valor);
            linha = new LinhaCampo { Entrada = Entrada };
            linha.Controls.Add(Entrada);
            if (unidadeChave != null)
            {
                unidade = new MenuOpcoes(Unidades.Ordem.Select(Unidades.Nome), null);
                unidade.Definir(Unidades.Nome(unidadeChave));
                linha.Unidade = unidade;
                linha.Controls.Add(unidade);
            }
            Adicionar(linha, 3);
            dica = Adicionar(new Rotulo(dicaTexto ?? "", 11.5f, false, true), 2);
            if (string.IsNullOrEmpty(dicaTexto)) Exibir(dica, false);
            Entrada.Editou += () => { if (Editado != null) Editado(); };
            Entrada.Confirmou += () => { if (Confirmado != null) Confirmado(); };
            if (aoEditar != null) Editado += aoEditar;
            if (aoConfirmar != null) Confirmado += aoConfirmar;
        }

        public string Texto { get { return Entrada.Caixa.Text; } }

        public void Definir(string valor) { Entrada.Definir(valor); }

        public double? Numero(string nome, bool inteiro = false, bool vazioOk = false)
        {
            if (vazioOk && Texto.Trim().Length == 0)
            {
                MarcarErro(false);
                return null;
            }
            try
            {
                double v = Fmt.LerNumero(Texto, nome, inteiro);
                MarcarErro(false);
                return v;
            }
            catch (ErroEntrada)
            {
                MarcarErro(true);
                throw;
            }
        }

        public double Valor(string nome) { return Numero(nome).Value; }

        public long Inteiro(string nome) { return (long)Numero(nome, true).Value; }

        public void MarcarErro(bool erro) { Entrada.Erro = erro; }

        public string Unidade { get { return unidade != null ? Unidades.PorNome(unidade.Valor) : "a"; } }

        public void DefinirUnidade(string chave) { if (unidade != null) unidade.Definir(Unidades.Nome(chave)); }

        public void MudarTitulo(string texto) { titulo.Text = texto; }

        public void MudarDica(string texto)
        {
            dica.Text = texto;
            Exibir(dica, !string.IsNullOrEmpty(texto));
        }

        public void MostrarUnidade(bool visivel)
        {
            linha.MostrarUnidade = visivel;
            linha.PerformLayout();
        }
    }

    /// <summary>Bloco do painel de controles: título curto e conteúdo.</summary>
    public class Grupo : Pilha
    {
        public readonly Pilha Corpo;

        public Grupo(string titulo, string descricao = null)
        {
            Adicionar(new Rotulo(titulo, 14, true));
            if (!string.IsNullOrEmpty(descricao)) Adicionar(new Rotulo(descricao, 12, false, true), 2);
            Corpo = Adicionar(new Pilha(), 8);
        }
    }

    /// <summary>Tabela de resultados: grandeza em cima, valor embaixo, como num relatório de laboratório.</summary>
    public class Resultados : Pilha
    {
        readonly Pilha corpo;
        public readonly Rotulo Vazio;

        public Resultados(string titulo = "Resultados")
        {
            Adicionar(new Rotulo(titulo, 14, true));
            corpo = Adicionar(new Pilha(), 10);
            Vazio = corpo.Adicionar(new Rotulo("Os valores aparecem aqui depois da primeira execução.", 12, false, true));
        }

        public void Definir(IList<KeyValuePair<string, string>> linhas, string destaque = null)
        {
            corpo.SuspendLayout();
            while (corpo.Controls.Count > 0)
            {
                var c = corpo.Controls[0];
                corpo.Controls.RemoveAt(0);
                c.Dispose();
            }
            if (!string.IsNullOrEmpty(destaque)) corpo.Adicionar(new Rotulo(destaque, 21, true)).Margin = new Padding(0, 0, 0, Tema.Px(12));
            foreach (var l in linhas)
            {
                corpo.Adicionar(new Rotulo(l.Key, 12, false, true));
                corpo.Adicionar(new Rotulo(l.Value, 14)).Margin = new Padding(0, 0, 0, Tema.Px(9));
            }
            corpo.ResumeLayout();
            corpo.PerformLayout();
        }
    }

    /// <summary>Área com rolagem vertical e barra fina desenhada no tom do tema.</summary>
    public class Rolagem : Controle, IRolavel
    {
        public readonly Control Conteudo;
        int deslocamento;
        bool arrastando, sobreBarra;
        int arrasteInicio, deslocamentoInicio;

        public Rolagem(Control conteudo)
        {
            Conteudo = conteudo;
            Controls.Add(conteudo);
            conteudo.Resize += (s, e) => Ajustar();
        }

        public int LarguraBarra { get { return Tema.Px(10); } }

        int Maximo { get { return Math.Max(0, Conteudo.Height - Height); } }

        void Ajustar()
        {
            deslocamento = Math.Max(0, Math.Min(Maximo, deslocamento));
            if (Conteudo.Top != -deslocamento) Conteudo.Top = -deslocamento;
            Invalidate();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            int w = Width - LarguraBarra;
            var ia = Conteudo as IAltura;
            int h = ia != null ? ia.AlturaPara(w) : Conteudo.Height;
            Conteudo.SetBounds(0, -deslocamento, w, h);
            Ajustar();
        }

        public void Rolar(int delta) { RolarPara(deslocamento - delta * Tema.Px(48) / 120); }

        public void RolarPara(int y)
        {
            deslocamento = Math.Max(0, Math.Min(Maximo, y));
            Conteudo.Top = -deslocamento;
            Invalidate();
        }

        public int Deslocamento { get { return deslocamento; } }

        RectangleF Polegar()
        {
            if (Conteudo.Height <= Height || Height <= 0) return RectangleF.Empty;
            float h = Math.Max(Tema.Px(30), Height * (float)Height / Conteudo.Height);
            float y = (Height - h) * deslocamento / Maximo;
            return new RectangleF(Width - LarguraBarra + Tema.Px(2), y + 2, Tema.Px(6), h - 4);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            var p = Polegar();
            if (p.IsEmpty || e.X < Width - LarguraBarra) return;
            if (p.Contains(e.Location))
            {
                arrastando = true;
                arrasteInicio = e.Y;
                deslocamentoInicio = deslocamento;
                Capture = true;
            }
            else
            {
                RolarPara(deslocamento + (e.Y < p.Top ? -Height : Height) * 9 / 10);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool sobre = e.X >= Width - LarguraBarra;
            if (sobre != sobreBarra) { sobreBarra = sobre; Invalidate(); }
            if (!arrastando) return;
            var p = Polegar();
            float curso = Height - p.Height - 4;
            if (curso > 0) RolarPara(deslocamentoInicio + (int)((e.Y - arrasteInicio) * Maximo / curso));
        }

        protected override void OnMouseUp(MouseEventArgs e) { arrastando = false; Capture = false; }
        protected override void OnMouseLeave(EventArgs e) { sobreBarra = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var p = Polegar();
            if (p.IsEmpty) return;
            AntiSerrilhado(e.Graphics);
            using (var caminho = Tema.Arredondado(p, Tema.Px(3)))
            using (var b = new SolidBrush(Tema.C(sobreBarra || arrastando ? "tinta2" : "linha")))
                e.Graphics.FillPath(b, caminho);
        }
    }

    /// <summary>Célula do isótopo como na Carta de Nuclídeos de Karlsruhe.</summary>
    public class CelulaNuclideo : Controle
    {
        public Isotopo Iso;
        public string TextoPersonalizado = "?";

        public CelulaNuclideo()
        {
            Size = new Size(Tema.Px(76), Tema.Px(76));
        }

        public void Definir(Isotopo iso, string meiaVida = "")
        {
            Iso = iso;
            TextoPersonalizado = string.IsNullOrEmpty(meiaVida) ? "?" : meiaVida;
            Invalidate();
        }

        public static string TextoMeiaVida(Isotopo iso)
        {
            return iso.Estavel ? "estável" : Fmt.Auto(iso.MeiaVida, 3) + " " + iso.Unidade;
        }

        static void Centro(Graphics g, string texto, Font f, float cx, float cy, Color cor)
        {
            var s = TextRenderer.MeasureText(texto, f, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, texto, f, new Point((int)(cx - s.Width / 2f), (int)(cy - s.Height / 2f)), cor,
                                  TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int l = Math.Min(Width, Height);
            var r = new Rectangle(1, 1, l - 2, l - 2);
            if (Iso == null)
            {
                using (var p = new Pen(Tema.C("tinta2")) { DashPattern = new[] { 3f, 3f } }) g.DrawRectangle(p, r);
                Centro(g, "X", Tema.Fonte(19, true), l / 2f, l * 0.38f, Tema.C("tinta2"));
                Centro(g, TextoPersonalizado, Tema.Fonte(10.5f), l / 2f, l * 0.66f, Tema.C("tinta2"));
                Centro(g, "personalizado", Tema.Fonte(9.5f), l / 2f, l * 0.84f, Tema.C("tinta2"));
                return;
            }
            Color texto = Karlsruhe.Texto(Iso.Modo);
            using (var b = new SolidBrush(Karlsruhe.Fundo(Iso.Modo))) g.FillRectangle(b, r);
            using (var p = new Pen(Tema.C("tinta"))) g.DrawRectangle(p, r);
            Centro(g, Iso.Elemento + " " + Iso.RotuloMassa, Tema.Fonte(Iso.Elemento.Length < 2 ? 17 : 15.5f, true), l / 2f, l * 0.36f, texto);
            Centro(g, TextoMeiaVida(Iso), Tema.Fonte(10.5f), l / 2f, l * 0.64f, texto);
            Centro(g, Catalogo.Modos[Iso.Modo], Tema.Fonte(10.5f), l / 2f, l * 0.84f, texto);
        }
    }

    /// <summary>Menu de isótopos com a célula colorida pelo modo de decaimento.</summary>
    public class SeletorIsotopo : Pilha
    {
        public const string Personalizado = "Personalizado";
        readonly Action<Isotopo> aoEscolher;
        readonly MenuOpcoes menu;
        readonly CelulaNuclideo celula;
        readonly Rotulo nome, detalhe;
        public Isotopo Iso;

        sealed class Linha : Controle, IAltura
        {
            public CelulaNuclideo Celula;
            public Pilha Texto;

            public int AlturaPara(int largura)
            {
                return Math.Max(Celula.Height, Texto.AlturaConteudo(largura - Celula.Width - Tema.Px(12)));
            }

            protected override void OnLayout(LayoutEventArgs e)
            {
                if (Celula == null || Texto == null) return;
                Celula.Location = new Point(0, 0);
                int x = Celula.Width + Tema.Px(12);
                Texto.SetBounds(x, 0, Width - x, Texto.AlturaConteudo(Width - x));
                // o texto mudou de tamanho: a pilha de fora precisa recalcular a altura desta linha
                if (Width > 0 && Height != AlturaPara(Width) && Parent != null) Parent.PerformLayout();
            }
        }

        public SeletorIsotopo(Action<Isotopo> aoEscolher, string padrao = "C-14", bool permitirPersonalizado = true)
        {
            this.aoEscolher = aoEscolher;
            var valores = new List<string>();
            if (permitirPersonalizado) valores.Add(Personalizado);
            valores.AddRange(Catalogo.Lista.Select(i => i.Rotulo));
            menu = Adicionar(new MenuOpcoes(valores, Escolheu));
            celula = new CelulaNuclideo();
            var texto = new Pilha();
            nome = texto.Adicionar(new Rotulo("", 13, true));
            detalhe = texto.Adicionar(new Rotulo("", 12, false, true), 2);
            var linha = new Linha { Celula = celula, Texto = texto };
            linha.Controls.Add(celula);
            linha.Controls.Add(texto);
            Adicionar(linha, 10);
            Selecionar(Catalogo.Buscar(padrao));
        }

        void Escolheu(string valor)
        {
            Selecionar(Catalogo.PorRotulo(valor));
            if (aoEscolher != null) aoEscolher(Iso);
        }

        public void Selecionar(Isotopo iso, string meiaVidaTexto = "")
        {
            Iso = iso;
            if (iso == null)
            {
                menu.Definir(Personalizado);
                celula.Definir(null, meiaVidaTexto);
                nome.Text = "Isótopo personalizado";
                detalhe.Text = "Defina a meia-vida, a constante λ ou a probabilidade por passo.";
                return;
            }
            menu.Definir(iso.Rotulo);
            celula.Definir(iso);
            var produto = Catalogo.Buscar(iso.Produto);
            string destino = produto != null ? produto.Simbolo : iso.Produto;
            string modo = Catalogo.NomesModos[iso.Modo];
            nome.Text = iso.Nome;
            detalhe.Text = char.ToUpper(modo[0]) + modo.Substring(1) + ", gera " + destino + ". " + iso.Uso + ".";
        }

        public void Personalizar(string meiaVidaTexto = "")
        {
            if (Iso != null || meiaVidaTexto != celula.TextoPersonalizado) Selecionar(null, meiaVidaTexto);
        }
    }

    /// <summary>Três células da carta de nuclídeos ligadas por setas.</summary>
    public class DiagramaCadeia : Controle
    {
        Isotopo[] isos;
        double ramificacao = 1.0;

        public DiagramaCadeia() { Height = Tema.Px(96); }

        public void Definir(Isotopo[] isos, double ramificacao)
        {
            this.isos = isos;
            this.ramificacao = ramificacao;
            Invalidate();
        }

        static void Centro(Graphics g, string texto, Font f, float cx, float cy, Color cor)
        {
            var s = TextRenderer.MeasureText(texto, f, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, texto, f, new Point((int)(cx - s.Width / 2f), (int)(cy - s.Height / 2f)), cor,
                                  TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            AntiSerrilhado(g);
            int lado = Tema.Px(64);
            float[] xs = { 0, (Width - lado) / 2f, Width - lado - 1 };
            int y0 = Tema.Px(24);
            string[] vazios = { "Pai", "Filho", "Final" };
            for (int i = 0; i < 3; i++)
            {
                float x = xs[i];
                var r = new RectangleF(x + 1, y0, lado - 1, lado);
                Isotopo iso = isos != null ? isos[i] : null;
                if (iso == null)
                {
                    using (var p = new Pen(Tema.C("tinta2")) { DashPattern = new[] { 3f, 3f } }) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
                    Centro(g, vazios[i], Tema.Fonte(11.5f, true), x + lado / 2f, y0 + lado / 2f, Tema.C("tinta2"));
                    continue;
                }
                Color texto = Karlsruhe.Texto(iso.Modo);
                using (var b = new SolidBrush(Karlsruhe.Fundo(iso.Modo))) g.FillRectangle(b, r);
                using (var p = new Pen(Tema.C("tinta"))) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
                Centro(g, iso.Elemento + " " + iso.RotuloMassa, Tema.Fonte(13, true), x + lado / 2f, y0 + lado * 0.36f, texto);
                Centro(g, CelulaNuclideo.TextoMeiaVida(iso), Tema.Fonte(9.5f), x + lado / 2f, y0 + lado * 0.70f, texto);
            }
            for (int i = 0; i < 2; i++)
            {
                float x1 = xs[i] + lado + Tema.Px(5), x2 = xs[i + 1] - Tema.Px(5), ym = y0 + lado / 2f;
                using (var p = new Pen(Tema.C("tinta"), 1.4f * Tema.E))
                {
                    p.CustomEndCap = new AdjustableArrowCap(3.5f, 4.5f, true);
                    g.DrawLine(p, x1, ym, x2, ym);
                }
                string rotulo = isos != null && isos[i] != null ? Catalogo.Modos[isos[i].Modo] : "";
                if (i == 0 && ramificacao < 1) rotulo = (rotulo + " " + Fmt.Num(ramificacao * 100, 1) + "%").Trim();
                Centro(g, rotulo, Tema.Fonte(11), (x1 + x2) / 2, y0 - Tema.Px(10), Tema.C("tinta"));
            }
        }
    }
}
