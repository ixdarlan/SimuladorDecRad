using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DecRad.Graficos;

namespace DecRad.Exportacao
{
    public sealed class FiguraRelatorio
    {
        public string Titulo, Fonte;
        public Func<Paleta, Figura> Desenhar;
        public float Altura = 9.5f; // cm

        public FiguraRelatorio(string titulo, string fonte, Func<Paleta, Figura> desenhar, float altura = 9.5f)
        {
            Titulo = titulo; Fonte = fonte; Desenhar = desenhar; Altura = altura;
        }
    }

    public sealed class TabelaRelatorio
    {
        public string Titulo, Fonte;
        public string[] Colunas;
        public List<string[]> Linhas;

        public TabelaRelatorio(string titulo, string fonte, string[] colunas, List<string[]> linhas)
        {
            Titulo = titulo; Fonte = fonte; Colunas = colunas; Linhas = linhas;
        }
    }

    public sealed class Secao
    {
        public string Titulo;
        public List<string> Texto = new List<string>();
        public List<KeyValuePair<string, string>> Parametros = new List<KeyValuePair<string, string>>();
        public List<KeyValuePair<string, string>> Resultados = new List<KeyValuePair<string, string>>();
        public List<FiguraRelatorio> Figuras = new List<FiguraRelatorio>();
        public List<TabelaRelatorio> Tabelas = new List<TabelaRelatorio>();
    }

    /// <summary>Gravação de tabelas em CSV no formato que o Excel em português abre direto.</summary>
    public static class Csv
    {
        static string Celula(object valor)
        {
            string s;
            if (valor is double)
            {
                double d = (double)valor;
                s = double.IsNaN(d) ? "" : d.ToString("G10", CultureInfo.InvariantCulture).Replace('.', ',');
            }
            else s = Convert.ToString(valor, CultureInfo.InvariantCulture) ?? "";
            if (s.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0) s = "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        /// <summary>Separador ";", vírgula decimal e UTF-8 com BOM. Metadados vão antes da tabela.</summary>
        public static void Salvar(string caminho, IList<string> cabecalho, IEnumerable<object[]> linhas,
                                  IList<KeyValuePair<string, string>> metadados)
        {
            var sb = new StringBuilder();
            if (metadados != null)
            {
                foreach (var m in metadados) sb.Append(Celula(m.Key)).Append(';').Append(Celula(m.Value)).Append("\r\n");
                if (metadados.Count > 0) sb.Append("\r\n");
            }
            sb.Append(string.Join(";", cabecalho.Select(Celula))).Append("\r\n");
            foreach (var l in linhas) sb.Append(string.Join(";", l.Select(Celula))).Append("\r\n");
            File.WriteAllText(caminho, sb.ToString(), new UTF8Encoding(true));
        }
    }

    /// <summary>Relatório em PDF: folha A4, margens e legendas no padrão ABNT.</summary>
    public static class Relatorio
    {
        public const string TituloTrabalho = "Aplicação de Programação no Estudo do Decaimento Radioativo: uma abordagem visual";
        const float Largura = 21.0f, Altura = 29.7f;               // cm
        const float Esq = 3.0f, Dir = 2.0f, Topo = 3.0f, Base = 2.0f;
        const float Util = Largura - Esq - Dir;
        const float Pt = 72f / 2.54f;                               // pontos por centímetro
        static readonly string[] Meses = { "janeiro", "fevereiro", "março", "abril", "maio", "junho", "julho", "agosto",
                                           "setembro", "outubro", "novembro", "dezembro" };

        public static string DataExtenso(DateTime m)
        {
            return m.Day + " de " + Meses[m.Month - 1] + " de " + m.Year + ", " + m.ToString("HH:mm");
        }

        sealed class Paginador
        {
            readonly PdfDocumento pdf;
            public readonly FonteTtf Regular, Negrito, Italico, Mono;
            readonly Paleta p = Paleta.Papel;
            PaginaPdf pagina;
            public int Numero;
            float y = Topo;
            int nFigura, nTabela;

            public Paginador(PdfDocumento pdf)
            {
                this.pdf = pdf;
                Regular = pdf.AdicionarFonte(Fontes.Bytes("B612-Regular.ttf"), "B612-Regular");
                Negrito = pdf.AdicionarFonte(Fontes.Bytes("B612-Bold.ttf"), "B612-Bold");
                Italico = pdf.AdicionarFonte(Fontes.Bytes("B612-Italic.ttf"), "B612-Italic", true);
                Mono = pdf.AdicionarFonte(Fontes.Bytes("B612Mono-Regular.ttf"), "B612Mono-Regular");
            }

            public PaginaPdf Pagina { get { return pagina; } }

