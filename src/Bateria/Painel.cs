using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Media;
using System.Windows.Forms;
using Bateria.Dispositivos;
using Comum;

namespace Bateria;

internal sealed class Painel : PainelBase
{
    private const int LarguraDoPainel = 340, AlturaDoPainel = 336, AlturaDaLinha = 24;
    private const int AtalhoDoMicrofone = 1;
    private const string NomeDoHeadset = "Headset";

    private readonly Historico historico;
    private readonly Grafico grafico;
    private readonly Vigia vigia;
    private readonly Pilula botaoMicrofone = new Pilula();
    private readonly Pilula botaoAviso = new Pilula();
    private readonly Dictionary<string, Alerta> alertas = new Dictionary<string, Alerta>();
    private readonly Queue<Func<bool>> avisosPendentes = new Queue<Func<bool>>();

    private EstadoDoHeadset headset;
    private Aparelho substituto; // headset de outra marca, quando não há um Corsair
    private List<Aparelho> outros = new List<Aparelho>();
    private bool? microfoneMudo;
    private int segundos;

    public Painel(Config opcoes, Historico historico) : base("Bateria", opcoes, new IconeDaBarra("Bateria (barra)"))
    {
        this.historico = historico;
        grafico = new Grafico(historico);
        vigia = new Vigia(this);
        vigia.HeadsetLido += AoLerHeadset;
        vigia.ListaLida += AoLerLista;

        Barra.Largura = LarguraNaBarra;
        Barra.Desenhar = DesenharNaBarra;
        Barra.RodaGirada += passos =>
        {
            int? volume = Som.MudarVolume(2 * passos);
            if (volume.HasValue) Aviso.Mostrar($"Volume {volume}%", 1100);
        };

        var dica = new ToolTip();
        dica.SetToolTip(botaoMicrofone, "Silencia o microfone em todos os programas (Ctrl+Alt+M)");
        dica.SetToolTip(botaoAviso, "Clique para trocar: 10%, 20%, 30% ou nunca");
        botaoMicrofone.Click += (_, _) => AlternarMicrofone();
        botaoAviso.Click += (_, _) =>
        {
            Opcoes.Gravar("avisar", LimiteDoAviso >= 30 ? 0 : LimiteDoAviso + 10);
            AtualizarTela();
        };
        Organizar();
        AtualizarTela();
    }

    private int LimiteDoAviso => Opcoes.Numero("avisar", 20, 0, 30);
    private bool Ligado => substituto != null || headset?.Ligado == true;
    private bool Carregando => substituto?.Carregando ?? headset?.Carregando == true;
    private bool Cheio => substituto?.Cheio ?? headset?.Cheio == true;
    private bool Fraca => Ligado && !Carregando && Porcentagem <= Math.Max(10, LimiteDoAviso);

    private int? Porcentagem => substituto != null
        ? substituto.Porcentagem
        : historico.Ultimo == null ? null : (int)Math.Round(historico.Ultimo.Porcentagem);

    private string TextoNaBarra => Ligado && Porcentagem.HasValue ? Porcentagem + "%" : "";
    private static Font FonteNaBarra => Tema.Fonte(Peso.SemiNegrito, 12);

    public override void Iniciar()
    {
        base.Iniciar();
        RegistrarAtalho(AtalhoDoMicrofone, Keys.M);
        vigia.Iniciar();
    }

    protected override Bitmap DesenharIcone(int lado, Color cor) => Desenhos.Headset(lado, cor);

    protected override void MontarMenu(ToolStripItemCollection itens) =>
        itens.Add("Silenciar ou abrir microfone", null, (_, _) => AlternarMicrofone());

    protected override void AoAbrir()
    {
        AtualizarTela();
        vigia.ConsultarAgora();
        botaoMicrofone.Select();
    }

    protected override void AoSair() => vigia.Dispose();
    protected override void AoAtalho(int id) => AlternarMicrofone();

    protected override void ACadaSegundo()
    {
        if (++segundos % 3 == 0 && Som.MicrofoneMudo() != microfoneMudo) AtualizarTela();
        if (avisosPendentes.Count > 0 && avisosPendentes.Peek()()) avisosPendentes.Dequeue();
    }

    protected override void WndProc(ref Message m)
    {
        const int aparelhosMudaram = 0x0219;
        if (m.Msg == aparelhosMudaram) vigia?.AparelhosMudaram();
        base.WndProc(ref m);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Tema.Preparar(g);
        DesenharCabecalho(g);
        DesenharBarraDeNivel(g);
        for (int i = 0; i < outros.Count; i++) DesenharAparelho(g, outros[i], Escala.Px(154 + i * AlturaDaLinha));
    }

