using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace DecRad.Graficos
{
    public enum TipoSerie { Linha, Faixa, Barras, Segmentos, VLinha, HLinha }

    /// <summary>Um elemento desenhado nos eixos (linha, pontos, faixa, histograma...).</summary>
    public sealed class Serie
    {
        public TipoSerie Tipo;
        public double[] X, Y, Y2;
        public double Valor;
        public Color Cor;
        public float Largura = 1.6f;
        public float[] Traco;
        public char Marcador;          // 'o', 's', '^' ou '\0'
        public float TamMarcador = 3.6f;
        public bool SemLinha;
        public float Alfa = 1f;
        public string Rotulo;
        public int Z = 2;
        public Color? CorBorda;
        public float AlfaBorda = 1f;
        public float LarguraBorda = 0.7f;
    }

    /// <summary>Texto posicionado em frações dos eixos (0 a 1), como transAxes no Matplotlib.</summary>
    public sealed class TextoEixo
    {
        public double X, Y;
        public string Texto;
        public Alinh H = Alinh.Inicio, V = Alinh.Fim;
        public float Pt = 8.5f;
        public Color? Cor;
        public bool Caixa;
        public float Entrelinha = 1.5f;
    }

    /// <summary>Linhas de construção até os eixos, como num gráfico traçado à mão.</summary>
    public sealed class Construcao
    {
        public double X, Y;
        public string Texto;
        public Color Cor;
    }

    public sealed class ItemLegenda
    {
        public string Rotulo;
        public Color Cor;
        public float Largura = 1.6f;
        public float[] Traco;
        public char Marcador;
        public float TamMarcador = 3.6f;
        public bool Linha = true;
        public bool Patch;
        public float Alfa = 1f;
        public Color? CorBorda;
        public float AlfaBorda = 1f;
    }

    /// <summary>Um par de eixos: limites, escalas, séries, textos e legenda.</summary>
    public sealed class Eixo
    {
        public bool LogX, LogY;
        public double? XMin, XMax, YMin, YMax;
        public string RotuloX, RotuloY;
        public readonly List<Serie> Series = new List<Serie>();
        public readonly List<TextoEixo> Textos = new List<TextoEixo>();
        public readonly List<Construcao> Construcoes = new List<Construcao>();
        public string PosLegenda;
        public int ColunasLegenda = 1;
        public float EspacoColunas = 2.0f;
        public List<ItemLegenda> LegendaManual;
        public bool OcultarRotulosX;
        public float Peso = 1f;
        public string Mensagem;

        // preenchidos ao desenhar
        public RectangleF Area;
        public double X0, X1, Y0, Y1;

        public Serie Linha(double[] x, double[] y, Color cor, float largura = 1.6f, float[] traco = null,
                           string rotulo = null, int z = 2, float alfa = 1f)
        {
            var s = new Serie { Tipo = TipoSerie.Linha, X = x, Y = y, Cor = cor, Largura = largura, Traco = traco,
                                Rotulo = rotulo, Z = z, Alfa = alfa };
            Series.Add(s);
            return s;
        }

        public Serie Pontos(double[] x, double[] y, Color cor, float tamanho = 3.4f, string rotulo = null, int z = 3,
                            float alfa = 1f, char marcador = 'o')
        {
            var s = new Serie { Tipo = TipoSerie.Linha, X = x, Y = y, Cor = cor, SemLinha = true, Marcador = marcador,
                                TamMarcador = tamanho, Rotulo = rotulo, Z = z, Alfa = alfa };
            Series.Add(s);
            return s;
        }

        public Serie Faixa(double[] x, double[] y1, double[] y2, Color cor, float alfa, string rotulo = null, int z = 1)
        {
            var s = new Serie { Tipo = TipoSerie.Faixa, X = x, Y = y1, Y2 = y2, Cor = cor, Alfa = alfa, Rotulo = rotulo, Z = z };
            Series.Add(s);
            return s;
        }

        /// <summary>Histograma (densidade de probabilidade se <paramref name="densidade"/>).</summary>
        public Serie Histograma(double[] valores, double[] bordas, bool densidade, Color cor, float alfa, string rotulo, int z = 2)
        {
            int n = bordas.Length - 1;
            var contagem = new double[n];
            double inicio = bordas[0], fim = bordas[n];
            int total = 0;
            foreach (double v in valores)
            {
                if (double.IsNaN(v) || v < inicio || v > fim) continue;
                int i = Array.BinarySearch(bordas, v);
                if (i < 0) i = ~i - 1;
                if (i >= n) i = n - 1;
                if (i < 0) i = 0;
                contagem[i]++;
                total++;
            }
            if (densidade && total > 0)
                for (int i = 0; i < n; i++) contagem[i] /= total * (bordas[i + 1] - bordas[i]);
            var s = new Serie { Tipo = TipoSerie.Barras, X = bordas, Y = contagem, Cor = cor, Alfa = alfa, Rotulo = rotulo,
                                Z = z, CorBorda = cor, AlfaBorda = Math.Min(1f, alfa * 2.4f), LarguraBorda = 0.7f };
            Series.Add(s);
            return s;
        }

        public Serie Segmentos(double[] x, double[] de, double[] ate, Color cor, float largura, int z = 3)
        {
            var s = new Serie { Tipo = TipoSerie.Segmentos, X = x, Y = de, Y2 = ate, Cor = cor, Largura = largura, Z = z };
            Series.Add(s);
            return s;
        }

        public Serie VLinha(double x, Color cor, float largura, float[] traco = null, string rotulo = null, int z = 4)
        {
            var s = new Serie { Tipo = TipoSerie.VLinha, Valor = x, Cor = cor, Largura = largura, Traco = traco, Rotulo = rotulo, Z = z };
            Series.Add(s);
            return s;
        }

        public Serie HLinha(double y, Color cor, float largura, float[] traco = null, string rotulo = null, int z = 2)
        {
            var s = new Serie { Tipo = TipoSerie.HLinha, Valor = y, Cor = cor, Largura = largura, Traco = traco, Rotulo = rotulo, Z = z };
            Series.Add(s);
            return s;
        }

        public void Texto(double fx, double fy, string texto, Alinh h, Alinh v, Color? cor = null, bool caixa = false,
                          float pt = 8.5f)
        {
            Textos.Add(new TextoEixo { X = fx, Y = fy, Texto = texto, H = h, V = v, Cor = cor, Caixa = caixa, Pt = pt });
        }

        public void Construir(double x, double y, string texto, Color cor)
        {
            Construcoes.Add(new Construcao { X = x, Y = y, Texto = texto, Cor = cor });
        }

        double Tx(double v) { return LogX ? Math.Log10(v) : v; }
        double Ty(double v) { return LogY ? Math.Log10(v) : v; }

        public float PxX(double x)
        {
            return (float)(Area.Left + (Tx(x) - Tx(X0)) / (Tx(X1) - Tx(X0)) * Area.Width);
        }

        public float PxY(double y)
        {
            return (float)(Area.Bottom - (Ty(y) - Ty(Y0)) / (Ty(Y1) - Ty(Y0)) * Area.Height);
        }

        public double PxXd(double x) { return Area.Left + (Tx(x) - Tx(X0)) / (Tx(X1) - Tx(X0)) * Area.Width; }
        public double PxYd(double y) { return Area.Bottom - (Ty(y) - Ty(Y0)) / (Ty(Y1) - Ty(Y0)) * Area.Height; }

        public double DadoX(float px)
        {
            double f = (px - Area.Left) / Area.Width;
            double v = Tx(X0) + f * (Tx(X1) - Tx(X0));
            return LogX ? Math.Pow(10, v) : v;
        }

        public double DadoY(float py)
        {
            double f = (Area.Bottom - py) / Area.Height;
            double v = Ty(Y0) + f * (Ty(Y1) - Ty(Y0));
            return LogY ? Math.Pow(10, v) : v;
        }
    }

    public sealed class Figura
    {
        public readonly List<Eixo> Eixos = new List<Eixo>();
        public float EspacoVertical = 0.06f;

        public Eixo NovoEixo(float peso = 1f)
        {
            var e = new Eixo { Peso = peso };
            Eixos.Add(e);
            return e;
        }
    }
}
