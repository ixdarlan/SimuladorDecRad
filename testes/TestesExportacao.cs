using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DecRad.Exportacao;
using DecRad.Fisica;
using DecRad.Graficos;

namespace DecRad.Testes
{
    public static class TestesExportacao
    {
        static string Pasta()
        {
            string pasta = Environment.GetEnvironmentVariable("DECRAD_SAIDA_TESTES");
            if (string.IsNullOrEmpty(pasta)) pasta = Path.Combine(Path.GetTempPath(), "decrad-testes");
            Directory.CreateDirectory(pasta);
            return pasta;
        }

        public static void TesteCsvAbreNoExcelBrasileiro()
        {
            string caminho = Path.Combine(Pasta(), "dados.csv");
            Csv.Salvar(caminho, new[] { "t", "N" }, new List<object[]> { new object[] { 0.5, 10L }, new object[] { 1.25, 7L } },
                       new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("Semente", "42") });
            byte[] bytes = File.ReadAllBytes(caminho);
            Afirmar.Verdade(bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "sem BOM UTF-8");
            string[] linhas = File.ReadAllLines(caminho, Encoding.UTF8);
            Afirmar.Igual("Semente;42", linhas[0]);
            Afirmar.Igual("1,25;7", linhas[linhas.Length - 1]);
        }

        public static void TesteFontesEmbutidas()
        {
            foreach (string f in Fontes.Arquivos) Afirmar.Verdade(Fontes.Bytes(f) != null, "falta a fonte " + f);
            var ttf = new FonteTtf(Fontes.Bytes("B612-Regular.ttf"), "B612-Regular");
            foreach (char c in "λΔ½₀⁻¹²±×√→−çãé") Afirmar.Verdade(ttf.Tem(c), "a B612 deveria ter " + c);
            Afirmar.Verdade(ttf.Largura("DecRad", 10) > 20);
        }

        public static void TesteRelatorioPdfTemPaginas()
        {
            var r = Decaimento.Simular(new Configuracao(1000, 5.0, 25.0, 50, "d", 1));
            var secao = new Secao { Titulo = "Teste" };
            secao.Texto.Add("Parágrafo com λ e N₀ para testar as fontes.");
            secao.Parametros.Add(new KeyValuePair<string, string>("N₀", "1.000"));
            secao.Resultados.Add(new KeyValuePair<string, string>("t½", "5 dias"));
            secao.Figuras.Add(new FiguraRelatorio("Curva", "teste.",
                p => Figuras.SimulacaoN(r, p, new[] { "estocastico", "analitico", "euler" }, false)));
            secao.Tabelas.Add(new TabelaRelatorio("Dados", "teste.", new[] { "t", "N" },
                Enumerable.Repeat(new[] { "0", "1000" }, 60).ToList()));
            string caminho = Path.Combine(Pasta(), "relatorio.pdf");
            int paginas = Relatorio.Gerar(caminho, new[] { secao });
            Afirmar.Verdade(paginas >= 3, "páginas: " + paginas);
            byte[] cab = File.ReadAllBytes(caminho).Take(5).ToArray();
            Afirmar.Igual("%PDF-", Encoding.ASCII.GetString(cab));
        }

        public static void TesteTodasAsFigurasSaoDesenhadas()
        {
            string pasta = Pasta();
            var r = Decaimento.Simular(new Configuracao(10000, 5730, 28650, 50, "a", 239745));
            var mc = MonteCarlo.Executar(new Configuracao(1000, 8.0252, 40, 80, "d", 3), 500);
            var esc = MonteCarlo.Escala(8.0252, mc.T[16], 500, 3);
            var cad = Cadeias.Simular(new ConfigCadeia(100000, 65.976, 6.0067, 0.876, 120, 480, "h", 704729));
            var nomes = new[] { "Mo-99", "Tc-99m", "Tc-99" };
            var calc = Calculadora.Idade(25, 0.5, 5730, "a", 40);
            var todos = new[] { "estocastico", "analitico", "euler", "rk4" };
            var figuras = new Dictionary<string, Func<Paleta, Figura>>
            {
                { "sim-n", p => Figuras.SimulacaoN(r, p, new[] { "estocastico", "analitico", "euler" }, false) },
                { "sim-n-log", p => Figuras.SimulacaoN(r, p, todos, true) },
                { "sim-atividade", p => Figuras.SimulacaoAtividade(r, p, false) },
                { "sim-linearizacao", p => Figuras.SimulacaoLinearizacao(r, p) },
                { "sim-erro", p => Figuras.SimulacaoErro(r, p) },
                { "mc-envelope", p => Figuras.McEnvelope(mc, p, false) },
                { "mc-meias-vidas", p => Figuras.McMeiasVidas(mc, p) },
                { "mc-distribuicao", p => Figuras.McDistribuicao(mc, 16, p) },
                { "mc-distribuicao-pequena", p => Figuras.McDistribuicao(mc, 79, p) },
                { "mc-escala", p => Figuras.McEscala(esc, p) },
                { "cad-populacoes", p => Figuras.CadeiaPopulacoes(cad, p, nomes, new[] { "analitico", "estocastico", "rk4" }, false) },
                { "cad-atividades", p => Figuras.CadeiaAtividades(cad, p, nomes, new[] { "analitico", "estocastico" }, false) },
                { "cad-razao", p => Figuras.CadeiaRazao(cad, p, nomes) },
                { "calculo", p => Figuras.Calculo(calc, p) },
                { "animacao", p => Figuras.Animacao(new List<int> { 400, 362, 330, 296, 260 }, 400, 0.1, p) },
            };
            foreach (var par in figuras)
            {
                ExportarFigura.Salvar(Path.Combine(pasta, par.Key + ".png"), par.Value, Paleta.Papel, 700, 460);
                Afirmar.Verdade(new FileInfo(Path.Combine(pasta, par.Key + ".png")).Length > 5000, par.Key);
            }
            ExportarFigura.Salvar(Path.Combine(pasta, "cad-atividades-lousa.png"), figuras["cad-atividades"], Paleta.Lousa, 700, 460);
            ExportarFigura.Salvar(Path.Combine(pasta, "sim-n.svg"), figuras["sim-n"], Paleta.Papel, 700, 460);
            ExportarFigura.Salvar(Path.Combine(pasta, "sim-n.pdf"), figuras["sim-n"], Paleta.Papel, 700, 460);
            Afirmar.Verdade(File.ReadAllText(Path.Combine(pasta, "sim-n.svg")).Contains("<svg"));
        }
    }
}
