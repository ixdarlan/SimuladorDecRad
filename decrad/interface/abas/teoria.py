"""Aba Teoria: o texto de fundamentação, com fórmulas em STIX e referências no padrão ABNT."""
from __future__ import annotations

import base64
import io
import tkinter as tk

import customtkinter as ctk
from matplotlib.figure import Figure

from ...graficos import estilo
from .. import tema
from ..tema import FAMILIA, FAMILIA_TEXTO, cor, fonte_tk, paleta, px
from ..widgets import LARGURA_COLUNA, Grupo
from .base import PADX, Aba

# Cada bloco: (tipo, conteúdo). Tipos: h (seção), p (parágrafo), f (fórmula), l (item), r (referência), cores.
CONTEUDO: list[tuple[str, str]] = [
    ("h", "1 O que é o decaimento radioativo"),
    ("p", "Alguns núcleos atômicos são instáveis. Com o tempo eles emitem radiação e se transformam em outros "
          "núcleos. Os modos mais comuns são o decaimento alfa, em que o núcleo emite um núcleo de hélio-4; o beta "
          "menos, em que um nêutron vira próton e são emitidos um elétron e um antineutrino; o beta mais e a captura "
          "eletrônica, em que um próton vira nêutron; e a transição isomérica, em que um núcleo excitado libera "
          "energia na forma de raio gama."),
    ("p", "Não há como prever quando um núcleo específico vai decair. O que se conhece é a probabilidade de decair "
          "por unidade de tempo, chamada constante de decaimento λ. Ela depende apenas do nuclídeo, não da idade "
          "do núcleo, da temperatura nem da quantidade de material."),
    ("h", "2 Lei do decaimento"),
    ("p", "Numa amostra com N núcleos, o número de decaimentos por unidade de tempo é proporcional a N:"),
    ("f", r"\frac{dN}{dt} = -\lambda N"),
    ("p", "Resolvendo com a condição inicial N(0) = N₀, chega-se à lei exponencial:"),
    ("f", r"N(t) = N_0\, e^{-\lambda t}"),
    ("h", "3 Meia-vida e vida média"),
    ("p", "A meia-vida t½ é o tempo para metade dos núcleos decair. Ela se relaciona com λ por"),
    ("f", r"t_{1/2} = \frac{\ln 2}{\lambda} \approx \frac{0{,}693}{\lambda}"),
    ("p", "Depois de n meias-vidas resta a fração (1/2)ⁿ da amostra, o que dá outra forma útil da lei:"),
    ("f", r"N(t) = N_0 \left(\frac{1}{2}\right)^{t/t_{1/2}}"),
    ("p", "A vida média τ = 1/λ é o tempo médio que um núcleo existe antes de decair. Ela é cerca de 44 % maior "
          "que a meia-vida."),
    ("h", "4 Atividade"),
    ("p", "A atividade é o número de decaimentos por segundo. No SI, a unidade é o becquerel "
          "(1 Bq = 1 decaimento por segundo). A unidade antiga, o curie, vale 3,7 × 10¹⁰ Bq e foi escolhida por "
          "ser próxima da atividade de 1 g de rádio-226, conta que pode ser conferida na aba Calculadora."),
    ("f", r"A(t) = \lambda N(t) = A_0\, e^{-\lambda t}"),
    ("h", "5 Natureza estatística"),
    ("p", "Cada núcleo sobrevive a um intervalo Δt com probabilidade e^(−λΔt), independentemente dos outros e do "
          "que aconteceu antes. Por isso, partindo de N_k núcleos, o número de sobreviventes depois de um passo "
          "segue uma distribuição binomial:"),
    ("f", r"N_{k+1} \sim \mathrm{Binomial}\left(N_k,\; e^{-\lambda \Delta t}\right)"),
    ("p", "Essa é a regra da simulação estocástica do DecRad. Ela é exata para qualquer tamanho de passo, porque "
          "o decaimento não tem memória: a chance de sobreviver ao próximo intervalo não depende de quanto tempo o "
          "núcleo já existe. Depois de um tempo t, com q = e^(−λt), a média e a variância são"),
    ("f", r"\mathrm{E}[N(t)] = N_0\, q \qquad \mathrm{Var}[N(t)] = N_0\, q\,(1-q)"),
    ("p", "e o desvio relativo cai com a raiz quadrada do tamanho da amostra:"),
    ("f", r"\frac{\sigma_N}{\mathrm{E}[N]} = \sqrt{\frac{1-q}{N_0\, q}}"),
    ("p", "É por isso que amostras pequenas parecem irregulares e amostras macroscópicas seguem a curva "
          "exponencial quase sem desvio. A aba Monte Carlo mede esse efeito diretamente."),
    ("h", "6 Método de Monte Carlo"),
    ("p", "O método de Monte Carlo consiste em repetir muitas vezes um experimento aleatório e estudar a "
          "distribuição dos resultados (METROPOLIS; ULAM, 1949). Com R repetições e desvio-padrão s entre elas, a "
          "média tem erro padrão s/√R, e o intervalo de 95 % de confiança é a média ± 1,96·s/√R. Em cerca de uma "
          "a cada vinte execuções o valor verdadeiro fica fora desse intervalo, e isso é o esperado."),
    ("h", "7 Estimando λ a partir dos dados"),
    ("p", "Aplicando o logaritmo, a lei do decaimento vira uma reta cuja inclinação é −λ:"),
    ("f", r"\ln N = \ln N_0 - \lambda t"),
    ("p", "O DecRad ajusta essa reta por mínimos quadrados. Como a variância de ln N é aproximadamente "
          "proporcional a 1/N, cada ponto recebe peso N, e pontos com N = 0 são descartados. É o mesmo "
          "procedimento de marcar os dados em papel monolog e medir a inclinação; por isso a grade do gráfico em "
          "escala logarítmica imita esse papel. Como os pontos de uma mesma trajetória são correlacionados, a "
          "incerteza dada pelo ajuste subestima a dispersão real, que é medida na aba Monte Carlo. Com muitas "
          "repetições também aparece um viés pequeno, da ordem de 0,3 %: como o peso de cada ponto é o próprio N "
          "sorteado, pontos que ficaram acima da média pesam um pouco mais."),
    ("h", "8 Métodos numéricos"),
    ("p", "A equação dN/dt = −λN tem solução exata, o que permite medir o erro de métodos numéricos que seriam "
          "usados em problemas sem solução analítica. O método de Euler explícito usa a inclinação no início do "
          "passo e tem erro global proporcional a Δt:"),
    ("f", r"N_{k+1} = N_k\,(1 - \lambda\,\Delta t)"),
    ("p", "Se λΔt > 1, o fator fica negativo e o método produz populações negativas; se λΔt > 2, a solução "
          "oscila com amplitude crescente (instabilidade numérica). O método de Runge–Kutta de 4ª ordem combina "
          "quatro inclinações por passo e tem erro global proporcional a Δt⁴. Nesta equação ele equivale a "
          "multiplicar N por um polinômio em h = λΔt:"),
    ("f", r"N_{k+1} = N_k\left(1 - h + \frac{h^2}{2} - \frac{h^3}{6} + \frac{h^4}{24}\right)"),
    ("p", "Na prática, dividir o passo por dois reduz o erro do Euler pela metade e o do Runge–Kutta por "
          "dezesseis, comportamento verificado nos testes automáticos do programa (BURDEN; FAIRES, 2008)."),
    ("h", "9 Cadeias de decaimento"),
    ("p", "Quando o produto também é radioativo, temos uma cadeia A → B → C. Se uma fração b dos decaimentos de A "
          "produz B (razão de ramificação), as populações obedecem a"),
    ("f", r"\frac{dN_A}{dt} = -\lambda_A N_A, \qquad \frac{dN_B}{dt} = b\,\lambda_A N_A - \lambda_B N_B"),
    ("p", "Com N_B(0) = 0, a solução encontrada por Bateman (1910) é"),
    ("f", r"N_B(t) = \frac{b\,\lambda_A N_{A,0}}{\lambda_B - \lambda_A}\left(e^{-\lambda_A t} - e^{-\lambda_B t}\right)"),
    ("p", "e a população do filho é máxima no instante"),
    ("f", r"t_{\max} = \frac{\ln(\lambda_B / \lambda_A)}{\lambda_B - \lambda_A}"),
    ("p", "O comportamento depois desse máximo depende da razão entre as meias-vidas:"),
    ("l", "Equilíbrio secular: o pai vive muito mais que o filho (no programa, pelo menos 100 vezes). As "
          "atividades ficam iguais, a menos do fator b. Exemplo: estrôncio-90 e ítrio-90."),
    ("l", "Equilíbrio transiente: o pai vive mais, mas na mesma ordem de grandeza. A razão entre as atividades "
          "tende a b·λB/(λB − λA). Exemplo: molibdênio-99 e tecnécio-99m, base dos geradores usados em hospitais."),
    ("l", "Sem equilíbrio: o filho vive mais que o pai. O pai se esgota e o filho passa a decair no próprio "
          "ritmo. Exemplo: bismuto-210 e polônio-210."),
    ("p", "Na simulação estocástica da cadeia, cada núcleo do pai termina o passo como pai, filho ou produto "
          "final com probabilidades calculadas a partir das equações acima, sorteadas por uma distribuição "
          "multinomial. Assim o sorteio continua exato mesmo com passos longos."),
    ("h", "10 Datação radiométrica"),
    ("p", "Medindo a fração restante N/N₀ de um isótopo, isola-se o tempo decorrido:"),
    ("f", r"t = \frac{t_{1/2}}{\ln 2}\,\ln\frac{N_0}{N}"),
    ("p", "No carbono-14, N₀ vem da proporção do isótopo na atmosfera, mantida pelos raios cósmicos. Enquanto o "
          "organismo vive, troca carbono com o ambiente; depois da morte, a fração decai com meia-vida de cerca "
          "de 5.730 anos. A incerteza da idade é obtida por propagação: σt = σf / (λf), somada em quadratura à "
          "contribuição da incerteza da meia-vida. Na pesquisa real, as idades de radiocarbono ainda são "
          "calibradas por curvas como a IntCal20, porque a produção de carbono-14 variou ao longo do tempo "
          "(REIMER et al., 2020)."),
    ("h", "11 Cores das células de isótopos"),
    ("p", "As células que identificam cada isótopo seguem a convenção da Carta de Nuclídeos de Karlsruhe, a "
          "tabela de parede usada em laboratórios de física nuclear:"),
    ("cores", ""),
    ("h", "Referências"),
    ("r", "BATEMAN, H. The solution of a system of differential equations occurring in the theory of radioactive "
          "transformations. Proceedings of the Cambridge Philosophical Society, v. 15, p. 423-427, 1910."),
    ("r", "BURDEN, R. L.; FAIRES, J. D. Análise numérica. São Paulo: Cengage Learning, 2008."),
    ("r", "HALLIDAY, D.; RESNICK, R.; WALKER, J. Fundamentos de física: óptica e física moderna. 10. ed. "
          "Rio de Janeiro: LTC, 2016. v. 4."),
    ("r", "KRANE, K. S. Introductory nuclear physics. New York: John Wiley & Sons, 1988."),
    ("r", "METROPOLIS, N.; ULAM, S. The Monte Carlo method. Journal of the American Statistical Association, "
          "v. 44, n. 247, p. 335-341, 1949."),
    ("r", "NATIONAL NUCLEAR DATA CENTER. NuDat 3: nuclear structure and decay data. Upton: Brookhaven National "
          "Laboratory. Disponível em: https://www.nndc.bnl.gov/nudat3/."),
    ("r", "REIMER, P. J. et al. The IntCal20 Northern Hemisphere radiocarbon age calibration curve (0-55 cal kBP). "
          "Radiocarbon, v. 62, n. 4, p. 725-757, 2020."),
    ("r", "TIPLER, P. A.; LLEWELLYN, R. A. Física moderna. 6. ed. Rio de Janeiro: LTC, 2014."),
]

