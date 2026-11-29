using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using DecRad.Exportacao;
using DecRad.Graficos;
using DecRad.Interface.Abas;

namespace DecRad.Interface
{
    /// <summary>Janela principal: cabeçalho com as abas, área de trabalho e barra de status.</summary>
    public sealed class JanelaPrincipal : Form
    {
        static readonly string[] NomesAbas = { "Simulação", "Monte Carlo", "Cadeias", "Animação", "Calculadora", "Teoria" };

        readonly Controle cabecalho, corpo, rodape;
        readonly Rotulo marca, mensagem, atalhos;
        readonly AbasTexto navegacao;
        readonly Segmentado seletorTema;
        readonly Botao botaoRelatorio, botaoSobre;
        readonly Dictionary<string, Aba> abas = new Dictionary<string, Aba>();
        public Aba AbaAtual;

        public JanelaPrincipal()
        {
            Text = Programa.Nome + ", simulador de decaimento radioativo";
            AutoScaleMode = AutoScaleMode.None;
            Font = Tema.Fonte(13);
            KeyPreview = true;
            try
            {
                using (var s = typeof(JanelaPrincipal).Assembly.GetManifestResourceStream("icone.ico"))
                    if (s != null) Icon = new Icon(s);
            }
            catch (Exception)
            {
                // sem ícone
            }

            cabecalho = new Controle { Dock = DockStyle.Top, Height = Tema.Px(61) };
            rodape = new Controle { Dock = DockStyle.Bottom, Height = Tema.Px(30) };
            corpo = new Controle { Dock = DockStyle.Fill };
            Controls.Add(corpo);
            Controls.Add(rodape);
            Controls.Add(cabecalho);

            marca = new Rotulo(Programa.Nome, 20, true) { SemQuebra = true };
            navegacao = new AbasTexto(NomesAbas, Mostrar, 14);
            seletorTema = new Segmentado(new[] { "Papel", "Lousa" }, TrocarTema);
            botaoRelatorio = new Botao("Gerar relatório PDF", GerarRelatorio);
            botaoSobre = new Botao("Sobre", Sobre) { SemBorda = true };
            cabecalho.Controls.AddRange(new Control[] { marca, navegacao, seletorTema, botaoRelatorio, botaoSobre });
            cabecalho.Layout += (s, e) => LayoutCabecalho();
            cabecalho.Paint += (s, e) =>
            {
                using (var p = new Pen(Tema.C("linha"))) e.Graphics.DrawLine(p, 0, cabecalho.Height - 1, cabecalho.Width, cabecalho.Height - 1);
            };

            mensagem = new Rotulo("Pronto.", 12, false, true) { SemQuebra = true };
            atalhos = new Rotulo("Ctrl+Enter executa a aba atual    Ctrl+S salva a figura    F1 abre a teoria", 12, false, true)
            {
                SemQuebra = true,
                DireitaAlinhado = true
            };
            rodape.Controls.Add(mensagem);
            rodape.Controls.Add(atalhos);
            rodape.Layout += (s, e) =>
            {
                int m = Tema.Px(24), w = atalhos.LarguraNatural();
                int h = Tema.Px(18), y = (rodape.Height - h) / 2;
                atalhos.SetBounds(rodape.Width - m - w, y, w, h);
                mensagem.SetBounds(m, y, Math.Max(10, rodape.Width - 3 * m - w), h);
            };

            Tema.P = Preferencias.TemaSalvo == "Lousa" ? Paleta.Lousa : Paleta.Papel;
            seletorTema.Definir(Tema.P.Escura ? "Lousa" : "Papel");
            AplicarCores();
            Geometria();
            Mostrar(NomesAbas[0]);
            Shown += (s, e) => BeginInvoke(new Action(() => abas[NomesAbas[0]].Executar()));
        }

        void Geometria()
        {
            var tela = Screen.PrimaryScreen.WorkingArea;
            MinimumSize = new Size(Math.Min(Tema.Px(1080), tela.Width), Math.Min(Tema.Px(660), tela.Height));
            int w = Tema.Px(1320), h = Tema.Px(840);
            if (w > tela.Width - 20 || h > tela.Height - 20)
            {
                StartPosition = FormStartPosition.Manual;
                Bounds = tela;
                WindowState = FormWindowState.Maximized;
            }
            else
            {
                StartPosition = FormStartPosition.CenterScreen;
                Size = new Size(w, h);
            }
        }

