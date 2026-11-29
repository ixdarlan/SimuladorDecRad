using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DecRad.Exportacao;
using DecRad.Fisica;

namespace DecRad.Interface.Abas
{
    /// <summary>Dados para exportar em CSV: cabeçalho, linhas e metadados.</summary>
    public sealed class DadosCsv
    {
        public string[] Cabecalho;
        public List<object[]> Linhas;
        public List<KeyValuePair<string, string>> Metadados;
    }

    /// <summary>Estrutura comum às abas: controles à esquerda, folha no centro e resultados à direita.</summary>
    public abstract class Aba : Controle
    {
        public const int LarguraColuna = 262;
        public const int Padx = 18;

        protected readonly JanelaPrincipal App;
        protected readonly Rolagem RolagemEsquerda;
        protected readonly Pilha Esquerda;
        protected readonly Controle Centro, Direita;
        protected readonly AbasTexto SeletorVista;
        public readonly Folha Folha;
        protected readonly Resultados Resultados;
        protected readonly Pilha Acoes;
        protected string Vista;
        public abstract string Nome { get; }
        protected virtual string[] Vistas { get { return new string[0]; } }
        protected virtual bool ComResultados { get { return true; } }
        protected virtual string ArquivoPadrao { get { return "decrad"; } }

        protected Aba(JanelaPrincipal app)
        {
            App = app;
            Esquerda = new Pilha { Padding = new Padding(Tema.Px(Padx), 0, Tema.Px(Padx), Tema.Px(26)) };
            RolagemEsquerda = new Rolagem(Esquerda);
            Centro = new Controle();
            Folha = new Folha();
            if (Vistas.Length > 0)
            {
                Vista = Vistas[0];
                SeletorVista = new AbasTexto(Vistas, TrocarVista, 13);
                SeletorVista.Selecionar(Vista);
                Centro.Controls.Add(SeletorVista);
            }
            Centro.Controls.Add(Folha);
            Controls.Add(RolagemEsquerda);
            Controls.Add(Centro);
            if (ComResultados)
            {
                Direita = new Controle();
                Resultados = new Resultados();
                Acoes = new Pilha();
                Direita.Controls.Add(Resultados);
                Direita.Controls.Add(Acoes);
                Controls.Add(Direita);
            }
            AplicarTema();
        }

        /// <summary>Chamado pela janela logo depois de criar a aba.</summary>
        public void Iniciar()
        {
            Montar();
            PerformLayout();
        }

        public override void AplicarTema()
        {
            RolagemEsquerda.BackColor = Tema.C("painel");
            Centro.BackColor = Tema.C("bancada");
            if (Direita != null) Direita.BackColor = Tema.C("painel");
            BackColor = Tema.C("bancada");
            base.AplicarTema();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            int le = Tema.Px(LarguraColuna + 2 * Padx) + RolagemEsquerda.LarguraBarra;
            int ld = ComResultados ? Tema.Px(246) : 0;
            RolagemEsquerda.SetBounds(0, 0, le, Height);
            if (Direita != null)
            {
                Direita.SetBounds(Width - ld, 0, ld, Height);
                int m = Tema.Px(20);
                int hAcoes = Acoes.AlturaConteudo(ld - 2 * m);
                Acoes.SetBounds(m, Height - m - hAcoes, ld - 2 * m, hAcoes);
                Resultados.SetBounds(m, m, ld - 2 * m, Resultados.AlturaConteudo(ld - 2 * m));
            }
            Centro.SetBounds(le, 0, Math.Max(100, Width - le - ld), Height);
            int px = Tema.Px(18);
            int y = Tema.Px(10);
            if (SeletorVista != null)
            {
                SeletorVista.Location = new Point(px, y);
                y += SeletorVista.Height + Tema.Px(6);
            }
            Folha.SetBounds(px, y, Math.Max(50, Centro.Width - 2 * px), Math.Max(50, Centro.Height - y - Tema.Px(18)));
        }

        // ------------------------------------------------------------ a implementar nas abas
        protected abstract void Montar();
        public virtual void Executar() { }
        protected virtual void DesenharVista() { }
        public virtual DadosCsv DadosCsv() { return null; }
        public virtual Secao SecaoRelatorio() { return null; }
        public virtual void AoEntrar() { }
        public virtual void AoSair() { }

        // ------------------------------------------------------------ comum
        protected Grupo NovoGrupo(string titulo, string descricao = null, int espaco = 20)
        {
            return Esquerda.Adicionar(new Grupo(titulo, descricao), espaco);
        }

        protected Botao BotaoPrincipal(string texto, Action acao)
        {
            var b = Esquerda.Adicionar(new Botao(texto, acao, true), 22);
            b.Margin = new Padding(0, Tema.Px(22), 0, Tema.Px(0));
            return b;
        }

        void TrocarVista(string vista)
        {
            Vista = vista;
            DesenharVista();
        }

        protected void AcoesPadrao(bool csv = true)
        {
            Acoes.Adicionar(new Botao("Salvar figura", SalvarFigura));
            if (csv) Acoes.Adicionar(new Botao("Exportar dados (CSV)", ExportarCsv), 8);
        }

        public static string FontePadrao(long? semente = null)
        {
            string texto = "elaborado no " + Programa.Nome + " em " + DateTime.Now.ToString("dd/MM/yyyy");
            if (semente.HasValue) texto += ", semente " + semente.Value;
            return texto + ".";
        }

        protected static KeyValuePair<string, string> Par(string a, string b) { return new KeyValuePair<string, string>(a, b); }

        protected void Status(string texto, string tipo = "info") { App.Status(texto, tipo); }

        /// <summary>Roda uma ação mostrando erros de entrada na barra de status.</summary>
        protected bool Tentar(Action acao)
        {
            try
            {
                acao();
                return true;
            }
            catch (ErroEntrada erro)
            {
                Status(erro.Message, "erro");
                return false;
            }
        }

        public virtual void SalvarFigura()
        {
            if (Folha.Modo != "figura" || Folha.Grafico.Desenho == null)
            {
                Status("Abra uma vista com gráfico para salvar a figura.", "erro");
                return;
            }
            string caminho = App.PerguntarArquivo("Salvar figura", ArquivoPadrao + ".png",
                                                 "Imagem PNG (*.png)|*.png|Vetorial SVG (*.svg)|*.svg|Documento PDF (*.pdf)|*.pdf");
            if (caminho == null) return;
            Folha.Salvar(caminho);
            Status("Figura salva em " + caminho, "ok");
        }

        public void ExportarCsv()
        {
            var dados = DadosCsv();
            if (dados == null)
            {
                Status("Execute a simulação antes de exportar os dados.", "erro");
                return;
            }
            string caminho = App.PerguntarArquivo("Exportar dados", ArquivoPadrao + ".csv", "Planilha CSV (*.csv)|*.csv");
            if (caminho == null) return;
            Csv.Salvar(caminho, dados.Cabecalho, dados.Linhas, dados.Metadados);
            Status("Dados exportados para " + caminho, "ok");
        }

        /// <summary>Índices espaçados para as tabelas do relatório (como np.linspace(...).astype(int)).</summary>
        protected static IEnumerable<int> Indices(int total, int? maximo)
        {
            if (maximo == null || total <= maximo.Value) return Enumerable.Range(0, total);
            return Enumerable.Range(0, maximo.Value).Select(i => (int)(i * (total - 1.0) / (maximo.Value - 1))).Distinct();
        }
    }
}
