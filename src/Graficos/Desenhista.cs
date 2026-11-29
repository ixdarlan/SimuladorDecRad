using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace DecRad.Graficos
{
    /// <summary>
    /// Desenha uma <see cref="Figura"/> numa <see cref="ITela"/>: grade de papel milimetrado (ou monolog),
    /// eixos com números no padrão brasileiro, séries, linhas de construção e legenda.
    /// </summary>
    public static class Desenhista
    {
        const float TamTick = 8.5f, TamRotulo = 9.5f, TamLegenda = 8.5f;
        const float CompTick = 4f, PadTick = 3.5f, PadRotulo = 6f, PadFig = 7f;

        sealed class Escala
        {
            public List<double> Maiores = new List<double>();   // visíveis
            public List<string> Rotulos = new List<string>();
            public List<double> Menores = new List<double>();
            public string Deslocamento;                           // "× 10ⁿ" ou null
        }

        public static void Desenhar(Figura fig, ITela t, float largura, float altura, Paleta p)
        {
            t.Fundo(p["papel"], largura, altura);
            if (fig == null || fig.Eixos.Count == 0) return;
            float k = t.K;
            var escalas = new List<Escala[]>();
            foreach (var ax in fig.Eixos)
            {
                Limites(ax);
                escalas.Add(new[] { Ticks(ax.X0, ax.X1, ax.LogX), Ticks(ax.Y0, ax.Y1, ax.LogY) });
            }
            var et = new EstiloTexto(TamTick);
            var er = new EstiloTexto(TamRotulo);
            float hTick = t.Medir("0", et).Height;
            float hRot = t.Medir("Ag", er).Height;

            float maxYW = 0;
            bool rotuloY = false;
            for (int i = 0; i < fig.Eixos.Count; i++)
            {
                foreach (string r in escalas[i][1].Rotulos) maxYW = Math.Max(maxYW, t.Medir(r, et).Width);
                if (!string.IsNullOrEmpty(fig.Eixos[i].RotuloY)) rotuloY = true;
            }
            var ultimo = fig.Eixos[fig.Eixos.Count - 1];
            var escUltimoX = escalas[escalas.Count - 1][0];
            float esquerda = PadFig * k + (rotuloY ? hRot + PadRotulo * k : 0) + maxYW + (PadTick + CompTick) * k;
            float baixo = PadFig * k + (CompTick + PadTick) * k + hTick +
                          (!string.IsNullOrEmpty(ultimo.RotuloX) ? PadRotulo * k + hRot : 0);
            float topo = PadFig * k + (escalas[0][1].Deslocamento != null ? hTick + 4 * k : hTick / 2);
            float direita = PadFig * k;
            if (escUltimoX.Rotulos.Count > 0)
                direita = Math.Max(direita, t.Medir(escUltimoX.Rotulos[escUltimoX.Rotulos.Count - 1], et).Width / 2 + 2 * k);

            float w = largura - esquerda - direita;
            float h = altura - topo - baixo;
            if (w < 30 || h < 30) return;
            int n = fig.Eixos.Count;
            float somaPesos = fig.Eixos.Sum(e => e.Peso);
            float unidade = h / (somaPesos + (n - 1) * fig.EspacoVertical * somaPesos / n);
            float y = topo;
            foreach (var ax in fig.Eixos)
            {
                float ha = ax.Peso * unidade;
                ax.Area = new RectangleF(esquerda, y, w, ha);
                y += ha + fig.EspacoVertical * unidade * somaPesos / n;
            }
            for (int i = 0; i < n; i++) DesenharEixo(fig.Eixos[i], escalas[i][0], escalas[i][1], t, p, hTick, hRot);
        }

        // ------------------------------------------------------------------ limites e marcas

        static bool Valido(double v, bool log)
        {
            return !double.IsNaN(v) && !double.IsInfinity(v) && (!log || v > 0);
        }

        static void Juntar(List<double> destino, double[] v, bool log)
        {
            if (v == null) return;
            foreach (double x in v) if (Valido(x, log)) destino.Add(x);
        }

        static void Limites(Eixo ax)
        {
            var xs = new List<double>();
            var ys = new List<double>();
            bool barras = false;
            foreach (var s in ax.Series)
            {
                switch (s.Tipo)
                {
                    case TipoSerie.Linha:
                        Juntar(xs, s.X, ax.LogX); Juntar(ys, s.Y, ax.LogY); break;
                    case TipoSerie.Faixa:
                        Juntar(xs, s.X, ax.LogX); Juntar(ys, s.Y, ax.LogY); Juntar(ys, s.Y2, ax.LogY); break;
                    case TipoSerie.Barras:
                        barras = true;
                        Juntar(xs, s.X, ax.LogX); Juntar(ys, s.Y, ax.LogY);
                        if (!ax.LogY) ys.Add(0);
                        break;
                    case TipoSerie.Segmentos:
                        Juntar(xs, s.X, ax.LogX); Juntar(ys, s.Y, ax.LogY); Juntar(ys, s.Y2, ax.LogY); break;
                    case TipoSerie.VLinha:
                        if (Valido(s.Valor, ax.LogX)) xs.Add(s.Valor); break;
                    case TipoSerie.HLinha:
                        if (Valido(s.Valor, ax.LogY)) ys.Add(s.Valor); break;
                }
            }
            foreach (var c in ax.Construcoes)
            {
                if (Valido(c.X, ax.LogX)) xs.Add(c.X);
                if (Valido(c.Y, ax.LogY)) ys.Add(c.Y);
            }
            double x0, x1, y0, y1;
            Auto(xs, ax.LogX, false, out x0, out x1);
            Auto(ys, ax.LogY, barras, out y0, out y1);
            ax.X0 = ax.XMin ?? x0;
            ax.X1 = ax.XMax ?? x1;
            ax.Y0 = ax.YMin ?? y0;
            ax.Y1 = ax.YMax ?? y1;
            Corrigir(ref ax.X0, ref ax.X1, ax.LogX);
            Corrigir(ref ax.Y0, ref ax.Y1, ax.LogY);
        }

        static void Auto(List<double> v, bool log, bool fixarZero, out double lo, out double hi)
        {
            if (v.Count == 0)
            {
                lo = log ? 1 : 0;
                hi = log ? 10 : 1;
                return;
            }
            lo = v.Min();
            hi = v.Max();
            if (log)
            {
                double a = Math.Log10(lo), b = Math.Log10(hi);
                if (a == b) { a -= 0.5; b += 0.5; }
                double m = 0.05 * (b - a);
                lo = Math.Pow(10, a - m);
                hi = Math.Pow(10, b + m);
                return;
            }
            if (lo == hi)
            {
                double d = lo == 0 ? 0.5 : Math.Abs(lo) * 0.05;
                lo -= d;
                hi += d;
                return;
            }
            double margem = 0.05 * (hi - lo);
            bool zeroEmBaixo = fixarZero && lo == 0;
            lo = zeroEmBaixo ? 0 : lo - margem;
            hi += margem;
        }

        static void Corrigir(ref double lo, ref double hi, bool log)
        {
            if (log)
            {
                if (!(lo > 0)) lo = hi > 0 ? hi / 1000 : 1;
                if (!(hi > lo)) hi = lo * 10;
                return;
            }
            if (double.IsNaN(lo) || double.IsInfinity(lo)) lo = 0;
            if (double.IsNaN(hi) || double.IsInfinity(hi) || !(hi > lo)) hi = lo + (lo == 0 ? 1 : Math.Abs(lo) * 0.1);
        }

        static Escala Ticks(double lo, double hi, bool log)
        {
            return log ? TicksLog(lo, hi) : TicksLineares(lo, hi);
        }

        static readonly double[] Escada = { 0.1, 0.2, 0.25, 0.5, 1, 2, 2.5, 5, 10, 20 };

        /// <summary>Mesma regra do MaxNLocator(nbins=8, steps=[1, 2, 2,5, 5, 10]) do Matplotlib.</summary>
        static List<double> Maiores(double vmin, double vmax)
        {
            double dv = vmax - vmin;
            double meio = (vmax + vmin) / 2;
            double deslocamento = 0;
            if (Math.Abs(meio) / dv >= 100)
                deslocamento = Math.Sign(meio) * Math.Pow(10, Math.Floor(Math.Log10(Math.Abs(meio))));
            double bruto = dv / 8;
            double escala = Math.Pow(10, Math.Floor(Math.Log10(bruto)));
            double v0 = vmin - deslocamento, v1 = vmax - deslocamento;
            var ticks = new List<double>();
            foreach (double s in Escada)
            {
                double passo = s * escala;
                if (passo < bruto * (1 - 1e-10)) continue;
                double melhor = Math.Floor(v0 / passo) * passo;
                double baixo = Le(v0 - melhor, passo), alto = Ge(v1 - melhor, passo);
                ticks.Clear();
                int dentro = 0;
                for (double i = baixo; i <= alto; i++)
                {
                    double v = i * passo + melhor + deslocamento;
                    if (Math.Abs(v) < passo * 1e-9) v = 0;
                    ticks.Add(v);
                    if (v >= vmin - dv * 1e-9 && v <= vmax + dv * 1e-9) dentro++;
                }
                if (dentro >= 2) break;
            }
            return ticks;
        }

        static double Le(double x, double passo)
        {
            double d = Math.Floor(x / passo), m = x - d * passo;
            return Math.Abs(m / passo - 1) < 1e-10 ? d + 1 : d;
        }

        static double Ge(double x, double passo)
        {
            double d = Math.Floor(x / passo), m = x - d * passo;
            return Math.Abs(m / passo) < 1e-10 ? d : d + 1;
        }

        static Escala TicksLineares(double lo, double hi)
        {
            var e = new Escala();
            List<double> todos = Maiores(lo, hi);
            double tol = (hi - lo) * 1e-9;
            // formatação: vírgula decimal, ponto de milhar e multiplicador "× 10ⁿ" (FormatadorBR)
            int expoente = 0, casas = 0;
            var naoNulos = todos.Where(v => v != 0).Select(Math.Abs).ToList();
            if (naoNulos.Count > 0)
            {
                int ordem = (int)Math.Floor(Math.Log10(naoNulos.Max()));
                expoente = (ordem >= 6 || ordem <= -4) ? ordem : 0;
                double esc = Math.Pow(10, expoente);
                for (casas = 0; casas < 8; casas++)
                {
                    int c = casas;
                    if (todos.All(v => Math.Abs(Math.Round(v / esc, Math.Min(15, c)) - v / esc) <= 1e-9 * Math.Max(1.0, Math.Abs(v / esc))))
                        break;
                }
            }
            double fator = Math.Pow(10, expoente);
            foreach (double v in todos)
            {
                if (v < lo - tol || v > hi + tol) continue;
                double esc = v / fator;
                if (Math.Abs(esc) < 1e-12) esc = 0;
                e.Maiores.Add(v);
                e.Rotulos.Add(Fmt.Num(esc, casas));
            }
            if (expoente != 0) e.Deslocamento = "× 10" + Fmt.Sobrescrito(expoente);
            if (todos.Count >= 2)
            {
                double passoMenor = (todos[1] - todos[0]) / 5;
                double inicio = Math.Ceiling((lo - tol) / passoMenor) * passoMenor;
                for (double v = inicio; v <= hi + tol; v += passoMenor)
                {
                    double proximo = todos.Min(m => Math.Abs(m - v));
                    if (proximo > passoMenor * 1e-6) e.Menores.Add(v);
                    if (e.Menores.Count > 2000) break;
                }
            }
            return e;
        }

        static Escala TicksLog(double lo, double hi)
        {
            var e = new Escala();
            int a = (int)Math.Floor(Math.Log10(lo) + 1e-9), b = (int)Math.Ceiling(Math.Log10(hi) - 1e-9);
            int decadas = Math.Max(1, b - a);
            int salto = Math.Max(1, (int)Math.Ceiling(decadas / 11.0));
            var maiores = new List<double>();
            for (int d = a; d <= b; d++)
            {
                double v = Math.Pow(10, d);
                if (v >= lo * (1 - 1e-9) && v <= hi * (1 + 1e-9) && d % salto == 0) maiores.Add(v);
            }
            var menores = new List<double>();
            if (decadas <= 10)
            {
                for (int d = a - 1; d <= b; d++)
                    for (int m = 2; m <= 9; m++)
                    {
                        double v = m * Math.Pow(10, d);
                        if (v >= lo && v <= hi) menores.Add(v);
                    }
            }
            if (maiores.Count >= 2)
            {
                foreach (double v in maiores)
                {
                    e.Maiores.Add(v);
                    e.Rotulos.Add("10" + Fmt.Sobrescrito((long)Math.Round(Math.Log10(v))));
                }
                e.Menores = menores;
            }
            else
            {
                // menos de duas décadas visíveis: os números intermediários também recebem rótulo
                var todos = maiores.Concat(menores).OrderBy(v => v).ToList();
                foreach (double v in todos)
                {
                    e.Maiores.Add(v);
                    bool potencia = maiores.Contains(v);
                    e.Rotulos.Add(potencia ? "10" + Fmt.Sobrescrito((long)Math.Round(Math.Log10(v))) : Fmt.Auto(v, 1));
                }
            }
            return e;
        }

        // ------------------------------------------------------------------ desenho de um eixo

        static void DesenharEixo(Eixo ax, Escala ex, Escala ey, ITela t, Paleta p, float hTick, float hRot)
        {
            float k = t.K;
            RectangleF a = ax.Area;
            var et = new EstiloTexto(TamTick);
            var er = new EstiloTexto(TamRotulo);
            t.Recortar(a);
            // grade de papel milimetrado
            foreach (double v in ex.Menores) Vertical(t, ax, v, p["grade_menor"], 0.45f);
            foreach (double v in ey.Menores) Horizontal(t, ax, v, p["grade_menor"], 0.45f);
            foreach (double v in ex.Maiores) Vertical(t, ax, v, p["grade_maior"], 0.8f);
            foreach (double v in ey.Maiores) Horizontal(t, ax, v, p["grade_maior"], 0.8f);

            foreach (var s in ax.Series.OrderBy(s => s.Z)) DesenharSerie(ax, s, t, p);
            foreach (var c in ax.Construcoes) ConstrucaoLinhas(ax, c, t);
            t.SemRecorte();
            foreach (var c in ax.Construcoes) ConstrucaoTexto(ax, c, t, p);

            // eixos (só o esquerdo e o de baixo), marcas e números
            t.Polilinha(new[] { new PointF(a.Left, a.Top), new PointF(a.Left, a.Bottom), new PointF(a.Right, a.Bottom) },
                        p["tinta"], 1.0f, null, 1f);
            for (int i = 0; i < ex.Maiores.Count; i++)
            {
                float px = ax.PxX(ex.Maiores[i]);
                t.Polilinha(new[] { new PointF(px, a.Bottom), new PointF(px, a.Bottom + CompTick * k) }, p["tinta"], 0.8f, null, 1f);
                if (!ax.OcultarRotulosX)
                    t.Texto(ex.Rotulos[i], px, a.Bottom + (CompTick + PadTick) * k, et, p["tinta"], Alinh.Centro, Alinh.Inicio, false);
            }
            for (int i = 0; i < ey.Maiores.Count; i++)
            {
                float py = ax.PxY(ey.Maiores[i]);
                t.Polilinha(new[] { new PointF(a.Left - CompTick * k, py), new PointF(a.Left, py) }, p["tinta"], 0.8f, null, 1f);
                t.Texto(ey.Rotulos[i], a.Left - (CompTick + PadTick) * k, py, et, p["tinta"], Alinh.Fim, Alinh.Centro, false);
            }
            if (ey.Deslocamento != null)
                t.Texto(ey.Deslocamento, a.Left, a.Top - 3 * k, et, p["tinta2"], Alinh.Inicio, Alinh.Fim, false);
            float yRotuloX = a.Bottom + (CompTick + PadTick) * k + hTick + PadRotulo * k;
            if (ex.Deslocamento != null && !ax.OcultarRotulosX)
                t.Texto(ex.Deslocamento, a.Right, yRotuloX, et, p["tinta2"], Alinh.Fim, Alinh.Inicio, false);
            if (!string.IsNullOrEmpty(ax.RotuloX) && !ax.OcultarRotulosX)
                t.Texto(ax.RotuloX, a.Left + a.Width / 2, yRotuloX, er, p["tinta"], Alinh.Centro, Alinh.Inicio, false);
            if (!string.IsNullOrEmpty(ax.RotuloY))
                t.Texto(ax.RotuloY, PadFig * k, a.Top + a.Height / 2, er, p["tinta"], Alinh.Centro, Alinh.Inicio, true);

            foreach (var tx in ax.Textos) DesenharTexto(ax, tx, t, p);
            DesenharLegenda(ax, t, p);
            if (!string.IsNullOrEmpty(ax.Mensagem))
                t.Texto(ax.Mensagem, a.Left + a.Width / 2, a.Top + a.Height / 2, new EstiloTexto(10), p["tinta2"],
                        Alinh.Centro, Alinh.Centro, false);
        }

        static void Vertical(ITela t, Eixo ax, double v, Color cor, float largura)
        {
            float px = ax.PxX(v);
            t.Polilinha(new[] { new PointF(px, ax.Area.Top), new PointF(px, ax.Area.Bottom) }, cor, largura, null, 1f);
        }

        static void Horizontal(ITela t, Eixo ax, double v, Color cor, float largura)
        {
            float py = ax.PxY(v);
            t.Polilinha(new[] { new PointF(ax.Area.Left, py), new PointF(ax.Area.Right, py) }, cor, largura, null, 1f);
        }

        // ------------------------------------------------------------------ séries

        static bool Ok(Eixo ax, double x, double y)
        {
            return Valido(x, ax.LogX) && Valido(y, ax.LogY);
        }

        static void DesenharSerie(Eixo ax, Serie s, ITela t, Paleta p)
        {
            RectangleF a = ax.Area;
            float k = t.K;
            switch (s.Tipo)
            {
                case TipoSerie.Linha:
                {
                    var trechos = new List<List<double[]>>();
                    List<double[]> atual = null;
                    int n = Math.Min(s.X.Length, s.Y.Length);
                    for (int i = 0; i < n; i++)
                    {
                        if (!Ok(ax, s.X[i], s.Y[i])) { atual = null; continue; }
                        if (atual == null) { atual = new List<double[]>(); trechos.Add(atual); }
                        atual.Add(new[] { ax.PxXd(s.X[i]), ax.PxYd(s.Y[i]) });
                    }
                    if (!s.SemLinha)
                    {
                        var limite = RectangleF.Inflate(a, 4 * k, 4 * k);
                        foreach (var trecho in trechos)
                            foreach (var poli in Recortar(trecho, limite))
                                t.Polilinha(Reduzir(poli), s.Cor, s.Largura, s.Traco, s.Alfa);
                    }
                    if (s.Marcador != '\0')
                    {
                        float folga = s.TamMarcador * k;
                        foreach (var trecho in trechos)
                            foreach (var q in trecho)
                                if (q[0] >= a.Left - folga && q[0] <= a.Right + folga && q[1] >= a.Top - folga && q[1] <= a.Bottom + folga)
                                    Marcador(t, s.Marcador, new PointF((float)q[0], (float)q[1]), s.TamMarcador, s.Cor, s.Alfa);
                    }
                    break;
                }
                case TipoSerie.Faixa:
                {
                    var atual = new List<PointF>();
                    var volta = new List<PointF>();
                    Action fechar = () =>
                    {
                        if (atual.Count >= 2)
                        {
                            volta.Reverse();
                            t.Poligono(atual.Concat(volta).ToArray(), s.Cor, s.Alfa);
                        }
                        atual.Clear();
                        volta.Clear();
                    };
                    for (int i = 0; i < s.X.Length; i++)
                    {
                        double y1 = s.Y[i], y2 = s.Y2[i];
                        if (ax.LogY)
                        {
                            if (!(y1 > 0)) y1 = ax.Y0;
                            if (!(y2 > 0)) y2 = ax.Y0;
                        }
                        if (!Ok(ax, s.X[i], y1) || !Ok(ax, s.X[i], y2)) { fechar(); continue; }
                        float px = Limitar(ax.PxXd(s.X[i]));
                        atual.Add(new PointF(px, Limitar(ax.PxYd(y1))));
                        volta.Add(new PointF(px, Limitar(ax.PxYd(y2))));
                    }
                    fechar();
                    break;
                }
                case TipoSerie.Barras:
                {
                    for (int i = 0; i < s.Y.Length; i++)
                    {
                        if (!(s.Y[i] > 0)) continue;
                        float x0 = ax.PxX(s.X[i]), x1 = ax.PxX(s.X[i + 1]);
                        float y0 = Limitar(ax.PxYd(ax.LogY ? ax.Y0 : 0)), y1 = Limitar(ax.PxYd(s.Y[i]));
                        var r = new RectangleF(Math.Min(x0, x1), Math.Min(y0, y1), Math.Abs(x1 - x0), Math.Abs(y1 - y0));
                        t.Retangulo(r, s.Cor, s.Alfa, s.CorBorda, s.LarguraBorda, s.AlfaBorda);
                    }
                    break;
                }
                case TipoSerie.Segmentos:
                {
                    for (int i = 0; i < s.X.Length; i++)
                    {
                        if (!Ok(ax, s.X[i], s.Y2[i])) continue;
                        double baixo = ax.LogY && !(s.Y[i] > 0) ? ax.Y0 : s.Y[i];
                        float px = ax.PxX(s.X[i]);
                        t.Polilinha(new[] { new PointF(px, Limitar(ax.PxYd(baixo))), new PointF(px, Limitar(ax.PxYd(s.Y2[i]))) },
                                    s.Cor, s.Largura, s.Traco, s.Alfa);
                    }
                    break;
                }
                case TipoSerie.VLinha:
                    if (Valido(s.Valor, ax.LogX))
                    {
                        float px = Limitar(ax.PxXd(s.Valor));
                        t.Polilinha(new[] { new PointF(px, a.Top), new PointF(px, a.Bottom) }, s.Cor, s.Largura, s.Traco, s.Alfa);
                    }
                    break;
                case TipoSerie.HLinha:
                    if (Valido(s.Valor, ax.LogY))
                    {
                        float py = Limitar(ax.PxYd(s.Valor));
                        t.Polilinha(new[] { new PointF(a.Left, py), new PointF(a.Right, py) }, s.Cor, s.Largura, s.Traco, s.Alfa);
                    }
                    break;
            }
        }

        static float Limitar(double v)
        {
            if (double.IsNaN(v)) return 0;
            return (float)Math.Max(-1e5, Math.Min(1e5, v));
        }

        /// <summary>Recorte de Liang–Barsky de uma polilinha num retângulo; devolve os trechos visíveis.</summary>
        static List<List<PointF>> Recortar(List<double[]> pts, RectangleF r)
        {
            var saida = new List<List<PointF>>();
            List<PointF> atual = null;
            if (pts.Count == 1)
            {
                var q = pts[0];
                if (r.Contains((float)q[0], (float)q[1])) saida.Add(new List<PointF> { new PointF((float)q[0], (float)q[1]) });
                return saida;
            }
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                double x0 = pts[i][0], y0 = pts[i][1], x1 = pts[i + 1][0], y1 = pts[i + 1][1];
                double t0 = 0, t1 = 1, dx = x1 - x0, dy = y1 - y0;
                if (!Clip(-dx, x0 - r.Left, ref t0, ref t1) || !Clip(dx, r.Right - x0, ref t0, ref t1) ||
                    !Clip(-dy, y0 - r.Top, ref t0, ref t1) || !Clip(dy, r.Bottom - y0, ref t0, ref t1))
                {
                    atual = null;
                    continue;
                }
                var a = new PointF((float)(x0 + t0 * dx), (float)(y0 + t0 * dy));
                var b = new PointF((float)(x0 + t1 * dx), (float)(y0 + t1 * dy));
                if (atual == null || t0 > 0)
                {
                    atual = new List<PointF> { a };
                    saida.Add(atual);
                }
                atual.Add(b);
                if (t1 < 1) atual = null;
            }
            return saida;
        }

        static bool Clip(double p, double q, ref double t0, ref double t1)
        {
            if (p == 0) return q >= 0;
            double r = q / p;
            if (p < 0)
            {
                if (r > t1) return false;
                if (r > t0) t0 = r;
            }
            else
            {
                if (r < t0) return false;
                if (r < t1) t1 = r;
            }
            return true;
        }

        /// <summary>Com muitos pontos por pixel, guarda só o primeiro, o menor, o maior e o último de cada coluna.</summary>
        static PointF[] Reduzir(List<PointF> pts)
        {
            if (pts.Count < 2000) return pts.ToArray();
            var saida = new List<PointF>(4000);
            int i = 0;
            while (i < pts.Count)
            {
                int coluna = (int)Math.Floor(pts[i].X);
                int j = i;
                int iMin = i, iMax = i;
                while (j < pts.Count && (int)Math.Floor(pts[j].X) == coluna)
                {
                    if (pts[j].Y < pts[iMin].Y) iMin = j;
                    if (pts[j].Y > pts[iMax].Y) iMax = j;
                    j++;
                }
                saida.Add(pts[i]);
                if (iMin < iMax) { saida.Add(pts[iMin]); saida.Add(pts[iMax]); }
                else if (iMax < iMin) { saida.Add(pts[iMax]); saida.Add(pts[iMin]); }
                if (j - 1 > i) saida.Add(pts[j - 1]);
                i = j;
            }
            return saida.ToArray();
        }

        public static void Marcador(ITela t, char tipo, PointF c, float tamPt, Color cor, float alfa)
        {
            float k = t.K;
            float r = (tamPt / 2 + 0.5f) * k;
            switch (tipo)
            {
                case 's':
                {
                    float l = r * 0.9f;
                    t.Poligono(new[] { new PointF(c.X - l, c.Y - l), new PointF(c.X + l, c.Y - l),
                                       new PointF(c.X + l, c.Y + l), new PointF(c.X - l, c.Y + l) }, cor, alfa);
                    break;
                }
                case '^':
                {
                    float l = r * 1.2f;
                    t.Poligono(new[] { new PointF(c.X, c.Y - l), new PointF(c.X + l * 0.866f, c.Y + l * 0.5f),
                                       new PointF(c.X - l * 0.866f, c.Y + l * 0.5f) }, cor, alfa);
                    break;
                }
                default:
                    t.Circulo(c, r, cor, null, 0, alfa);
                    break;
            }
        }

        // ------------------------------------------------------------------ construção, textos e legenda

        static void ConstrucaoLinhas(Eixo ax, Construcao c, ITela t)
        {
            if (!Ok(ax, c.X, c.Y)) return;
            float px = ax.PxX(c.X), py = ax.PxY(c.Y);
            var traco = new[] { 2.5f, 2.5f };
            t.Polilinha(new[] { new PointF(px, ax.Area.Bottom), new PointF(px, py) }, c.Cor, 0.9f, traco, 1f);
            t.Polilinha(new[] { new PointF(ax.Area.Left, py), new PointF(px, py) }, c.Cor, 0.9f, traco, 1f);
        }

        static void ConstrucaoTexto(Eixo ax, Construcao c, ITela t, Paleta p)
        {
            if (!Ok(ax, c.X, c.Y)) return;
            float k = t.K;
            float px = ax.PxX(c.X), py = ax.PxY(c.Y);
            if (!RectangleF.Inflate(ax.Area, 1, 1).Contains(px, py)) return;
            t.Circulo(new PointF(px, py), 2.5f * k, p["papel"], c.Cor, 1.3f, 1f);
            var e = new EstiloTexto(8.5f);
            SizeF s = t.Medir(c.Texto, e);
            float tx = px + 9 * k, ty = py - 5 * k;
            if (tx + s.Width > ax.Area.Right + 30 * k) tx = px - 9 * k - s.Width;
            float pad = 0.25f * 8.5f * k;
            t.Retangulo(new RectangleF(tx - pad, ty - s.Height - pad, s.Width + 2 * pad, s.Height + 2 * pad), p["papel"], 0.85f, null, 0, 1f);
            t.Texto(c.Texto, tx, ty, e, c.Cor, Alinh.Inicio, Alinh.Fim, false);
        }

        static void DesenharTexto(Eixo ax, TextoEixo tx, ITela t, Paleta p)
        {
            float k = t.K;
            var e = new EstiloTexto(tx.Pt);
            string[] linhas = tx.Texto.Split('\n');
            float hl = t.Medir("Ag", e).Height;
            float passo = tx.Pt * k * tx.Entrelinha;
            float altura = hl + (linhas.Length - 1) * passo;
            float largura = linhas.Max(l => t.Medir(l, e).Width);
            float x = (float)(ax.Area.Left + tx.X * ax.Area.Width);
            float y = (float)(ax.Area.Bottom - tx.Y * ax.Area.Height);
            float esq = tx.H == Alinh.Inicio ? x : tx.H == Alinh.Centro ? x - largura / 2 : x - largura;
            float topo = tx.V == Alinh.Inicio ? y : tx.V == Alinh.Centro ? y - altura / 2 : y - altura;
            if (tx.Caixa)
            {
                float pad = 0.5f * tx.Pt * k;
                if (tx.H == Alinh.Fim) esq -= pad;
                if (tx.V == Alinh.Inicio) topo += pad;
                t.Retangulo(new RectangleF(esq - pad, topo - pad, largura + 2 * pad, altura + 2 * pad), p["papel"], 1f, p["linha"], 0.8f, 1f);
            }
            for (int i = 0; i < linhas.Length; i++)
            {
                float lx = tx.H == Alinh.Inicio ? esq : tx.H == Alinh.Centro ? esq + largura / 2 : esq + largura;
                t.Texto(linhas[i], lx, topo + i * passo, e, tx.Cor ?? p["tinta"], tx.H, Alinh.Inicio, false);
            }
        }

        static List<ItemLegenda> ItensLegenda(Eixo ax)
        {
            if (ax.LegendaManual != null) return ax.LegendaManual;
            var itens = new List<ItemLegenda>();
            foreach (var s in ax.Series)
            {
                if (string.IsNullOrEmpty(s.Rotulo)) continue;
                var it = new ItemLegenda { Rotulo = s.Rotulo, Cor = s.Cor, Largura = s.Largura, Traco = s.Traco, Alfa = s.Alfa };
                switch (s.Tipo)
                {
                    case TipoSerie.Linha:
                        it.Linha = !s.SemLinha;
                        it.Marcador = s.Marcador;
                        it.TamMarcador = s.TamMarcador;
                        break;
                    case TipoSerie.Faixa:
                        it.Linha = false; it.Patch = true;
                        break;
                    case TipoSerie.Barras:
                        it.Linha = false; it.Patch = true; it.CorBorda = s.CorBorda; it.AlfaBorda = s.AlfaBorda;
                        break;
                }
                itens.Add(it);
            }
            return itens;
        }

        static void DesenharLegenda(Eixo ax, ITela t, Paleta p)
        {
            if (string.IsNullOrEmpty(ax.PosLegenda)) return;
            var itens = ItensLegenda(ax);
            if (itens.Count == 0) return;
            float k = t.K, fs = TamLegenda * k;
            var e = new EstiloTexto(TamLegenda);
            float hl = 2.0f * fs, htp = 0.8f * fs, bp = 0.6f * fs, ls = 0.5f * fs, cs = ax.EspacoColunas * fs, bap = 0.5f * fs;
            float hLinha = t.Medir("Ag", e).Height;
            int ncol = Math.Max(1, Math.Min(ax.ColunasLegenda, itens.Count));
            var colunas = new List<List<ItemLegenda>>();
            int baseN = itens.Count / ncol, extra = itens.Count % ncol, idx = 0;
            for (int c = 0; c < ncol; c++)
            {
                int qtd = baseN + (c < extra ? 1 : 0);
                colunas.Add(itens.GetRange(idx, qtd));
                idx += qtd;
            }
            var larguras = colunas.Select(col => hl + htp + col.Max(it => t.Medir(it.Rotulo, e).Width)).ToList();
            int linhas = colunas.Max(col => col.Count);
            float w = 2 * bp + larguras.Sum() + (ncol - 1) * cs;
            float h = 2 * bp + linhas * hLinha + (linhas - 1) * ls;
            RectangleF a = ax.Area;
            float x, y;
            string pos = ax.PosLegenda;
            if (pos.EndsWith("right")) x = a.Right - bap - w;
            else if (pos.EndsWith("left")) x = a.Left + bap;
            else x = a.Left + (a.Width - w) / 2;
            y = pos.StartsWith("lower") ? a.Bottom - bap - h : a.Top + bap;
            t.Retangulo(new RectangleF(x, y, w, h), p["papel"], 0.94f, p["linha"], 0.8f, 1f);
            float cx = x + bp;
            for (int c = 0; c < ncol; c++)
            {
                for (int r = 0; r < colunas[c].Count; r++)
                {
                    var it = colunas[c][r];
                    float yc = y + bp + r * (hLinha + ls) + hLinha / 2;
                    if (it.Patch)
                        t.Retangulo(new RectangleF(cx, yc - 0.35f * fs, hl, 0.7f * fs), it.Cor, it.Alfa, it.CorBorda, it.CorBorda.HasValue ? 0.7f : 0, it.AlfaBorda);
                    if (it.Linha)
                        t.Polilinha(new[] { new PointF(cx, yc), new PointF(cx + hl, yc) }, it.Cor, it.Largura, it.Traco, it.Alfa);
                    if (it.Marcador != '\0')
                        Marcador(t, it.Marcador, new PointF(cx + hl / 2, yc), it.TamMarcador, it.Cor, it.Alfa);
                    t.Texto(it.Rotulo, cx + hl + htp, yc, e, p["tinta"], Alinh.Inicio, Alinh.Centro, false);
                }
                cx += larguras[c] + cs;
            }
        }
    }
}