        void LayoutCabecalho()
        {
            int h = cabecalho.Height - 1;
            int x = Tema.Px(24);
            int wMarca = marca.LarguraNatural();
            int hMarca = Tema.Px(28);
            marca.SetBounds(x, (h - hMarca) / 2, wMarca, hMarca);
            x += wMarca + Tema.Px(30);
            navegacao.Location = new Point(x, (h - navegacao.Height) / 2 + Tema.Px(4));
            int direita = cabecalho.Width - Tema.Px(20);
            int wSobre = botaoSobre.LarguraNatural();
            botaoSobre.SetBounds(direita - wSobre, (h - botaoSobre.Height) / 2, wSobre, botaoSobre.Height);
            direita -= wSobre + Tema.Px(6);
            int wRel = botaoRelatorio.LarguraNatural();
            botaoRelatorio.SetBounds(direita - wRel, (h - botaoRelatorio.Height) / 2, wRel, botaoRelatorio.Height);
            direita -= wRel + Tema.Px(12);
            seletorTema.SetBounds(direita - Tema.Px(150), (h - seletorTema.Height) / 2, Tema.Px(150), seletorTema.Height);
        }

        void AplicarCores()
        {
            BackColor = Tema.C("bancada");
            cabecalho.BackColor = Tema.C("painel");
            rodape.BackColor = Tema.C("painel");
            corpo.BackColor = Tema.C("bancada");
        }

        // ------------------------------------------------------------ navegação

        Aba CriarAba(string nome)
        {
            Aba aba;
            if (abas.TryGetValue(nome, out aba)) return aba;
            Cursor = Cursors.WaitCursor;
            switch (nome)
            {
                case "Simulação": aba = new AbaSimulacao(this); break;
                case "Monte Carlo": aba = new AbaMonteCarlo(this); break;
                case "Cadeias": aba = new AbaCadeias(this); break;
                case "Animação": aba = new AbaAnimacao(this); break;
                case "Calculadora": aba = new AbaCalculadora(this); break;
                default: aba = new AbaTeoria(this); break;
            }
            aba.Visible = false;
            aba.Dock = DockStyle.Fill;
            corpo.Controls.Add(aba);
            aba.Iniciar();
            abas[nome] = aba;
            Cursor = Cursors.Default;
            return aba;
        }

        public void Mostrar(string nome)
        {
            var aba = CriarAba(nome);
            if (AbaAtual == aba) return;
            if (AbaAtual != null)
            {
                AbaAtual.AoSair();
                AbaAtual.Visible = false;
            }
            aba.Visible = true;
            aba.BringToFront();
            AbaAtual = aba;
            navegacao.Selecionar(nome);
            aba.AoEntrar();
        }

        public IEnumerable<Aba> AbasCriadas { get { return NomesAbas.Where(abas.ContainsKey).Select(n => abas[n]); } }

        public Aba ObterAba(string nome) { return CriarAba(nome); }

        protected override bool ProcessCmdKey(ref Message msg, Keys tecla)
        {
            switch (tecla)
            {
                case Keys.Control | Keys.Enter:
                case Keys.F5:
                    AbaAtual.Executar();
                    return true;
                case Keys.Control | Keys.S:
                    AbaAtual.SalvarFigura();
                    return true;
                case Keys.Control | Keys.E:
                    AbaAtual.ExportarCsv();
                    return true;
                case Keys.Control | Keys.P:
                    GerarRelatorio();
                    return true;
                case Keys.F1:
                    Mostrar("Teoria");
                    return true;
            }
            for (int i = 0; i < NomesAbas.Length; i++)
            {
                if (tecla == (Keys.Control | (Keys.D1 + i)) || tecla == (Keys.Control | (Keys.NumPad1 + i)))
                {
                    Mostrar(NomesAbas[i]);
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, tecla);
        }

        // ------------------------------------------------------------ serviços para as abas

        public void Status(string texto, string tipo = "info")
        {
            mensagem.CorFixa = tipo == "erro" ? "erro" : tipo == "ok" ? "tinta" : "tinta2";
            mensagem.Text = texto;
            mensagem.Invalidate();
        }

        public string PerguntarArquivo(string titulo, string nome, string filtro)
        {
            using (var d = new SaveFileDialog { Title = titulo, FileName = nome, Filter = filtro, InitialDirectory = Preferencias.PastaInicial(),
                                                 AddExtension = true, OverwritePrompt = true })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return null;
                Preferencias.LembrarPasta(d.FileName);
                return d.FileName;
            }
        }