    private void AoLerHeadset(EstadoDoHeadset lido)
    {
        if (lido.Ligado && lido.Porcentagem == null && headset != null)
        {
            // Só confirmou que está ligado: a carga continua a da última leitura.
            lido.Carregando = headset.Carregando;
            lido.Cheio = headset.Cheio;
        }
        headset = lido;

        if (lido.Porcentagem.HasValue)
        {
            var agora = DateTime.UtcNow;
            var ultimo = historico.Ultimo;
            if (ultimo == null || agora - ultimo.Quando >= TimeSpan.FromMinutes(1) || ultimo.Carregando != lido.Carregando)
                historico.Adicionar(new Registro(agora, lido.Porcentagem.Value, lido.Carregando));
            VerificarAlerta(NomeDoHeadset, (int)Math.Round(lido.Porcentagem.Value), lido.Carregando, lido.Cheio);
        }
        EscolherSubstituto();
        AtualizarTela();
    }

    private void AoLerLista(List<Aparelho> lista)
    {
        bool mudouTamanho = lista.Count != outros.Count;
        outros = lista;
        if (mudouTamanho) Organizar();

        foreach (var aparelho in lista.Where(a => a.Porcentagem.HasValue))
            VerificarAlerta(aparelho.Nome, aparelho.Porcentagem.Value, aparelho.Carregando, aparelho.Cheio);
        EscolherSubstituto();
        AtualizarTela();
    }

    private void EscolherSubstituto() =>
        substituto = headset?.TemReceptor == true ? null : outros.FirstOrDefault(a => a.EhHeadset && a.Porcentagem.HasValue);

    private void VerificarAlerta(string nome, int porcentagem, bool carregando, bool cheio)
    {
        if (!alertas.TryGetValue(nome, out var alerta)) alertas[nome] = alerta = new Alerta();
        string titulo = alerta.Verificar(porcentagem, carregando, cheio, LimiteDoAviso);
        if (titulo == null) return;

        var resta = nome == NomeDoHeadset && !carregando ? historico.TempoRestante(DateTime.UtcNow) : null;
        string detalhe = resta != null ? $"{nome}, cerca de {Textos.Duracao(resta.Value)}"
            : carregando && nome == NomeDoHeadset ? "" // o ícone já diz qual é
            : nome;
        SystemSounds.Exclamation.Play();
        avisosPendentes.Enqueue(() => Aviso.Mostrar(titulo, detalhe, porcentagem, !carregando, 7000)); // em tela cheia, espera
    }

    private void AlternarMicrofone()
    {
        bool? mudo = Som.AlternarMicrofone();
        string mensagem = mudo switch
        {
            true => "Microfone mudo",
            false => "Microfone aberto",
            null => "Nenhum microfone encontrado",
        };
        Aviso.Mostrar(mensagem, 1300);
        AtualizarTela();
    }

    private void Organizar()
    {
        int extra = outros.Count == 0 ? 0 : 6 + AlturaDaLinha * outros.Count;
        Posicionar(grafico, 22, 158 + extra, 296, 84);
        Posicionar(botaoMicrofone, 22, 256 + extra, 146, 34);
        Posicionar(botaoAviso, 174, 256 + extra, 146, 34);
        Posicionar(Seletor, 98, 302 + extra, 144, 22);
        MudarAltura(LarguraDoPainel, AlturaDoPainel + extra);
    }

    private void AtualizarTela()
    {
        microfoneMudo = Som.MicrofoneMudo();
        botaoMicrofone.Text = microfoneMudo switch { true => "Microfone mudo", false => "Microfone aberto", null => "Sem microfone" };
        botaoMicrofone.Marcada = microfoneMudo == true;
        botaoAviso.Text = LimiteDoAviso == 0 ? "Sem avisos" : $"Avisar em {LimiteDoAviso}%";
        botaoMicrofone.AccessibleName = botaoMicrofone.Text;
        botaoAviso.AccessibleName = botaoAviso.Text;

        grafico.Invalidate();
        Invalidate();
        Barra.Repintar();
    }

    private string DescreverEstado()
    {
        if (headset == null) return "Procurando o headset";
        if (substituto != null) return substituto.Nome;
        if (!headset.TemReceptor) return "Receptor USB não encontrado";

        var ultimo = historico.Ultimo;
        if (!headset.Ligado) return ultimo == null ? "Desligado" : $"Desligado, última leitura {Textos.Quando(ultimo.Quando)}";
        if (ultimo == null) return "Lendo a bateria";
        if (headset.Cheio) return "Carregado, pode tirar do cabo";

        var resta = historico.TempoRestante(DateTime.UtcNow);
        if (headset.Carregando) return resta == null ? "No cabo, calculando o tempo" : $"Cheio em cerca de {Textos.Duracao(resta.Value)}";
        return resta == null ? "Ligado, calculando o tempo restante" : $"Cerca de {Textos.Duracao(resta.Value)} restantes";
    }