            public void NovaPagina(bool numerar = true)
            {
                pagina = pdf.NovaPagina();
                Numero++;
                y = Topo;
                if (numerar)
                {
                    string n = Numero.ToString();
                    float w = Regular.Largura(n, 10);
                    pagina.Texto(Regular, 10, (Largura - Dir) * Pt - w, 2.0f * Pt + 8, n, p["tinta2"]);
                }
            }

            public void Caber(float altura)
            {
                if (pagina == null || y + altura > Altura - Base) NovaPagina();
            }

            List<string> Quebrar(string texto, FonteTtf f, float tamanho, float larguraPt)
            {
                var linhas = new List<string>();
                var atual = new StringBuilder();
                foreach (string palavra in texto.Split(' '))
                {
                    string tentativa = atual.Length == 0 ? palavra : atual + " " + palavra;
                    if (atual.Length > 0 && f.Largura(tentativa, tamanho) > larguraPt)
                    {
                        linhas.Add(atual.ToString());
                        atual.Clear().Append(palavra);
                    }
                    else
                    {
                        atual.Clear().Append(tentativa);
                    }
                }
                linhas.Add(atual.ToString());
                return linhas;
            }

            public void Texto(string conteudo, float tamanho = 11f, FonteTtf fonte = null, Color? cor = null,
                              float recuo = 0, float entrelinha = 1.5f, float depois = 0.25f)
            {
                fonte = fonte ?? Regular;
                float altura = tamanho * entrelinha / Pt;
                foreach (string linha in Quebrar(conteudo, fonte, tamanho, (Util - recuo) * Pt))
                {
                    Caber(altura);
                    pagina.Texto(fonte, tamanho, (Esq + recuo) * Pt, (y + altura * 0.78f) * Pt, linha, cor ?? p["tinta"]);
                    y += altura;
                }
                y += depois;
            }

            public void TituloSecao(int numero, string titulo)
            {
                Caber(2.0f);
                y += 0.4f;
                Texto(numero + " " + titulo, 13, Negrito, null, 0, 1.5f, 0.35f);
            }

            void Regua(float yCm, float espessura = 0.8f)
            {
                pagina.Linha(Esq * Pt, yCm * Pt, (Largura - Dir) * Pt, yCm * Pt, espessura, p["tinta"]);
            }

            /// <summary>Tabela aberta nas laterais, com fios só acima e abaixo do cabeçalho e no fim (IBGE/ABNT).</summary>
            public void Tabela(string titulo, string[] colunas, List<string[]> linhas, string fonte, bool[] aEsquerda = null)
            {
                const float alt = 0.52f;
                aEsquerda = aEsquerda ?? new bool[colunas.Length];
                var restantes = new List<string[]>(linhas);
                bool primeira = true;
                while (restantes.Count > 0 || primeira)
                {
                    float livre = Altura - Base - y - 2.4f;
                    if (pagina == null || livre < alt * 4)
                    {
                        NovaPagina();
                        livre = Altura - Base - y - 2.4f;
                    }
                    int cabem = Math.Max(1, (int)(livre / alt) - 1);
                    var bloco = restantes.Take(cabem).ToList();
                    restantes = restantes.Skip(cabem).ToList();
                    if (primeira) nTabela++;
                    Texto("Tabela " + nTabela + " – " + titulo + (primeira ? "" : " (continuação)"), 10, Regular, null, 0, 1.5f, 0.1f);
                    float larguraCol = Util / colunas.Length;
                    Regua(y);
                    float yl = y + alt * 0.72f;
                    for (int j = 0; j < colunas.Length; j++) Celula(j, larguraCol, yl, colunas[j], aEsquerda[j], Negrito, 9);
                    y += alt;
                    Regua(y, 0.5f);
                    foreach (var linha in bloco)
                    {
                        yl = y + alt * 0.72f;
                        for (int j = 0; j < linha.Length && j < colunas.Length; j++)
                            Celula(j, larguraCol, yl, linha[j], aEsquerda[j], aEsquerda[j] ? Regular : Mono, 8.5f);
                        y += alt;
                    }
                    Regua(y);
                    y += 0.15f;
                    if (restantes.Count == 0) Texto("Fonte: " + fonte, 9, Regular, p["tinta2"], 0, 1.5f, 0.5f);
                    primeira = false;
                }
            }

            void Celula(int j, float larguraCol, float yCm, string valor, bool esquerda, FonteTtf f, float tamanho)
            {
                valor = valor ?? "";
                float limite = larguraCol * Pt - 6;
                while (valor.Length > 1 && f.Largura(valor, tamanho) > limite) valor = valor.Substring(0, valor.Length - 2) + "…";
                float x = esquerda ? (Esq + j * larguraCol + 0.1f) * Pt
                                   : (Esq + (j + 1) * larguraCol - 0.1f) * Pt - f.Largura(valor, tamanho);
                pagina.Texto(f, tamanho, x, yCm * Pt, valor, p["tinta"]);
            }

