"""Interface gráfica do Simulador de Decaimento Radioativo."""
from __future__ import annotations

from tkinter import filedialog, ttk

import customtkinter as ctk
from matplotlib.backends.backend_tkagg import FigureCanvasTkAgg
from matplotlib.figure import Figure

import controller
import tema
from simulator import Resultado, simular

ctk.set_appearance_mode("dark")


def fmt(n: float) -> str:
    return f"{n:,.0f}".replace(",", ".")


class Cartao(ctk.CTkFrame):
    def __init__(self, master, titulo: str):
        super().__init__(master, fg_color=tema.CARTAO, corner_radius=12)
        ctk.CTkLabel(self, text=titulo.upper(), text_color=tema.TEXTO_SUAVE,
                     font=ctk.CTkFont(size=11, weight="bold")).pack(anchor="w", padx=16, pady=(12, 0))
        self.valor = ctk.CTkLabel(self, text="—", text_color=tema.TEXTO,
                                  font=ctk.CTkFont(size=22, weight="bold"))
        self.valor.pack(anchor="w", padx=16, pady=(0, 12))

    def set(self, texto: str, cor: str = tema.TEXTO):
        self.valor.configure(text=texto, text_color=cor)


class Campo(ctk.CTkFrame):
    def __init__(self, master, rotulo: str, padrao: str, dica: str = ""):
        super().__init__(master, fg_color="transparent")
        ctk.CTkLabel(self, text=rotulo, text_color=tema.TEXTO,
                     font=ctk.CTkFont(size=13, weight="bold")).pack(anchor="w")
        self.entry = ctk.CTkEntry(self, height=36, corner_radius=8, fg_color=tema.CARTAO,
                                  border_color=tema.BORDA, text_color=tema.TEXTO)
        self.entry.insert(0, padrao)
        self.entry.pack(fill="x", pady=(4, 0))
        if dica:
            ctk.CTkLabel(self, text=dica, text_color=tema.TEXTO_SUAVE,
                         font=ctk.CTkFont(size=11)).pack(anchor="w")

    def get(self) -> str:
        return self.entry.get().strip().replace(",", ".")


class JanelaLote(ctk.CTkToplevel):
    def __init__(self, app: "App"):
        super().__init__(app)
        self.app = app
        self.title("Simulações em lote")
        self.geometry("380x420")
        self.configure(fg_color=tema.PAINEL)
        self.transient(app)
        self.grab_set()

        ctk.CTkLabel(self, text="Simulações em lote", font=ctk.CTkFont(size=18, weight="bold"),
                     text_color=tema.TEXTO).pack(anchor="w", padx=24, pady=(20, 2))
        ctk.CTkLabel(self, text="Usa a quantidade inicial e a duração da tela principal.",
                     text_color=tema.TEXTO_SUAVE, font=ctk.CTkFont(size=12)).pack(anchor="w", padx=24)
        self.taxa_min = Campo(self, "Taxa mínima", "0.05")
        self.taxa_max = Campo(self, "Taxa máxima", "0.3")
        self.qtd = Campo(self, "Quantidade de simulações", "5", "Entre 2 e 50")
        for c in (self.taxa_min, self.taxa_max, self.qtd):
            c.pack(fill="x", padx=24, pady=(14, 0))
        self.status = ctk.CTkLabel(self, text="", text_color=tema.ERRO, wraplength=330, justify="left")
        self.status.pack(anchor="w", padx=24, pady=(10, 0))
        ctk.CTkButton(self, text="Escolher pasta e executar", height=40, corner_radius=8,
                      fg_color=tema.PRIMARIA, hover_color=tema.PRIMARIA_HOVER,
                      command=self.executar).pack(fill="x", padx=24, pady=16)

    def executar(self):
        try:
            qtd, _, anos = self.app.ler_parametros()
            tmin, tmax = float(self.taxa_min.get()), float(self.taxa_max.get())
            n = int(self.qtd.get())
        except ValueError as e:
            self.status.configure(text=str(e) if "deve" in str(e) else "Preencha os campos com números válidos.")
            return
        pasta = filedialog.askdirectory(parent=self, title="Pasta para salvar os resultados")
        if not pasta:
            return
        try:
            resultados = controller.executar_lote(qtd, tmin, tmax, anos, n, pasta)
        except ValueError as e:
            self.status.configure(text=str(e))
            return
        self.app.mostrar(resultados)
        self.app.avisar(f"{n} simulações salvas em {pasta}", tema.DESTAQUE)
        self.destroy()


