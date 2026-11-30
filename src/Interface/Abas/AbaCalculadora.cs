using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using DecRad.Exportacao;
using DecRad.Fisica;
using DecRad.Graficos;

namespace DecRad.Interface.Abas
{
    /// <summary>Aba Calculadora: datação, quantidade restante, meia-vida e atividade de uma massa.</summary>
    public sealed class AbaCalculadora : Aba
    {
        static readonly string[][] Modos =
        {
            new[] { "idade", "Idade de uma amostra (datação)" },
            new[] { "restante", "Quantidade restante após um tempo" },
            new[] { "meia_vida", "Meia-vida a partir de duas medidas" },
            new[] { "atividade", "Atividade de uma massa do isótopo" }
        };

        Calculo calculo;
        string modo = "idade";
        readonly List<Opcao> opcoes = new List<Opcao>();
        Grupo grupoIso, grupoDados;
        SeletorIsotopo seletor;
        readonly Dictionary<string, Campo> campos = new Dictionary<string, Campo>();

        public AbaCalculadora(JanelaPrincipal app) : base(app) { }

        public override string Nome { get { return "Calculadora"; } }
        protected override string ArquivoPadrao { get { return "calculo"; } }

        protected override void Montar()
        {
            var g = NovoGrupo("O que calcular", null, 18);
            foreach (var m in Modos)
            {
                var o = g.Corpo.Adicionar(new Opcao(m[0], m[1]), 2);
                o.Escolhida += ModoEscolhido;
                opcoes.Add(o);
            }
            grupoIso = NovoGrupo("Isótopo");
            seletor = grupoIso.Corpo.Adicionar(new SeletorIsotopo(IsotopoEscolhido, "C-14"));
            grupoDados = NovoGrupo("Dados");
            BotaoPrincipal("Calcular", Executar);
            Acoes.Adicionar(new Botao("Salvar figura", SalvarFigura));
            Acoes.Adicionar(new Botao("Copiar desenvolvimento", Copiar), 8);
            Resultados.Vazio.Text = "O resultado aparece aqui.";
            ModoEscolhido("idade");
        }

        Campo NovoCampo(string chave, string titulo, string valor, string unidade = null, string dica = null)
        {
            var c = grupoDados.Corpo.Adicionar(new Campo(titulo, valor, unidade, dica, null, Executar));
            c.Margin = new Padding(0, 0, 0, Tema.Px(10));
            campos[chave] = c;
            return c;
        }

        void ModoEscolhido(string chave)
        {
            modo = chave;
            foreach (var o in opcoes) o.Marcada = o.Chave == chave;
            var corpo = grupoDados.Corpo;
            corpo.SuspendLayout();
            while (corpo.Controls.Count > 0)
            {
                var c = corpo.Controls[0];
                corpo.Controls.RemoveAt(0);
                c.Dispose();
            }
            campos.Clear();
            var iso = seletor.Iso ?? Catalogo.Isotopos["C-14"];
            Esquerda.Exibir(grupoIso, modo != "meia_vida");
            if (modo == "idade")
            {
                NovoCampo("fracao", "Fração restante do isótopo (%)", "25", null, "Quanto ainda resta em relação a uma amostra atual (N/N₀ × 100).");
                NovoCampo("sigma_f", "Incerteza da fração (pontos percentuais)", "0,5");
                NovoCampo("t12", "Meia-vida", Fmt.Entrada(iso.MeiaVida), iso.Unidade);
                NovoCampo("sigma_t12", "Incerteza da meia-vida", iso.Chave == "C-14" ? "40" : "0", null, "Para o carbono-14, 5.730 ± 40 anos.");
            }
            else if (modo == "restante")
            {
                NovoCampo("n0", "Quantidade inicial", "100", null, "Em qualquer unidade: gramas, núcleos, becquerels.");
                NovoCampo("tempo", "Tempo decorrido", Fmt.Entrada(2 * iso.MeiaVida), iso.Unidade);
                NovoCampo("t12", "Meia-vida", Fmt.Entrada(iso.MeiaVida), iso.Unidade);
            }
            else if (modo == "meia_vida")
            {
                NovoCampo("n0", "Quantidade medida no início", "1000");
                NovoCampo("n", "Quantidade medida depois", "250");
                NovoCampo("tempo", "Tempo entre as medidas", "16", "d");
            }
            else
            {
                NovoCampo("massa", "Massa da amostra (g)", "1", null, "A massa molar é aproximada pelo número de massa do isótopo.");
                if (seletor.Iso == null) seletor.Selecionar(Catalogo.Isotopos["Ra-226"]);
            }
            corpo.ResumeLayout();
            corpo.PerformLayout();
            Executar();
        }

