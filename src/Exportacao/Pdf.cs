using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;

namespace DecRad.Exportacao
{
    /// <summary>Leitura das tabelas de uma fonte TrueType necessárias para embuti-la num PDF.</summary>
    public sealed class FonteTtf
    {
        public readonly string Nome;
        public readonly byte[] Dados;
        public readonly int UnidadesEm;
        public readonly int XMin, YMin, XMax, YMax, Ascendente, Descendente, AlturaMaiuscula;
        public readonly bool Italica;
        readonly ushort[] avancos;
        readonly Dictionary<int, ushort> mapa = new Dictionary<int, ushort>();
        readonly Dictionary<ushort, int> usados = new Dictionary<ushort, int>();
        internal int Objeto;          // número do objeto Type0 no PDF
        internal string Recurso;      // /F1, /F2...

        public FonteTtf(byte[] dados, string nome, bool italica = false)
        {
            Dados = dados;
            Nome = nome;
            Italica = italica;
            var tabelas = new Dictionary<string, int>();
            int numTabelas = U16(4);
            for (int i = 0; i < numTabelas; i++)
            {
                int r = 12 + 16 * i;
                string tag = Encoding.ASCII.GetString(dados, r, 4);
                tabelas[tag] = (int)U32(r + 8);
            }
            int head = tabelas["head"], hhea = tabelas["hhea"], maxp = tabelas["maxp"], hmtx = tabelas["hmtx"];
            UnidadesEm = U16(head + 18);
            XMin = I16(head + 36); YMin = I16(head + 38); XMax = I16(head + 40); YMax = I16(head + 42);
            Ascendente = I16(hhea + 4);
            Descendente = I16(hhea + 6);
            int numMetricas = U16(hhea + 34);
            int numGlifos = U16(maxp + 4);
            avancos = new ushort[numGlifos];
            ushort ultimo = 0;
            for (int g = 0; g < numGlifos; g++)
            {
                if (g < numMetricas) ultimo = (ushort)U16(hmtx + 4 * g);
                avancos[g] = ultimo;
            }
            AlturaMaiuscula = (int)(Ascendente * 0.7);
            int os2;
            if (tabelas.TryGetValue("OS/2", out os2) && U16(os2) >= 2) AlturaMaiuscula = I16(os2 + 88);
            LerCmap(tabelas["cmap"]);
        }

        int U16(int o) { return (Dados[o] << 8) | Dados[o + 1]; }
        int I16(int o) { return (short)U16(o); }
        uint U32(int o) { return (uint)((Dados[o] << 24) | (Dados[o + 1] << 16) | (Dados[o + 2] << 8) | Dados[o + 3]); }

        void LerCmap(int cmap)
        {
            int n = U16(cmap + 2);
            int escolhido = -1;
            for (int i = 0; i < n; i++)
            {
                int r = cmap + 4 + 8 * i;
                int plataforma = U16(r), codificacao = U16(r + 2);
                int sub = cmap + (int)U32(r + 4);
                if (U16(sub) != 4) continue;
                if (plataforma == 3 && codificacao == 1) { escolhido = sub; break; }
                if (plataforma == 0 && escolhido < 0) escolhido = sub;
            }
            if (escolhido < 0) return;
            int segX2 = U16(escolhido + 6), seg = segX2 / 2;
            int fim = escolhido + 14, inicio = fim + segX2 + 2, delta = inicio + segX2, deslocamento = delta + segX2;
            for (int s = 0; s < seg; s++)
            {
                int c1 = U16(fim + 2 * s), c0 = U16(inicio + 2 * s), d = I16(delta + 2 * s);
                int ro = U16(deslocamento + 2 * s);
                if (c0 == 0xFFFF) continue;
                for (int c = c0; c <= c1 && c < 0xFFFF; c++)
                {
                    int g;
                    if (ro == 0) g = (c + d) & 0xFFFF;
                    else
                    {
                        int endereco = deslocamento + 2 * s + ro + 2 * (c - c0);
                        g = U16(endereco);
                        if (g != 0) g = (g + d) & 0xFFFF;
                    }
                    if (g != 0 && !mapa.ContainsKey(c)) mapa[c] = (ushort)g;
                }
            }
        }

        public bool Tem(char c) { return mapa.ContainsKey(c); }

        ushort Glifo(char c)
        {
            ushort g;
            return mapa.TryGetValue(c, out g) ? g : (ushort)0;
        }