class App(ctk.CTk):
    def __init__(self):
        super().__init__()
        self.title("Simulador de Decaimento Radioativo")
        self.geometry("1200x760")
        self.minsize(1000, 640)
        self.configure(fg_color=tema.FUNDO)
        self.resultados: list[Resultado] = []
        self.escala_log = ctk.BooleanVar(value=False)

        self.grid_columnconfigure(1, weight=1)
        self.grid_rowconfigure(0, weight=1)
        self._lateral()
        self._principal()
        self.bind("<Return>", lambda _: self.simular())
        self.after(100, self.simular)

    # ---------- layout ----------
    def _lateral(self):
        lado = ctk.CTkFrame(self, width=300, fg_color=tema.PAINEL, corner_radius=0)
        lado.grid(row=0, column=0, sticky="nsw")
        lado.grid_propagate(False)

        ctk.CTkLabel(lado, text="☢  DecRad", text_color=tema.TEXTO,
                     font=ctk.CTkFont(size=24, weight="bold")).pack(anchor="w", padx=24, pady=(28, 0))
        ctk.CTkLabel(lado, text="Simulador de decaimento radioativo", text_color=tema.TEXTO_SUAVE,
                     font=ctk.CTkFont(size=12)).pack(anchor="w", padx=24, pady=(0, 18))

        self.campo_qtd = Campo(lado, "Núcleos iniciais", "10000", "Ex.: 10000")
        self.campo_taxa = Campo(lado, "Probabilidade de decaimento por ano", "0.1", "Entre 0 e 1 (0.1 = 10% ao ano)")
        self.campo_anos = Campo(lado, "Duração (anos)", "30")
        for c in (self.campo_qtd, self.campo_taxa, self.campo_anos):
            c.pack(fill="x", padx=24, pady=(0, 14))

        ctk.CTkSwitch(lado, text="Escala logarítmica", variable=self.escala_log, progress_color=tema.PRIMARIA,
                      command=self.redesenhar, text_color=tema.TEXTO).pack(anchor="w", padx=24, pady=(0, 16))

        ctk.CTkButton(lado, text="▶  Simular", height=44, corner_radius=8,
                      font=ctk.CTkFont(size=14, weight="bold"),
                      fg_color=tema.PRIMARIA, hover_color=tema.PRIMARIA_HOVER,
                      command=self.simular).pack(fill="x", padx=24)

        sec = dict(height=36, corner_radius=8, fg_color="transparent", border_width=1,
                   border_color=tema.BORDA, hover_color=tema.CARTAO, text_color=tema.TEXTO)
        ctk.CTkButton(lado, text="Salvar gráfico (PNG)", command=self.salvar_png, **sec).pack(fill="x", padx=24, pady=(12, 0))
        ctk.CTkButton(lado, text="Exportar dados (CSV)", command=self.salvar_csv, **sec).pack(fill="x", padx=24, pady=(8, 0))
        ctk.CTkButton(lado, text="Simulações em lote", command=lambda: JanelaLote(self), **sec).pack(fill="x", padx=24, pady=(8, 0))

        self.status = ctk.CTkLabel(lado, text="", wraplength=250, justify="left", font=ctk.CTkFont(size=12))
        self.status.pack(anchor="w", padx=24, pady=16)

    def _principal(self):
        corpo = ctk.CTkFrame(self, fg_color="transparent")
        corpo.grid(row=0, column=1, sticky="nsew", padx=20, pady=20)
        corpo.grid_columnconfigure(0, weight=1)
        corpo.grid_rowconfigure(1, weight=1)

        linha = ctk.CTkFrame(corpo, fg_color="transparent")
        linha.grid(row=0, column=0, sticky="ew")
        self.cartoes = {}
        for i, (k, t) in enumerate([("ini", "Núcleos iniciais"), ("fim", "Restantes"),
                                    ("t12", "Meia-vida teórica"), ("obs", "Meia-vida simulada")]):
            linha.grid_columnconfigure(i, weight=1)
            c = Cartao(linha, t)
            c.grid(row=0, column=i, sticky="ew", padx=(0 if i == 0 else 6, 0 if i == 3 else 6))
            self.cartoes[k] = c

        abas = ctk.CTkTabview(corpo, fg_color=tema.PAINEL, segmented_button_selected_color=tema.PRIMARIA,
                              segmented_button_selected_hover_color=tema.PRIMARIA_HOVER, corner_radius=12)
        abas.grid(row=1, column=0, sticky="nsew", pady=(16, 0))
        aba_g, aba_t = abas.add("Gráfico"), abas.add("Tabela")

        self.fig = Figure(figsize=(8, 5), dpi=100)
        self.canvas = FigureCanvasTkAgg(self.fig, master=aba_g)
        self.canvas.get_tk_widget().configure(bg=tema.PAINEL, highlightthickness=0)
        self.canvas.get_tk_widget().pack(fill="both", expand=True)

        estilo = ttk.Style(self)
        estilo.theme_use("clam")
        estilo.configure("Treeview", background=tema.CARTAO, fieldbackground=tema.CARTAO,
                         foreground=tema.TEXTO, rowheight=26, borderwidth=0)
        estilo.configure("Treeview.Heading", background=tema.BORDA, foreground=tema.TEXTO, relief="flat")
        estilo.map("Treeview", background=[("selected", tema.PRIMARIA)])
        self.tabela = ttk.Treeview(aba_t, columns=("ano", "sim", "teo", "pct"), show="headings")
        for col, txt in zip(("ano", "sim", "teo", "pct"), ("Ano", "Simulado", "Teórico", "% da amostra")):
            self.tabela.heading(col, text=txt)
            self.tabela.column(col, anchor="center")
        barra = ctk.CTkScrollbar(aba_t, command=self.tabela.yview)
        self.tabela.configure(yscrollcommand=barra.set)
        barra.pack(side="right", fill="y")
        self.tabela.pack(fill="both", expand=True)

    # ---------- ações ----------
    def avisar(self, texto: str, cor: str = tema.ERRO):
        self.status.configure(text=texto, text_color=cor)

    def ler_parametros(self) -> tuple[int, float, int]:
        try:
            qtd = int(float(self.campo_qtd.get()))
            taxa = float(self.campo_taxa.get())
            anos = int(float(self.campo_anos.get()))
        except ValueError:
            raise ValueError("Preencha todos os campos com números válidos.")
        return qtd, taxa, anos

    def simular(self):
        try:
            r = simular(*self.ler_parametros())
        except ValueError as e:
            self.avisar(str(e))
            return
        self.avisar("")
        self.mostrar([r])

    def mostrar(self, resultados: list[Resultado]):
        self.resultados = resultados
        r = resultados[0] if len(resultados) == 1 else None
        if r:
            self.cartoes["ini"].set(fmt(r.qtd_inicial))
            pct = r.restantes / r.qtd_inicial * 100
            self.cartoes["fim"].set(f"{fmt(r.restantes)}  ({pct:.1f}%)".replace(".", ",", 1) if pct < 100 else fmt(r.restantes))
            self.cartoes["t12"].set(f"{r.meia_vida_teorica:.2f} anos".replace(".", ","), tema.DESTAQUE)
            obs = r.meia_vida_observada
            self.cartoes["obs"].set(f"{obs:.2f} anos".replace(".", ",") if obs is not None else "não atingida")
            self.tabela.delete(*self.tabela.get_children())
            for t, n, teo in zip(r.anos, r.nucleos, r.teorico):
                self.tabela.insert("", "end", values=(t, fmt(n), fmt(teo), f"{n / r.qtd_inicial * 100:.2f}%"))
        else:
            for c in self.cartoes.values():
                c.set("—")
            self.cartoes["ini"].set(f"{len(resultados)} simulações")
        self.redesenhar()

    def redesenhar(self):
        if self.resultados:
            controller.desenhar(self.fig, self.resultados, self.escala_log.get())
            self.canvas.draw_idle()

    def salvar_png(self):
        if not self.resultados:
            return self.avisar("Rode uma simulação antes de salvar.")
        caminho = filedialog.asksaveasfilename(defaultextension=".png", filetypes=[("Imagem PNG", "*.png")],
                                               initialfile="decaimento.png")
        if caminho:
            controller.salvar_png(self.resultados, caminho, self.escala_log.get())
            self.avisar("Gráfico salvo.", tema.DESTAQUE)

    def salvar_csv(self):
        if len(self.resultados) != 1:
            return self.avisar("Rode uma simulação simples antes de exportar.")
        caminho = filedialog.asksaveasfilename(defaultextension=".csv", filetypes=[("CSV", "*.csv")],
                                               initialfile="decaimento.csv")
        if caminho:
            controller.salvar_csv(self.resultados[0], caminho)
            self.avisar("Dados exportados.", tema.DESTAQUE)


def iniciar_interface():
    App().mainloop()