    private void DesenharCabecalho(Graphics g)
    {
        var cores = Tema.Cores;
        int margem = Escala.Px(22), direita = Escala.Px(318);
        var fonte = Tema.Fonte(Peso.Normal, 13);

        Tema.Escrever(g, "Bateria do Headset", Tema.Fonte(Peso.SemiNegrito, 15), cores.TextoSuave, margem, Escala.Px(18));
        var usoHoje = historico.UsoDesde(DateTime.Today.ToUniversalTime());
        if (usoHoje >= TimeSpan.FromMinutes(1))
            Tema.EscreverADireita(g, $"{Textos.Duracao(usoHoje)} de uso hoje", fonte, cores.TextoSuave, direita, Escala.Px(20));

        string numero = Porcentagem.HasValue ? Porcentagem + "%" : "--";
        float fim = Tema.Escrever(g, numero, Tema.Fonte(Peso.Negrito, 48), Ligado ? cores.Texto : cores.Apagado, Escala.Px(20), Escala.Px(38));
        if (Ligado && Carregando)
        {
            float x = fim + Escala.Px(12);
            Desenhos.Raio(g, x, Escala.Px(63), Escala.Px(14), cores.Icone);
            string texto = Cheio ? "carregado" : "carregando";
            Tema.Escrever(g, texto, Tema.Fonte(Peso.SemiNegrito, 12.5f), cores.TextoBotao, x + Escala.Px(15), Escala.Px(62));
        }
        Tema.Escrever(g, DescreverEstado(), fonte, cores.TextoSuave, margem, Escala.Px(127));
    }

    private void DesenharBarraDeNivel(Graphics g)
    {
        var area = new RectangleF(Escala.Px(22), Escala.Px(108), Escala.Px(296), Escala.Px(8));
        Tema.Preencher(g, area, area.Height, Tema.Cores.Botao);
        if (Porcentagem is not > 0) return;

        area.Width = Math.Max(area.Height, area.Width * Porcentagem.Value / 100f);
        Tema.Preencher(g, area, area.Height, !Ligado ? Tema.Cores.Apagado : Fraca ? Paleta.Alerta : Tema.Cores.Destaque);
    }

    private void DesenharAparelho(Graphics g, Aparelho aparelho, float y)
    {
        var fonte = Tema.Fonte(Peso.SemiNegrito, 13);
        float direita = Escala.Px(318);
        string valor = aparelho.Porcentagem.HasValue ? aparelho.Porcentagem + "%" : aparelho.Nivel ?? "não informa";
        bool fraca = aparelho.Porcentagem <= Math.Max(10, LimiteDoAviso);
        var cor = fraca ? Paleta.Alerta : aparelho.Porcentagem.HasValue ? Tema.Cores.TextoBotao : Tema.Cores.Apagado;

        float inicioDoValor = direita - Tema.Largura(g, valor, fonte);
        Tema.EscreverADireita(g, valor, fonte, cor, direita, y);
        if (aparelho.Carregando) Desenhos.Raio(g, inicioDoValor - Escala.Px(13), y + Escala.Px(3), Escala.Px(12), Tema.Cores.Icone);

        float espaco = inicioDoValor - Escala.Px(22 + 20);
        Tema.Escrever(g, Encurtar(g, aparelho.Nome, espaco), Tema.Fonte(Peso.Normal, 13), Tema.Cores.Texto, Escala.Px(22), y);
    }

    private static string Encurtar(Graphics g, string texto, float espaco)
    {
        var fonte = Tema.Fonte(Peso.Normal, 13);
        if (Tema.Largura(g, texto, fonte) <= espaco) return texto;
        while (texto.Length > 1 && Tema.Largura(g, texto + "…", fonte) > espaco) texto = texto.Substring(0, texto.Length - 1);
        return texto.TrimEnd() + "…";
    }

    private int LarguraNaBarra()
    {
        int largura = Escala.Px(32);
        if (TextoNaBarra != "")
        {
            using var g = Graphics.FromHwnd(IntPtr.Zero);
            largura += (int)Math.Ceiling(Tema.Largura(g, TextoNaBarra, FonteNaBarra)) + Escala.Px(4);
            if (Carregando) largura += Escala.Px(13);
        }
        if (microfoneMudo == true) largura += Escala.Px(15);
        return largura;
    }

    private void DesenharNaBarra(Graphics g, Size area)
    {
        int lado = Escala.Px(16);
        var cor = !Ligado ? Tema.Cores.Apagado : Fraca ? Paleta.Alerta : Tema.Cores.Icone;
        using (var desenho = Desenhos.Headset(lado, cor)) g.DrawImageUnscaled(desenho, Escala.Px(8), (area.Height - lado) / 2);

        float x = Escala.Px(28), altura = Escala.Px(12), y = (area.Height - altura) / 2;
        if (TextoNaBarra != "")
        {
            float largura = Tema.Largura(g, TextoNaBarra, FonteNaBarra);
            var corDoTexto = Fraca ? Paleta.Alerta : Tema.Cores.Texto;
            Tema.EscreverNoCentro(g, TextoNaBarra, FonteNaBarra, corDoTexto, new RectangleF(x, 0, largura, area.Height));
            x += largura + Escala.Px(5);
            if (Carregando)
            {
                Desenhos.Raio(g, x, y, altura, Tema.Cores.Icone);
                x += Escala.Px(13);
            }
        }
        if (microfoneMudo == true) Desenhos.MicrofoneMudo(g, x, y, altura, Paleta.Alerta);
    }
}