        // ------------------------------------------------------------ ações globais

        public void TrocarTema(string nome)
        {
            Tema.P = nome == "Lousa" ? Paleta.Lousa : Paleta.Papel;
            seletorTema.Definir(nome);
            AplicarCores();
            AplicarTemaEm(this);
            Preferencias.TemaSalvo = nome;
            Preferencias.Salvar();
        }

        static void AplicarTemaEm(Control c)
        {
            var t = c as ITematico;
            if (t != null) t.AplicarTema();
            foreach (Control filho in c.Controls) AplicarTemaEm(filho);
            c.Invalidate();
        }

        public void GerarRelatorio()
        {
            var secoes = AbasCriadas.Select(a => a.SecaoRelatorio()).Where(s => s != null).ToList();
            if (secoes.Count == 0)
            {
                Status("Execute pelo menos uma simulação antes de gerar o relatório.", "erro");
                return;
            }
            string caminho = PerguntarArquivo("Gerar relatório PDF", "relatorio-decrad.pdf", "Documento PDF (*.pdf)|*.pdf");
            if (caminho == null) return;
            Status("Gerando o relatório...");
            Cursor = Cursors.WaitCursor;
            Update();
            try
            {
                int paginas = Relatorio.Gerar(caminho, secoes);
                Status("Relatório com " + paginas + " páginas salvo em " + caminho, "ok");
                try { Process.Start(caminho); } catch (Exception) { }
            }
            catch (IOException erro)
            {
                Status("Não foi possível salvar o relatório: " + erro.Message, "erro");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        public void Sobre()
        {
            using (var janela = new JanelaSobre()) janela.ShowDialog(this);
        }
    }

    sealed class JanelaSobre : Form
    {
        public JanelaSobre()
        {
            Text = "Sobre o " + Programa.Nome;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Tema.C("painel");
            ClientSize = new Size(Tema.Px(520), Tema.Px(470));
            var pilha = new Pilha { AjustarAltura = false, Dock = DockStyle.Fill, Padding = new Padding(Tema.Px(30), Tema.Px(26), Tema.Px(30), 0) };
            Controls.Add(pilha);
            pilha.Adicionar(new Rotulo(Programa.Nome, 24, true));
            pilha.Adicionar(new Rotulo("Versão " + Programa.Versao, 12.5f, false, true), 2);
            pilha.Adicionar(new Rotulo("Simulador de decaimento radioativo feito como trabalho de Ciência da Computação. " +
                                       "Compara o sorteio estocástico com a solução analítica e com métodos numéricos, " +
                                       "analisa as flutuações estatísticas e simula cadeias de decaimento.", 13), 14);
            var linhas = new[]
            {
                new[] { "Autor", Programa.Autor },
                new[] { "Tecnologias", "C# (.NET Framework 4.8) e Windows Forms, sem bibliotecas externas" },
                new[] { "Tipografia", "B612 (Airbus, Intactile, ENAC), licença SIL OFL" },
                new[] { "Licença", "MIT" }
            };
            bool primeira = true;
            foreach (var l in linhas)
            {
                pilha.Adicionar(new Rotulo(l[0], 12.5f, false, true), primeira ? 18 : 6);
                pilha.Adicionar(new Rotulo(l[1], 12.5f));
                primeira = false;
            }
            pilha.Adicionar(new Rotulo("Atalhos: Ctrl+1 a Ctrl+6 trocam de aba, Ctrl+Enter executa, Ctrl+S salva a figura, " +
                                       "Ctrl+E exporta os dados e Ctrl+P gera o relatório.", 12, false, true), 16);
            var repositorio = new Botao("Abrir o repositório", () => { try { Process.Start(Programa.Repositorio); } catch (Exception) { } });
            var fechar = new Botao("Fechar", Close, true);
            Controls.Add(repositorio);
            Controls.Add(fechar);
            repositorio.BringToFront();
            fechar.BringToFront();
            Layout += (s, e) =>
            {
                int m = Tema.Px(30);
                int wr = repositorio.LarguraNatural();
                repositorio.SetBounds(m, ClientSize.Height - m - repositorio.Height, wr, repositorio.Height);
                fechar.SetBounds(ClientSize.Width - m - Tema.Px(110), ClientSize.Height - m - fechar.Height, Tema.Px(110), fechar.Height);
            };
            AcceptButton = null;
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        }
    }
}