        /// <summary>Troca caracteres que a fonte não tem por equivalentes simples.</summary>
        public string Adaptar(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                if (Tem(c) || c == ' ') { sb.Append(c); continue; }
                switch (c)
                {
                    case 'ₐ': sb.Append("A"); break;
                    case '−': sb.Append('-'); break;
                    case '→': sb.Append("->"); break;
                    case ' ': sb.Append(' '); break;
                    default: sb.Append('?'); break;
                }
            }
            return sb.ToString();
        }

        public float Largura(string s, float tamanho)
        {
            long soma = 0;
            foreach (char c in Adaptar(s)) soma += avancos[Glifo(c)];
            return soma * tamanho / UnidadesEm;
        }

        public string Codificar(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in Adaptar(s))
            {
                ushort g = Glifo(c);
                if (!usados.ContainsKey(g)) usados[g] = c;
                sb.Append(g.ToString("X4"));
            }
            return sb.ToString();
        }

        internal IEnumerable<KeyValuePair<ushort, int>> Usados { get { return usados; } }
        internal int Avanco1000(ushort g) { return (int)Math.Round(avancos[g] * 1000.0 / UnidadesEm); }
        internal int Em1000(int v) { return (int)Math.Round(v * 1000.0 / UnidadesEm); }
    }

    /// <summary>Uma página do PDF. Coordenadas em pontos, com a origem no canto superior esquerdo.</summary>
    public sealed class PaginaPdf
    {
        internal readonly StringBuilder Conteudo = new StringBuilder();
        internal readonly List<int> Imagens = new List<int>();
        internal readonly HashSet<FonteTtf> Fontes = new HashSet<FonteTtf>();
        readonly PdfDocumento doc;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        internal PaginaPdf(PdfDocumento doc) { this.doc = doc; }

        static string N(double v) { return v.ToString("0.###", Inv); }

        static string Rgb(Color c)
        {
            return N(c.R / 255.0) + " " + N(c.G / 255.0) + " " + N(c.B / 255.0);
        }

        /// <summary>Texto com a linha de base em <paramref name="yBase"/>.</summary>
        public void Texto(FonteTtf f, float tamanho, float x, float yBase, string texto, Color cor)
        {
            if (string.IsNullOrEmpty(texto)) return;
            Fontes.Add(f);
            Conteudo.Append("BT ").Append(f.Recurso).Append(' ').Append(N(tamanho)).Append(" Tf ")
                    .Append(Rgb(cor)).Append(" rg ").Append(N(x)).Append(' ').Append(N(doc.Altura - yBase))
                    .Append(" Td <").Append(f.Codificar(texto)).Append("> Tj ET\n");
        }

        public void Linha(float x1, float y1, float x2, float y2, float largura, Color cor)
        {
            Conteudo.Append(Rgb(cor)).Append(" RG ").Append(N(largura)).Append(" w ")
                    .Append(N(x1)).Append(' ').Append(N(doc.Altura - y1)).Append(" m ")
                    .Append(N(x2)).Append(' ').Append(N(doc.Altura - y2)).Append(" l S\n");
        }

        public void Imagem(Bitmap bmp, float x, float y, float largura, float altura)
        {
            int id = doc.AdicionarImagem(bmp);
            Imagens.Add(id);
            Conteudo.Append("q ").Append(N(largura)).Append(" 0 0 ").Append(N(altura)).Append(' ')
                    .Append(N(x)).Append(' ').Append(N(doc.Altura - y - altura)).Append(" cm /Im").Append(id).Append(" Do Q\n");
        }
    }

    /// <summary>Escritor de PDF mínimo: páginas com texto em fontes TrueType embutidas, linhas e imagens.</summary>
    public sealed class PdfDocumento
    {
        public readonly float Largura, Altura;
        readonly List<byte[]> objetos = new List<byte[]>();
        readonly List<FonteTtf> fontes = new List<FonteTtf>();
        readonly List<PaginaPdf> paginas = new List<PaginaPdf>();
        readonly Dictionary<int, int> imagens = new Dictionary<int, int>(); // id -> objeto
        static readonly Encoding Latin1 = Encoding.GetEncoding("ISO-8859-1");

        public PdfDocumento(float larguraPt, float alturaPt)
        {
            Largura = larguraPt;
            Altura = alturaPt;
            objetos.Add(null); // 1: catálogo
            objetos.Add(null); // 2: árvore de páginas
        }

        public int Paginas { get { return paginas.Count; } }

        public FonteTtf AdicionarFonte(byte[] ttf, string nome, bool italica = false)
        {
            var f = new FonteTtf(ttf, nome, italica);
            f.Recurso = "/F" + (fontes.Count + 1);
            fontes.Add(f);
            return f;
        }

        public PaginaPdf NovaPagina()
        {
            var p = new PaginaPdf(this);
            paginas.Add(p);
            return p;
        }

        int Reservar()
        {
            objetos.Add(null);
            return objetos.Count;
        }

        void Definir(int numero, string texto) { objetos[numero - 1] = Latin1.GetBytes(texto); }

        void DefinirFluxo(int numero, string dicionario, byte[] dados)
        {
            var ms = new MemoryStream();
            var cab = Latin1.GetBytes("<< " + dicionario + " /Length " + dados.Length + " >>\nstream\n");
            ms.Write(cab, 0, cab.Length);
            ms.Write(dados, 0, dados.Length);
            var fim = Latin1.GetBytes("\nendstream");
            ms.Write(fim, 0, fim.Length);
            objetos[numero - 1] = ms.ToArray();
        }

        /// <summary>Compressão zlib (cabeçalho + deflate + Adler-32), como pede o FlateDecode.</summary>
        public static byte[] Zlib(byte[] dados)
        {
            var ms = new MemoryStream();
            ms.WriteByte(0x78);
            ms.WriteByte(0xDA);
            using (var d = new DeflateStream(ms, CompressionLevel.Optimal, true)) d.Write(dados, 0, dados.Length);
            uint a = 1, b = 0;
            foreach (byte x in dados)
            {
                a = (a + x) % 65521;
                b = (b + a) % 65521;
            }
            uint adler = (b << 16) | a;
            ms.WriteByte((byte)(adler >> 24));
            ms.WriteByte((byte)(adler >> 16));
            ms.WriteByte((byte)(adler >> 8));
            ms.WriteByte((byte)adler);
            return ms.ToArray();
        }

        internal int AdicionarImagem(Bitmap bmp)
        {
            int w = bmp.Width, h = bmp.Height;
            var rgb = new byte[w * h * 3];
            var dados = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                var linha = new byte[Math.Abs(dados.Stride)];
                for (int y = 0; y < h; y++)
                {
                    Marshal.Copy(IntPtr.Add(dados.Scan0, y * dados.Stride), linha, 0, linha.Length);
                    for (int x = 0; x < w; x++)
                    {
                        int o = (y * w + x) * 3;
                        rgb[o] = linha[3 * x + 2];
                        rgb[o + 1] = linha[3 * x + 1];
                        rgb[o + 2] = linha[3 * x];
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(dados);
            }
            int numero = Reservar();
            DefinirFluxo(numero, "/Type /XObject /Subtype /Image /Width " + w + " /Height " + h +
                                 " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /FlateDecode", Zlib(rgb));
            imagens[numero] = numero;
            return numero;
        }

        static string TextoPdf(string s)
        {
            var sb = new StringBuilder("<FEFF");
            foreach (char c in s) sb.Append(((int)c).ToString("X4"));
            return sb.Append('>').ToString();
        }

        void EscreverFonte(FonteTtf f)
        {
            int arquivo = Reservar();
            DefinirFluxo(arquivo, "/Length1 " + f.Dados.Length + " /Filter /FlateDecode", Zlib(f.Dados));
            int descritor = Reservar();
            int flags = 32 | (f.Italica ? 64 : 0);
            Definir(descritor, "<< /Type /FontDescriptor /FontName /" + f.Nome + " /Flags " + flags +
                               " /FontBBox [" + f.Em1000(f.XMin) + " " + f.Em1000(f.YMin) + " " + f.Em1000(f.XMax) + " " +
                               f.Em1000(f.YMax) + "] /ItalicAngle " + (f.Italica ? "-10" : "0") +
                               " /Ascent " + f.Em1000(f.Ascendente) + " /Descent " + f.Em1000(f.Descendente) +
                               " /CapHeight " + f.Em1000(f.AlturaMaiuscula) + " /StemV 80 /FontFile2 " + arquivo + " 0 R >>");
            var larguras = new StringBuilder();
            var unicode = new StringBuilder();
            var lista = new List<KeyValuePair<ushort, int>>(f.Usados);
            lista.Sort((a, b) => a.Key.CompareTo(b.Key));
            foreach (var par in lista)
            {
                larguras.Append(par.Key).Append(" [").Append(f.Avanco1000(par.Key)).Append("] ");
            }
            for (int i = 0; i < lista.Count; i += 100)
            {
                int qtd = Math.Min(100, lista.Count - i);
                unicode.Append(qtd).Append(" beginbfchar\n");
                for (int j = i; j < i + qtd; j++)
                    unicode.Append('<').Append(lista[j].Key.ToString("X4")).Append("> <").Append(lista[j].Value.ToString("X4")).Append(">\n");
                unicode.Append("endbfchar\n");
            }
            int cid = Reservar();
            Definir(cid, "<< /Type /Font /Subtype /CIDFontType2 /BaseFont /" + f.Nome +
                         " /CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> /FontDescriptor " +
                         descritor + " 0 R /CIDToGIDMap /Identity /DW 1000 /W [" + larguras + "] >>");
            string cmap = "/CIDInit /ProcSet findresource begin\n12 dict begin\nbegincmap\n" +
                          "/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def\n" +
                          "/CMapName /Adobe-Identity-UCS def\n/CMapType 2 def\n1 begincodespacerange\n<0000> <FFFF>\nendcodespacerange\n" +
                          unicode + "endcmap\nCMapName currentdict /CMap defineresource pop\nend\nend";
            int toUnicode = Reservar();
            DefinirFluxo(toUnicode, "/Filter /FlateDecode", Zlib(Latin1.GetBytes(cmap)));
            Definir(f.Objeto, "<< /Type /Font /Subtype /Type0 /BaseFont /" + f.Nome + " /Encoding /Identity-H /DescendantFonts [" +
                              cid + " 0 R] /ToUnicode " + toUnicode + " 0 R >>");
        }

        public void Salvar(string caminho, string titulo, string assunto, string criador)
        {
            foreach (var f in fontes) f.Objeto = Reservar();
            var kids = new StringBuilder();
            foreach (var p in paginas)
            {
                int conteudo = Reservar();
                DefinirFluxo(conteudo, "/Filter /FlateDecode", Zlib(Latin1.GetBytes(p.Conteudo.ToString())));
                var recursos = new StringBuilder("<< /Font << ");
                foreach (var f in fontes) recursos.Append(f.Recurso).Append(' ').Append(f.Objeto).Append(" 0 R ");
                recursos.Append(">> /XObject << ");
                foreach (int im in p.Imagens) recursos.Append("/Im").Append(im).Append(' ').Append(im).Append(" 0 R ");
                recursos.Append(">> >>");
                int pagina = Reservar();
                Definir(pagina, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + Largura.ToString("0.##", CultureInfo.InvariantCulture) + " " +
                                Altura.ToString("0.##", CultureInfo.InvariantCulture) + "] /Resources " + recursos +
                                " /Contents " + conteudo + " 0 R >>");
                kids.Append(pagina).Append(" 0 R ");
            }
            foreach (var f in fontes) EscreverFonte(f);
            Definir(1, "<< /Type /Catalog /Pages 2 0 R >>");
            Definir(2, "<< /Type /Pages /Kids [" + kids + "] /Count " + paginas.Count + " >>");
            int info = Reservar();
            Definir(info, "<< /Title " + TextoPdf(titulo) + " /Subject " + TextoPdf(assunto) + " /Creator " + TextoPdf(criador) +
                          " /Producer " + TextoPdf(criador) + " /CreationDate (D:" + DateTime.Now.ToString("yyyyMMddHHmmss") + ") >>");

            using (var fs = new FileStream(caminho, FileMode.Create, FileAccess.Write))
            {
                var cab = Latin1.GetBytes("%PDF-1.7\n%âãÏÓ\n");
                fs.Write(cab, 0, cab.Length);
                var posicoes = new long[objetos.Count];
                for (int i = 0; i < objetos.Count; i++)
                {
                    posicoes[i] = fs.Position;
                    var inicio = Latin1.GetBytes((i + 1) + " 0 obj\n");
                    fs.Write(inicio, 0, inicio.Length);
                    byte[] corpo = objetos[i] ?? Latin1.GetBytes("null");
                    fs.Write(corpo, 0, corpo.Length);
                    var fim = Latin1.GetBytes("\nendobj\n");
                    fs.Write(fim, 0, fim.Length);
                }
                long xref = fs.Position;
                var sb = new StringBuilder();
                sb.Append("xref\n0 ").Append(objetos.Count + 1).Append("\n0000000000 65535 f \n");
                foreach (long p in posicoes) sb.Append(p.ToString("D10")).Append(" 00000 n \n");
                sb.Append("trailer\n<< /Size ").Append(objetos.Count + 1).Append(" /Root 1 0 R /Info ").Append(info)
                  .Append(" 0 R >>\nstartxref\n").Append(xref).Append("\n%%EOF\n");
                var final = Latin1.GetBytes(sb.ToString());
                fs.Write(final, 0, final.Length);
            }
        }
    }
}