            public void Figura(FiguraRelatorio f)
            {
                Caber(f.Altura + 1.7f);
                nFigura++;
                Texto("Figura " + nFigura + " – " + f.Titulo, 10, Regular, null, 0, 1.5f, 0.1f);
                const float dpi = 300f;
                int w = (int)Math.Round(Util / 2.54f * dpi), h = (int)Math.Round(f.Altura / 2.54f * dpi);
                using (var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb))
                {
                    using (var g = Graphics.FromImage(bmp))
                    {
                        var tela = new GdiTela(g, dpi / 72f);
                        Desenhista.Desenhar(f.Desenhar(p), tela, w, h, p);
                    }
                    pagina.Imagem(bmp, Esq * Pt, y * Pt, Util * Pt, f.Altura * Pt);
                }
                y += f.Altura + 0.15f;
                Texto("Fonte: " + f.Fonte, 9, Regular, p["tinta2"], 0, 1.5f, 0.6f);
            }

            public void Centro(string texto, float fracaoDeBaixo, FonteTtf f, float tamanho, Color cor)
            {
                float w = f.Largura(texto, tamanho);
                pagina.Texto(f, tamanho, (Largura * Pt - w) / 2, (1 - fracaoDeBaixo) * Altura * Pt, texto, cor);
            }

            public List<string> QuebrarCentro(string texto, FonteTtf f, float tamanho, float larguraCm)
            {
                return Quebrar(texto, f, tamanho, larguraCm * Pt);
            }

            public Paleta P { get { return p; } }
        }

        /// <summary>Grava o relatório e devolve o número de páginas.</summary>
        public static int Gerar(string caminho, IList<Secao> secoes, DateTime? momento = null)
        {
            DateTime m = momento ?? DateTime.Now;
            var pdf = new PdfDocumento(Largura * Pt, Altura * Pt);
            var pag = new Paginador(pdf);
            Capa(pag, secoes, m);
            for (int i = 0; i < secoes.Count; i++)
            {
                var s = secoes[i];
                if (i == 0) pag.NovaPagina();
                pag.TituloSecao(i + 1, s.Titulo);
                foreach (string paragrafo in s.Texto) pag.Texto(paragrafo);
                if (s.Parametros.Count > 0)
                    pag.Tabela("Parâmetros usados", new[] { "Parâmetro", "Valor" },
                               s.Parametros.Select(x => new[] { x.Key, x.Value }).ToList(),
                               "configuração escolhida no " + Programa.Nome + ".", new[] { true, false });
                if (s.Resultados.Count > 0)
                    pag.Tabela("Resultados obtidos", new[] { "Grandeza", "Valor" },
                               s.Resultados.Select(x => new[] { x.Key, x.Value }).ToList(),
                               "calculado pelo " + Programa.Nome + ".", new[] { true, false });
                foreach (var f in s.Figuras) pag.Figura(f);
                foreach (var t in s.Tabelas) pag.Tabela(t.Titulo, t.Colunas, t.Linhas, t.Fonte);
            }
            pdf.Salvar(caminho, "Relatório de simulação do " + Programa.Nome, TituloTrabalho, Programa.Nome + " " + Programa.Versao);
            return pdf.Paginas;
        }

        static void Capa(Paginador pag, IList<Secao> secoes, DateTime m)
        {
            pag.NovaPagina(false);
            Paleta p = pag.P;
            pag.Centro(Programa.Nome, 0.80f, pag.Negrito, 30, p["tinta"]);
            pag.Centro("Relatório de simulação", 0.765f, pag.Regular, 15, p["tinta2"]);
            var linhas = pag.QuebrarCentro(TituloTrabalho, pag.Italico, 14, 13.5f);
            for (int i = 0; i < linhas.Count; i++) pag.Centro(linhas[i], 0.64f - i * 0.025f, pag.Italico, 14, p["tinta"]);
            pag.Centro("Conteúdo", 0.50f, pag.Negrito, 11, p["tinta"]);
            for (int i = 0; i < secoes.Count; i++)
                pag.Centro((i + 1) + " " + secoes[i].Titulo, 0.475f - (i + 1) * 0.022f, pag.Regular, 11, p["tinta"]);
            pag.Centro("Gerado em " + DataExtenso(m), 0.12f, pag.Regular, 10, p["tinta2"]);
            pag.Centro(Programa.Nome + " " + Programa.Versao, 0.10f, pag.Regular, 10, p["tinta2"]);
        }
    }
}