        void IsotopoEscolhido(Isotopo iso)
        {
            if (iso == null)
            {
                if (modo == "atividade") Status("Para calcular a atividade de uma massa, escolha um isótopo da lista.", "erro");
                return;
            }
            Campo c;
            if (campos.TryGetValue("t12", out c))
            {
                c.Definir(Fmt.Entrada(iso.MeiaVida));
                c.DefinirUnidade(iso.Unidade);
            }
            if (campos.TryGetValue("sigma_t12", out c)) c.Definir(iso.Chave == "C-14" ? "40" : "0");
            if (modo == "restante" && campos.TryGetValue("tempo", out c))
            {
                c.Definir(Fmt.Entrada(2 * iso.MeiaVida));
                c.DefinirUnidade(iso.Unidade);
            }
            Executar();
        }

        double Num(string chave, string nome) { return campos[chave].Valor(nome); }

        public override void Executar()
        {
            Calculo c = null;
            bool ok = Tentar(() =>
            {
                if (modo == "idade")
                    c = Calculadora.Idade(Num("fracao", "fração restante"), Num("sigma_f", "incerteza"), Num("t12", "meia-vida"),
                                          campos["t12"].Unidade, Num("sigma_t12", "incerteza da meia-vida"));
                else if (modo == "restante")
                    c = Calculadora.Restante(Num("n0", "quantidade inicial"), Num("tempo", "tempo"), campos["tempo"].Unidade,
                                             Num("t12", "meia-vida"), campos["t12"].Unidade);
                else if (modo == "meia_vida")
                    c = Calculadora.MeiaVida(Num("n0", "quantidade inicial"), Num("n", "quantidade final"), Num("tempo", "tempo"),
                                             campos["tempo"].Unidade);
                else
                {
                    if (seletor.Iso == null) throw new ErroEntrada("Escolha um isótopo da lista para calcular a atividade.");
                    c = Calculadora.Atividade(Num("massa", "massa"), seletor.Iso);
                }
            });
            if (!ok) return;
            calculo = c;
            Resultados.Definir(c.Extras, c.Resultado);
            DesenharVista();
            Status(c.Titulo + ": " + c.Resultado, "ok");
        }

        string Titulo()
        {
            var iso = seletor.Iso;
            if (modo == "meia_vida") return "Curva de decaimento compatível com as duas medidas";
            string nome = iso != null ? iso.NomeMinusculo : "isótopo personalizado";
            if (modo == "atividade") return "Atividade de " + Fmt.Auto(Num("massa", "massa")) + " g de " + nome + " ao longo do tempo";
            return "Fração restante de " + nome + " em função do tempo";
        }

        protected override void DesenharVista()
        {
            var c = calculo;
            if (c == null) return;
            Folha.Figura(p => Figuras.Calculo(c, p), Titulo(), FontePadrao(), (x, y, i) => "x = " + Fmt.Auto(x) + "    y = " + Fmt.Auto(y));
            Folha.TextoExtra(c.Desenvolvimento);
        }

        void Copiar()
        {
            if (calculo == null) return;
            string texto = calculo.Titulo + ": " + calculo.Resultado + "\r\n" +
                           string.Join("\r\n", calculo.Desenvolvimento.Select((l, i) => (i + 1) + ". " + l));
            Clipboard.SetText(texto);
            Status("Desenvolvimento copiado para a área de transferência.", "ok");
        }

        public override Secao SecaoRelatorio()
        {
            var c = calculo;
            if (c == null) return null;
            var secao = new Secao { Titulo = "Calculadora: " + c.Titulo.ToLower() };
            secao.Texto.AddRange(c.Desenvolvimento.Select((l, i) => (i + 1) + ". " + l));
            secao.Resultados.Add(Par("Resultado", c.Resultado));
            secao.Resultados.AddRange(c.Extras);
            secao.Figuras.Add(new FiguraRelatorio(Titulo(), FontePadrao(), p => Figuras.Calculo(c, p), 8.5f));
            return secao;
        }
    }
}
