using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DecRad.Exportacao;
using DecRad.Fisica;
using DecRad.Graficos;

namespace DecRad.Interface.Abas
{
    /// <summary>Grade de núcleos: cheios ainda não decaíram, vazados já decaíram.</summary>
    sealed class TelaAtomos : Controle
    {
        public bool[] Vivo = new bool[0], Recem = new bool[0];
        public bool Destacar = true;

        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Tema.C("papel")); }

        protected override void OnPaint(PaintEventArgs e)
        {
            int n = Vivo.Length;
            if (n == 0 || Width < 20 || Height < 20) return;
            AntiSerrilhado(e.Graphics);
            float largura = Width, altura = Height;
            int colunas = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(n * largura / altura)));
            int linhas = (int)Math.Ceiling(n / (double)colunas);
            float celula = Math.Min(largura / colunas, altura / linhas);
            float raio = celula * 0.34f;
            float x0 = (largura - colunas * celula) / 2, y0 = (altura - linhas * celula) / 2;
            using (var dados = new SolidBrush(Tema.C("dados")))
            using (var destaque = new SolidBrush(Tema.C("destaque")))
            using (var linha = new Pen(Tema.C("linha"), Math.Max(1f, Tema.E)))
            {
                for (int i = 0; i < n; i++)
                {
                    float cx = x0 + (i % colunas + 0.5f) * celula, cy = y0 + (i / colunas + 0.5f) * celula;
                    var r = new RectangleF(cx - raio, cy - raio, 2 * raio, 2 * raio);
                    if (Vivo[i]) e.Graphics.FillEllipse(dados, r);
                    else if (Destacar && Recem[i]) e.Graphics.FillEllipse(destaque, r);
                    else e.Graphics.DrawEllipse(linha, r);
                }
            }
        }
    }

    /// <summary>Aba Animação: cada círculo é um núcleo; a cada passo, cada um decai com probabilidade p.</summary>
    public sealed class AbaAnimacao : Aba
    {
        static readonly string[] Quantidades = { "100", "400", "900", "2.500" };
        Segmentado quantidade;
        Rotulo rotuloP, rotuloVel;
        Deslizante deslizanteP, velocidade;
        CaixaSelecao caixaDestaque;
        Botao botaoIniciar;
        TelaAtomos tela;
        PainelGrafico grafico;
        readonly Timer relogio = new Timer();
        Gerador rng;
        long semente;
        int n, passo;
        int? metade;
        List<int> historico = new List<int>();
        bool rodando;

        public AbaAnimacao(JanelaPrincipal app) : base(app) { }

        public override string Nome { get { return "Animação"; } }
        protected override string ArquivoPadrao { get { return "animacao"; } }

        protected override void Montar()
        {
            var g = NovoGrupo("Núcleos na tela", null, 18);
            quantidade = g.Corpo.Adicionar(new Segmentado(Quantidades, v => Reiniciar()));
            quantidade.Definir("400");

            g = NovoGrupo("Probabilidade de decair em cada passo");
            rotuloP = g.Corpo.Adicionar(new Rotulo("", 13));
            deslizanteP = g.Corpo.Adicionar(new Deslizante(0.01, 0.5, 49, PMudou), 6);
            deslizanteP.Valor = 0.1;

            g = NovoGrupo("Velocidade");
            rotuloVel = g.Corpo.Adicionar(new Rotulo("", 13));
            velocidade = g.Corpo.Adicionar(new Deslizante(1, 30, 29, v => VelocidadeMudou()), 6);
            velocidade.Valor = 6;

            g = NovoGrupo("Aparência");
            caixaDestaque = g.Corpo.Adicionar(new CaixaSelecao("Destacar o último passo", true, () =>
            {
                tela.Destacar = caixaDestaque.Marcado;
                tela.Invalidate();
            }));

            botaoIniciar = Esquerda.Adicionar(new Botao("Iniciar", Alternar, true), 24);
            Esquerda.Adicionar(new Botao("Avançar um passo", UmPasso), 8);
            Esquerda.Adicionar(new Botao("Reiniciar", Reiniciar), 8);
            Esquerda.Adicionar(new Rotulo("Cada círculo é um núcleo. Os cheios ainda não decaíram; os vazados já decaíram.", 12, false, true), 26);

            Acoes.Adicionar(new Botao("Salvar figura do gráfico", SalvarFigura));
            Acoes.Adicionar(new Botao("Exportar dados (CSV)", ExportarCsv), 8);

            Folha.Titulo.Text = "Núcleos decaindo um a um";
            Folha.Grafico.Visible = false;
            tela = new TelaAtomos();
            grafico = new PainelGrafico { Dock = DockStyle.Bottom, Height = Tema.Px(190) };
            tela.Dock = DockStyle.Fill;
            Folha.Area.Controls.Add(tela);
            Folha.Area.Controls.Add(grafico);
            Folha.Modo = "animacao";
            relogio.Tick += (s, e) => Tique();
            PMudou(0.1);
            VelocidadeMudou();
            Reiniciar();
        }

        double Prob { get { return Math.Round(deslizanteP.Valor, 2); } }

        void Reiniciar()
        {
            Pausar();
            n = (int)Fmt.LerNumero(quantidade.Valor, "núcleos", true);
            rng = Gerador.Novo(null, out semente);
            tela.Vivo = Enumerable.Repeat(true, n).ToArray();
            tela.Recem = new bool[n];
            historico = new List<int> { n };
            passo = 0;
            metade = null;
            tela.Invalidate();
            AtualizarGrafico();
            MostrarResultados();
            Folha.FonteTexto.Text = "Fonte: " + FontePadrao(semente);
        }

        void PMudou(double valor)
        {
            rotuloP.Text = "p = " + Fmt.Num(Math.Round(valor, 2), 2);
            if (historico.Count > 1)
            {
                Reiniciar();
                Status("Animação reiniciada com p = " + Fmt.Num(Math.Round(valor, 2), 2) + ".");
            }
            else if (tela != null && n > 0)
            {
                AtualizarGrafico();
                MostrarResultados();
            }
        }

        void VelocidadeMudou()
        {
            int v = (int)Math.Round(velocidade.Valor);
            rotuloVel.Text = v + " passos por segundo";
            relogio.Interval = Math.Max(15, 1000 / Math.Max(1, v));
        }

        void Alternar()
        {
            if (rodando)
            {
                Pausar();
                return;
            }
            if (!tela.Vivo.Any(v => v)) Reiniciar();
            rodando = true;
            botaoIniciar.Text = "Pausar";
            relogio.Start();
        }

        void Pausar()
        {
            rodando = false;
            relogio.Stop();
            if (botaoIniciar != null) botaoIniciar.Text = passo == 0 ? "Iniciar" : "Continuar";
        }

        void Tique()
        {
            if (!rodando) return;
            UmPasso();
            if (!tela.Vivo.Any(v => v))
            {
                Pausar();
                botaoIniciar.Text = "Iniciar de novo";
                Status("Todos os núcleos decaíram em " + passo + " passos.", "ok");
            }
        }

        void UmPasso()
        {
            if (!tela.Vivo.Any(v => v)) return;
            double p = Prob;
            int restantes = 0;
            for (int i = 0; i < n; i++)
            {
                bool decai = rng.Uniforme() < p;
                tela.Recem[i] = tela.Vivo[i] && decai;
                if (decai) tela.Vivo[i] = false;
                if (tela.Vivo[i]) restantes++;
            }
            passo++;
            historico.Add(restantes);
            if (metade == null && restantes <= n / 2.0) metade = passo;
            tela.Invalidate();
            AtualizarGrafico();
            MostrarResultados();
        }

        Func<Paleta, Figura> Desenho()
        {
            var h = historico.ToList();
            int total = n;
            double p = Prob;
            return pal => Figuras.Animacao(h, total, p, pal);
        }

        void AtualizarGrafico()
        {
            grafico.FormatoCursor = (x, y, i) => "passo = " + Fmt.Num(x, 1) + "    restantes = " + Fmt.Num(y, 1);
            grafico.Desenho = Desenho();
        }

        void MostrarResultados()
        {
            double esperado = Mat.LN2 / -Mat.Log1p(-Prob);
            int k = historico.Count;
            int ultimo = k > 1 ? historico[k - 2] - historico[k - 1] : 0;
            int restantes = historico[k - 1];
            Resultados.Definir(new List<KeyValuePair<string, string>>
            {
                Par("Passo", Fmt.Inteiro(passo)),
                Par("Núcleos restantes", Fmt.Inteiro(restantes) + " (" + Fmt.Pct((double)restantes / n) + ")"),
                Par("Decaíram no último passo", Fmt.Inteiro(ultimo)),
                Par("Esperado neste passo", k > 1 ? Fmt.Num(historico[k - 2] * Prob, 1) : "—"),
                Par("Meia-vida esperada", Fmt.Num(esperado, 2) + " passos"),
                Par("Metade atingida no passo", metade.HasValue ? Fmt.Inteiro(metade.Value) : "ainda não")
            });
        }

        public override void Executar() { Alternar(); }

        public override void AoSair() { Pausar(); }

        public override void SalvarFigura()
        {
            string caminho = App.PerguntarArquivo("Salvar gráfico", "animacao.png",
                                                 "Imagem PNG (*.png)|*.png|Vetorial SVG (*.svg)|*.svg|Documento PDF (*.pdf)|*.pdf");
            if (caminho == null) return;
            var t = grafico.TamanhoLogico;
            ExportarFigura.Salvar(caminho, Desenho(), Tema.P, Math.Max(t.Width, 700), Math.Max(t.Height, 300));
            Status("Gráfico salvo em " + caminho, "ok");
        }

        public override DadosCsv DadosCsv()
        {
            if (historico.Count < 2) return null;
            double p = Prob;
            return new DadosCsv
            {
                Cabecalho = new[] { "passo", "restantes", "esperado" },
                Linhas = historico.Select((v, k) => new object[] { k, v, n * Math.Pow(1 - p, k) }).ToList(),
                Metadados = new List<KeyValuePair<string, string>>
                {
                    Par("Núcleos", n.ToString()), Par("p por passo", Fmt.Num(p, 2)), Par("Semente", semente.ToString())
                }
            };
        }
    }
}
