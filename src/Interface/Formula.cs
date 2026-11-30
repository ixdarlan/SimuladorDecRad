using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;
using DecRad.Graficos;

namespace DecRad.Interface
{
    /// <summary>
    /// Desenho de fórmulas a partir de um subconjunto do LaTeX (frações, índices, raiz, parênteses que
    /// crescem, letras gregas e \mathrm), com a fonte Cambria. Usado na aba Teoria.
    /// </summary>
    public sealed class Formula
    {
        abstract class No
        {
            public float L, A, D;   // largura, altura acima e abaixo da linha de base
            public abstract void Medir(Graphics g);
            public abstract void Desenhar(Graphics g, float x, float b, Color cor);
        }

        sealed class Texto : No
        {
            public string S;
            public Font F;
            public float Px, Extra;
            public bool Operador, Relacao;
            public float EspacoAntes, EspacoDepois;

            public override void Medir(Graphics g)
            {
                L = TextRenderer.MeasureText(g, S, F, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width + Extra
                    + EspacoAntes + EspacoDepois;
                A = 0.72f * Px;
                D = 0.24f * Px;
            }

            public override void Desenhar(Graphics g, float x, float b, Color cor)
            {
                var fam = F.FontFamily;
                float asc = F.Size * fam.GetCellAscent(F.Style) / fam.GetEmHeight(F.Style);
                TextRenderer.DrawText(g, S, F, new Point((int)Math.Round(x + EspacoAntes), (int)Math.Round(b - asc)), cor,
                                      TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
        }

        sealed class Espaco : No
        {
            public Espaco(float l) { L = l; }
            public override void Medir(Graphics g) { }
            public override void Desenhar(Graphics g, float x, float b, Color cor) { }
        }

        sealed class Linha : No
        {
            public readonly List<No> Itens = new List<No>();

            public override void Medir(Graphics g)
            {
                for (int i = 0; i < Itens.Count; i++)
                {
                    var t = Itens[i] as Texto;
                    if (t != null && (t.Operador || t.Relacao))
                    {
                        No antes = i > 0 ? Itens[i - 1] : null;
                        var ta = antes as Texto;
                        bool unario = t.Operador && (antes == null || (ta != null && (ta.Operador || ta.Relacao || ta.S == "(" || ta.S == "[" || ta.S == ",")));
                        float e = unario ? 0 : (t.Relacao ? 0.28f : 0.22f) * t.Px;
                        t.EspacoAntes = t.EspacoDepois = e;
                    }
                }
                L = 0; A = 0; D = 0;
                foreach (var n in Itens)
                {
                    n.Medir(g);
                    L += n.L;
                    A = Math.Max(A, n.A);
                    D = Math.Max(D, n.D);
                }
            }

            public override void Desenhar(Graphics g, float x, float b, Color cor)
            {
                foreach (var n in Itens)
                {
                    n.Desenhar(g, x, b, cor);
                    x += n.L;
                }
            }
        }

        sealed class Fracao : No
        {
            public No Num, Den;
            public float Px;
            float eixo, esp, gap;

            public override void Medir(Graphics g)
            {
                Num.Medir(g);
                Den.Medir(g);
                eixo = 0.27f * Px; esp = Math.Max(1f, 0.055f * Px); gap = 0.16f * Px;
                L = Math.Max(Num.L, Den.L) + 0.3f * Px;
                A = eixo + esp / 2 + gap + Num.A + Num.D;
                D = Den.A + Den.D + gap + esp / 2 - eixo;
            }

            public override void Desenhar(Graphics g, float x, float b, Color cor)
            {
                float yb = b - eixo;
                using (var br = new SolidBrush(cor)) g.FillRectangle(br, x + 0.1f * Px, yb - esp / 2, L - 0.2f * Px, esp);
                Num.Desenhar(g, x + (L - Num.L) / 2, yb - esp / 2 - gap - Num.D, cor);
                Den.Desenhar(g, x + (L - Den.L) / 2, yb + esp / 2 + gap + Den.A, cor);
            }
        }

        sealed class Indices : No
        {
            public No Base, Sup, Sub;
            public float Px;

            public override void Medir(Graphics g)
            {
                Base.Medir(g);
                if (Sup != null) Sup.Medir(g);
                if (Sub != null) Sub.Medir(g);
                L = Base.L + Math.Max(Sup != null ? Sup.L : 0, Sub != null ? Sub.L : 0) + 0.05f * Px;
                A = Math.Max(Base.A, Sup != null ? Sup.A + SobeSup : 0);
                D = Math.Max(Base.D, Sub != null ? Sub.D + DesceSub : 0);
            }

            float SobeSup { get { return Math.Max(0.42f * Px, Base.A - 0.3f * Px); } }
            float DesceSub { get { return Math.Max(0.2f * Px, Base.D - 0.1f * Px); } }

            public override void Desenhar(Graphics g, float x, float b, Color cor)
            {
                Base.Desenhar(g, x, b, cor);
                if (Sup != null) Sup.Desenhar(g, x + Base.L + 0.03f * Px, b - SobeSup, cor);
                if (Sub != null) Sub.Desenhar(g, x + Base.L, b + DesceSub, cor);
            }
        }

        sealed class Raiz : No
        {
            public No Dentro;
            public float Px;

            public override void Medir(Graphics g)
            {
                Dentro.Medir(g);
                L = Dentro.L + 0.75f * Px;
                A = Dentro.A + 0.22f * Px;
                D = Dentro.D + 0.06f * Px;
            }

            public override void Desenhar(Graphics g, float x, float b, Color cor)
            {
                float topo = b - A, fundo = b + D, w = 0.6f * Px;
                using (var p = new Pen(cor, Math.Max(1f, 0.06f * Px)) { LineJoin = LineJoin.Round })
                    g.DrawLines(p, new[]
                    {
                        new PointF(x + 0.05f * Px, b - 0.25f * Px), new PointF(x + 0.2f * Px, b - 0.33f * Px),
                        new PointF(x + 0.38f * Px, fundo), new PointF(x + w, topo), new PointF(x + L, topo)
                    });
                Dentro.Desenhar(g, x + w + 0.12f * Px, b, cor);
            }
        }

        sealed class Delimitado : No
        {
            public char Esq, Dir;
            public No Dentro;
            public float Px;
            float w;

            public override void Medir(Graphics g)
            {
                Dentro.Medir(g);
                w = 0.38f * Px;
                L = Dentro.L + (Esq != '.' ? w : 0) + (Dir != '.' ? w : 0);
                A = Math.Max(Dentro.A, 0.75f * Px) + 0.1f * Px;
                D = Math.Max(Dentro.D, 0.25f * Px) + 0.1f * Px;
            }

            void Simbolo(Graphics g, char c, float x, float b, Color cor)
            {
                if (c == '.') return;
                float topo = b - A, fundo = b + D;
                using (var p = new Pen(cor, Math.Max(1f, 0.065f * Px)))
                {
                    if (c == '(')
                        g.DrawBezier(p, x + w * 0.8f, topo, x + w * 0.05f, topo + (fundo - topo) * 0.3f,
                                     x + w * 0.05f, topo + (fundo - topo) * 0.7f, x + w * 0.8f, fundo);
                    else if (c == ')')
                        g.DrawBezier(p, x + w * 0.2f, topo, x + w * 0.95f, topo + (fundo - topo) * 0.3f,
                                     x + w * 0.95f, topo + (fundo - topo) * 0.7f, x + w * 0.2f, fundo);
                    else if (c == '[')
                        g.DrawLines(p, new[] { new PointF(x + w * 0.75f, topo), new PointF(x + w * 0.3f, topo),
                                               new PointF(x + w * 0.3f, fundo), new PointF(x + w * 0.75f, fundo) });
                    else
                        g.DrawLines(p, new[] { new PointF(x + w * 0.25f, topo), new PointF(x + w * 0.7f, topo),
                                               new PointF(x + w * 0.7f, fundo), new PointF(x + w * 0.25f, fundo) });
                }
            }

            public override void Desenhar(Graphics g, float x, float b, Color cor)
            {
                var estado = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Simbolo(g, Esq, x, b, cor);
                float xi = x + (Esq != '.' ? w : 0);
                g.SmoothingMode = estado;
                Dentro.Desenhar(g, xi, b, cor);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Simbolo(g, Dir, xi + Dentro.L, b, cor);
                g.SmoothingMode = estado;
            }
        }

        // ------------------------------------------------------------------ leitura

        readonly string s;
        int i;
        readonly No raiz;

        static readonly Dictionary<string, string> Gregas = new Dictionary<string, string>
        {
            { "lambda", "λ" }, { "sigma", "σ" }, { "tau", "τ" }, { "Delta", "Δ" }, { "mu", "μ" }
        };

        Formula(string latex, float px)
        {
            s = latex;
            raiz = LerLinha(px, false, '\0');
        }

        static Font FonteTexto(float px, bool italico)
        {
            return Fontes.Criar(Fontes.Texto, px, italico ? FontStyle.Italic : FontStyle.Regular);
        }

        static Texto T(string s, float px, bool italico)
        {
            return new Texto { S = s, F = FonteTexto(px, italico), Px = px, Extra = italico ? 0.06f * px : 0 };
        }

        void Espacos() { while (i < s.Length && s[i] == ' ') i++; }

        string Comando()
        {
            int inicio = ++i;
            if (i < s.Length && !char.IsLetter(s[i])) { i++; return s.Substring(inicio, 1); }
            while (i < s.Length && char.IsLetter(s[i])) i++;
            return s.Substring(inicio, i - inicio);
        }

        No Grupo(float px, bool reto)
        {
            Espacos();
            if (i < s.Length && s[i] == '{')
            {
                i++;
                return LerLinha(px, reto, '}');
            }
            var l = new Linha();
            Atomo(l, px, reto);
            return l.Itens.Count == 1 ? l.Itens[0] : l;
        }

        Linha LerLinha(float px, bool reto, char fim)
        {
            var linha = new Linha();
            while (i < s.Length)
            {
                Espacos();
                if (i >= s.Length) break;
                char c = s[i];
                if (c == '}' && fim == '}') { i++; break; }
                if (c == '\\' && fim == 'R' && string.Compare(s, i, "\\right", 0, 6) == 0) break;
                if (c == '^' || c == '_')
                {
                    i++;
                    No arg = Grupo(px * 0.7f, reto);
                    No baseNo = linha.Itens.Count > 0 ? linha.Itens[linha.Itens.Count - 1] : new Espaco(0);
                    if (linha.Itens.Count > 0) linha.Itens.RemoveAt(linha.Itens.Count - 1);
                    var ind = baseNo as Indices ?? new Indices { Base = baseNo, Px = px };
                    if (c == '^') ind.Sup = arg; else ind.Sub = arg;
                    linha.Itens.Add(ind);
                    continue;
                }
                Atomo(linha, px, reto);
            }
            return linha;
        }

        void Atomo(Linha linha, float px, bool reto)
        {
            char c = s[i];
            if (c == '{')
            {
                i++;
                linha.Itens.Add(LerLinha(px, reto, '}'));
                return;
            }
            if (c == '\\')
            {
                string cmd = Comando();
                switch (cmd)
                {
                    case "frac":
                        linha.Itens.Add(new Fracao { Num = Grupo(px * 0.9f, reto), Den = Grupo(px * 0.9f, reto), Px = px });
                        return;
                    case "sqrt":
                        linha.Itens.Add(new Raiz { Dentro = Grupo(px, reto), Px = px });
                        return;
                    case "mathrm":
                        linha.Itens.Add(Grupo(px, true));
                        return;
                    case "left":
                    {
                        Espacos();
                        char esq = s[i++];
                        var dentro = LerLinha(px, reto, 'R');
                        i += 6; // \right
                        Espacos();
                        char dir = i < s.Length ? s[i++] : '.';
                        linha.Itens.Add(new Delimitado { Esq = esq, Dir = dir, Dentro = dentro, Px = px });
                        return;
                    }
                    case ",": linha.Itens.Add(new Espaco(0.17f * px)); return;
                    case ";": linha.Itens.Add(new Espaco(0.28f * px)); return;
                    case "quad": linha.Itens.Add(new Espaco(1f * px)); return;
                    case "qquad": linha.Itens.Add(new Espaco(2f * px)); return;
                    case "approx": linha.Itens.Add(Relacao("≈", px)); return;
                    case "sim": linha.Itens.Add(Relacao("∼", px)); return;
                    case "ln":
                    case "max":
                    case "exp":
                        linha.Itens.Add(T(cmd, px, false));
                        linha.Itens.Add(new Espaco(0.12f * px));
                        return;
                }
                string grega;
                if (Gregas.TryGetValue(cmd, out grega))
                {
                    linha.Itens.Add(T(grega, px, !reto && char.IsLower(grega[0])));
                    return;
                }
                linha.Itens.Add(T(cmd, px, false));
                return;
            }
            i++;
            if (char.IsDigit(c) || c == '.')
            {
                var sb = new StringBuilder().Append(c);
                while (i < s.Length && char.IsDigit(s[i])) sb.Append(s[i++]);
                linha.Itens.Add(T(sb.ToString(), px, false));
            }
            else if (char.IsLetter(c)) linha.Itens.Add(T(c.ToString(), px, !reto));
            else if (c == '=') linha.Itens.Add(Relacao("=", px));
            else if (c == '+' || c == '-')
            {
                var t = T(c == '-' ? "−" : "+", px, false);
                t.Operador = true;
                linha.Itens.Add(t);
            }
            else if (c == ',')
            {
                linha.Itens.Add(T(",", px, false));
                if (i < s.Length && s[i] != '}') linha.Itens.Add(new Espaco(0.17f * px));
            }
            else linha.Itens.Add(T(c.ToString(), px, false));
        }

        static Texto Relacao(string s, float px)
        {
            var t = new Texto { S = s, F = s == "=" ? FonteTexto(px, false) : Fontes.Criar(Fontes.Matematica, px, FontStyle.Regular), Px = px };
            t.Relacao = true;
            return t;
        }

        // ------------------------------------------------------------------ uso

        static readonly Dictionary<string, Formula> cache = new Dictionary<string, Formula>();

        public static Formula Obter(string latex, float px)
        {
            string chave = latex + "|" + px;
            Formula f;
            if (!cache.TryGetValue(chave, out f))
            {
                f = new Formula(latex, px);
                cache[chave] = f;
            }
            return f;
        }

        bool medida;

        public SizeF Tamanho(Graphics g)
        {
            if (!medida) { raiz.Medir(g); medida = true; }
            return new SizeF(raiz.L, raiz.A + raiz.D);
        }

        /// <summary>Desenha com o canto superior esquerdo da caixa em (x, y).</summary>
        public void Desenhar(Graphics g, float x, float y, Color cor)
        {
            Tamanho(g);
            raiz.Desenhar(g, x, y + raiz.A, cor);
        }
    }
}
