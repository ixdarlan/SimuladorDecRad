using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using DecRad.Exportacao;
using DecRad.Graficos;
using DecRad.Interface.Abas;

namespace DecRad.Interface
{
    /// <summary>Encaminha a roda do mouse para a área rolável sob o cursor (e não para o controle com foco).</summary>
    sealed class FiltroRoda : IMessageFilter
    {
        [DllImport("user32.dll")]
        static extern IntPtr WindowFromPoint(Point p);

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != 0x020A) return false;
            Control c = Control.FromChildHandle(WindowFromPoint(Cursor.Position));
            while (c != null)
            {
                if (c is DataGridView) return false;
                var r = c as IRolavel;
                if (r != null)
                {
                    r.Rolar((short)((m.WParam.ToInt64() >> 16) & 0xFFFF));
                    return true;
                }
                c = c.Parent;
            }
            return false;
        }
    }

    public static class Inicio
    {
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        static string Log
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DecRad", "erros.log"); }
        }

        static void Registrar(Exception e)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Log));
                File.AppendAllText(Log, DateTime.Now.ToString("s") + "  " + e + Environment.NewLine + Environment.NewLine, Encoding.UTF8);
            }
            catch (Exception) { }
        }

        [STAThread]
        public static int Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch (Exception) { }
            Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("pt-BR");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
            {
                Registrar(e.Exception);
                MessageBox.Show("Ocorreu um erro inesperado:\n\n" + e.Exception.Message + "\n\nDetalhes em " + Log,
                                Programa.Nome, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            };
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) Tema.E = Math.Max(1f, g.DpiX / 96f);
            Fontes.Carregar();
            Preferencias.Carregar();
            Application.AddMessageFilter(new FiltroRoda());

            int i = Array.IndexOf(args, "--capturas");
            if (i >= 0) return Capturas(i + 1 < args.Length ? args[i + 1] : "capturas");
            Application.Run(new JanelaPrincipal());
            return 0;
        }

        static void Esperar(int ms)
        {
            var fim = DateTime.Now.AddMilliseconds(ms);
            while (DateTime.Now < fim)
            {
                Application.DoEvents();
                Thread.Sleep(15);
            }
        }

        static void Capturar(Form janela, string caminho)
        {
            Esperar(300);
            // desenha a própria janela (não copia a tela, que pode ter outras janelas por cima)
            using (var bmp = new Bitmap(janela.ClientSize.Width, janela.ClientSize.Height))
            {
                foreach (Control c in janela.Controls)
                {
                    if (!c.Visible || c.Width <= 0 || c.Height <= 0) continue;
                    using (var parte = new Bitmap(c.Width, c.Height))
                    {
                        c.DrawToBitmap(parte, new Rectangle(Point.Empty, c.Size));
                        using (var g = Graphics.FromImage(bmp)) g.DrawImageUnscaled(parte, c.Left, c.Top);
                    }
                }
                bmp.Save(caminho, ImageFormat.Png);
            }
        }

        /// <summary>
        /// Modo de verificação (usado pela CI e para as imagens do README): abre a janela, executa cada aba,
        /// salva capturas, um relatório, figuras e CSV. Devolve 0 se nada falhou.
        /// </summary>
        static int Capturas(string pasta)
        {
            Directory.CreateDirectory(pasta);
            string saida = Path.Combine(pasta, "verificacao.txt");
            var log = new StringBuilder();
            int falhas = 0;
            Application.ThreadException += (s, e) => { falhas++; log.AppendLine("ERRO " + e.Exception); };
            Preferencias.TemaSalvo = "Papel";
            var janela = new JanelaPrincipal { StartPosition = FormStartPosition.Manual, WindowState = FormWindowState.Normal };
            janela.Bounds = new Rectangle(0, 0, Tema.Px(1320), Tema.Px(840));
            janela.Show();
            Esperar(800);
            Action<string, Action> passo = (nome, acao) =>
            {
                try
                {
                    acao();
                    log.AppendLine("ok    " + nome);
                }
                catch (Exception e)
                {
                    falhas++;
                    log.AppendLine("FALHA " + nome + ": " + e);
                }
            };
            string[] nomes = { "Simulação", "Monte Carlo", "Cadeias", "Animação", "Calculadora", "Teoria" };
            string[] arquivos = { "simulacao", "monte-carlo", "cadeias", "animacao", "calculadora", "teoria" };
            for (int k = 0; k < nomes.Length; k++)
            {
                int j = k;
                passo("aba " + nomes[j], () =>
                {
                    janela.Mostrar(nomes[j]);
                    var aba = janela.AbaAtual;
                    if (nomes[j] == "Animação")
                    {
                        aba.Executar();
                        Esperar(2500);
                        aba.Executar();
                    }
                    else if (nomes[j] != "Simulação" && nomes[j] != "Calculadora") aba.Executar();
                    Esperar(500);
                    Capturar(janela, Path.Combine(pasta, arquivos[j] + ".png"));
                });
            }
            passo("vistas", () =>
            {
                foreach (string n in new[] { "Simulação", "Monte Carlo", "Cadeias" })
                {
                    janela.Mostrar(n);
                    var seletor = janela.AbaAtual.Controls.OfType<Controle>().SelectMany(c => c.Controls.OfType<AbasTexto>()).FirstOrDefault();
                    if (seletor == null) continue;
                    foreach (string v in seletor.Opcoes)
                    {
                        seletor.Selecionar(v, true);
                        Esperar(150);
                    }
                    seletor.Selecionar(seletor.Opcoes[0], true);
                }
            });
            passo("tema Lousa", () =>
            {
                janela.TrocarTema("Lousa");
                janela.Mostrar("Simulação");
                Capturar(janela, Path.Combine(pasta, "simulacao-lousa.png"));
                janela.Mostrar("Cadeias");
                Capturar(janela, Path.Combine(pasta, "cadeias-lousa.png"));
                janela.Mostrar("Teoria");
                Capturar(janela, Path.Combine(pasta, "teoria-lousa.png"));
                janela.TrocarTema("Papel");
            });
            passo("relatório", () =>
            {
                var secoes = janela.AbasCriadas.Select(a => a.SecaoRelatorio()).Where(s => s != null).ToList();
                int paginas = Relatorio.Gerar(Path.Combine(pasta, "relatorio.pdf"), secoes);
                log.AppendLine("      relatório com " + paginas + " páginas");
            });
            passo("csv", () =>
            {
                var d = janela.ObterAba("Simulação").DadosCsv();
                Csv.Salvar(Path.Combine(pasta, "simulacao.csv"), d.Cabecalho, d.Linhas, d.Metadados);
            });
            Esperar(300);
            janela.Close();
            log.AppendLine(falhas == 0 ? "Tudo certo." : falhas + " falhas.");
            File.WriteAllText(saida, log.ToString(), Encoding.UTF8);
            return falhas == 0 ? 0 : 1;
        }
    }
}