CORES_MODOS = [("alfa", "α, decaimento alfa: amarelo"), ("beta-", "β⁻, decaimento beta menos: azul"),
               ("beta+", "β⁺ ou captura eletrônica: vermelho"), ("ti", "TI, transição isomérica: branco"),
               ("estavel", "estável: preto")]


class AbaTeoria(Aba):
    nome = "Teoria"
    vistas: list[str] = []
    com_resultados = False

    def montar(self) -> None:
        g = Grupo(self.esquerda, "Seções")
        g.pack(fill="x", padx=PADX, pady=(18, 0))
        self.marcas = {}
        for i, (tipo, texto) in enumerate(CONTEUDO):
            if tipo == "h":
                marca = f"secao{i}"
                self.marcas[texto] = marca
                b = ctk.CTkButton(g.corpo, text=texto, anchor="w", fg_color="transparent", hover_color=cor("controle"),
                                  text_color=cor("tinta"), font=tema.fonte(13), height=30, corner_radius=6,
                                  width=LARGURA_COLUNA, command=lambda m=marca: self.ir(m))
                b.pack(fill="x")

        self.folha.titulo.configure(text="Fundamentos do decaimento radioativo")
        self.folha.fonte.configure(text="Fonte: elaborado pelo autor a partir das referências listadas no fim do texto.")
        self.texto = tk.Text(self.folha.area, wrap="word", relief="flat", bd=0, highlightthickness=0,
                             cursor="arrow", pady=px(10))
        barra = ctk.CTkScrollbar(self.folha.area, command=self.texto.yview, button_color=cor("linha"),
                                 button_hover_color=cor("tinta2"), fg_color="transparent")
        self.texto.configure(yscrollcommand=barra.set)
        barra.pack(side="right", fill="y")
        self.texto.pack(side="left", fill="both", expand=True)
        self.texto.bind("<Configure>", self._margens)
        self._imagens: list[tk.PhotoImage] = []
        self._cache: dict[tuple, tk.PhotoImage] = {}
        self._escrever()

    def _margens(self, evento=None) -> None:
        largura = self.texto.winfo_width()
        coluna = px(660)
        self.texto.configure(padx=max(px(26), (largura - coluna) // 2))

    def _formula(self, latex: str) -> tk.PhotoImage:
        p = paleta()
        chave = (latex, p["tinta"], tema.ESCALA)
        if chave not in self._cache:
            fig = Figure(figsize=(1, 1))
            fig.text(0, 0, f"${latex}$", fontsize=16, color=p["tinta"], math_fontfamily="stix")
            buffer = io.BytesIO()
            fig.savefig(buffer, format="png", dpi=100 * tema.ESCALA, transparent=True, bbox_inches="tight",
                        pad_inches=0.06)
            self._cache[chave] = tk.PhotoImage(data=base64.b64encode(buffer.getvalue()), master=self)
        return self._cache[chave]

    def _quadrado(self, modo: str) -> tk.PhotoImage:
        lado = px(15)
        imagem = tk.PhotoImage(width=lado, height=lado, master=self)
        fundo, _ = estilo.KARLSRUHE[modo]
        imagem.put(paleta()["tinta"], to=(0, 0, lado, lado))
        imagem.put(fundo, to=(1, 1, lado - 1, lado - 1))
        self._imagens.append(imagem)
        return imagem

    def _escrever(self) -> None:
        p = paleta()
        t = self.texto
        posicao = t.yview()[0] if t.get("1.0", "end").strip() else 0.0
        t.configure(state="normal", bg=p["papel"], fg=p["tinta"], selectbackground=p["selecao"],
                    inactiveselectbackground=p["selecao"])
        t.delete("1.0", "end")
        self._imagens.clear()
        corpo = fonte_tk(16.5, familia=FAMILIA_TEXTO)
        t.tag_configure("h", font=fonte_tk(17, True, FAMILIA), foreground=p["tinta"], spacing1=px(26), spacing3=px(8))
        t.tag_configure("p", font=corpo, foreground=p["tinta"], spacing2=px(2), spacing3=px(12))
        t.tag_configure("f", justify="center", spacing1=px(2), spacing3=px(14))
        t.tag_configure("l", font=corpo, foreground=p["tinta"], spacing2=px(2), spacing3=px(8),
                        lmargin1=px(14), lmargin2=px(32))
        t.tag_configure("r", font=fonte_tk(15, familia=FAMILIA_TEXTO), foreground=p["tinta"], spacing2=px(3),
                        spacing3=px(10), lmargin2=px(22))
        t.tag_configure("cor", font=fonte_tk(13), foreground=p["tinta"], spacing3=px(6), lmargin1=px(14))
        for i, (tipo, conteudo) in enumerate(CONTEUDO):
            if tipo == "h":
                marca = f"secao{i}"
                t.mark_set(marca, "end-1c")
                t.mark_gravity(marca, "left")
                t.insert("end", conteudo + "\n", "h")
            elif tipo == "p":
                t.insert("end", conteudo + "\n", "p")
            elif tipo == "l":
                t.insert("end", "–  " + conteudo + "\n", "l")
            elif tipo == "r":
                t.insert("end", conteudo + "\n", "r")
            elif tipo == "f":
                inicio = t.index("end-1c")
                t.image_create("end", image=self._formula(conteudo))
                t.insert("end", "\n")
                t.tag_add("f", inicio, "end-1c")
            elif tipo == "cores":
                for modo, legenda in CORES_MODOS:
                    inicio = t.index("end-1c")
                    t.image_create("end", image=self._quadrado(modo), padx=px(6))
                    t.insert("end", legenda + "\n")
                    t.tag_add("cor", inicio, "end-1c")
                t.insert("end", "\n")
        t.configure(state="disabled")
        t.yview_moveto(posicao)

    def ir(self, marca: str) -> None:
        self.texto.yview(marca)

    def executar(self) -> None:
        pass

    def tema_mudou(self) -> None:
        self.folha.tema_mudou(redesenhar=False)
        self._escrever()
