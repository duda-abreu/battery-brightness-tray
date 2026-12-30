using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Comum;

/// <summary>Mensagem curta perto do ícone na barra. Não rouba o foco nem recebe cliques.</summary>
public sealed class Aviso : Form
{
    private const int NaoAtiva = 0x08000000, SemBotaoNaBarra = 0x80, CliqueAtravessa = 0x20, SempreVisivel = 0x8;

    private readonly Timer relogio = new Timer();
    private readonly Func<int, Color, Bitmap> icone;
    private readonly Func<Size, Point> lugar;
    private string titulo = "", detalhe = "";
    private int? nivel;
    private bool urgente;

    public Aviso(Func<int, Color, Bitmap> icone, Func<Size, Point> lugar)
    {
        this.icone = icone;
        this.lugar = lugar;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        DoubleBuffered = true;
        relogio.Tick += (_, _) => { relogio.Stop(); Hide(); };
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            p.ExStyle |= NaoAtiva | SemBotaoNaBarra | CliqueAtravessa | SempreVisivel;
            return p;
        }
    }

    /// <summary>Uma linha curta. Devolve false, sem mostrar nada, se houver um jogo ou filme em tela cheia.</summary>
    public bool Mostrar(string mensagem, int milissegundos)
    {
        if (EmTelaCheia()) return false;

        titulo = mensagem;
        nivel = null;
        using (var g = CreateGraphics())
            Size = new Size((int)Math.Ceiling(Tema.Largura(g, titulo, FonteDaLinha)) + Escala.Px(52), Escala.Px(38));
        Exibir(milissegundos);
        return true;
    }

    /// <summary>Cartão com a porcentagem e uma barra de nível. Também espera a tela cheia acabar.</summary>
    public bool Mostrar(string titulo, string detalhe, int porcentagem, bool urgente, int milissegundos)
    {
        if (EmTelaCheia()) return false;

        this.titulo = titulo;
        this.detalhe = detalhe;
        this.urgente = urgente;
        nivel = porcentagem;
        using (var g = CreateGraphics())
        {
            float texto = Math.Max(Tema.Largura(g, titulo, FonteDoTitulo), Tema.Largura(g, detalhe, FonteDoDetalhe));
            float numero = Tema.Largura(g, porcentagem + "%", FonteDoNumero);
            Size = new Size(Math.Max(Escala.Px(250), (int)Math.Ceiling(texto + numero) + Escala.Px(80)), Escala.Px(68));
        }
        Exibir(milissegundos);
        return true;
    }

    private static Font FonteDaLinha => Tema.Fonte(Peso.SemiNegrito, 13);
    private static Font FonteDoTitulo => Tema.Fonte(Peso.SemiNegrito, 13);
    private static Font FonteDoDetalhe => Tema.Fonte(Peso.Normal, 11);
    private static Font FonteDoNumero => Tema.Fonte(Peso.Negrito, 20);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Cantos.Arredondar(Handle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Tema.Preparar(g);
        if (nivel == null)
        {
            DesenharIcone(g, 14, 16, Height / 2, Tema.Cores.Icone);
            float altura = Tema.Altura(g, FonteDaLinha);
            Tema.Escrever(g, titulo, FonteDaLinha, Tema.Cores.Texto, Escala.Px(36), (Height - altura) / 2);
            return;
        }

        var cor = urgente ? Paleta.Alerta : Tema.Cores.Destaque;
        int margem = Escala.Px(16);
        DesenharIcone(g, 20, 16, Escala.Px(28), cor);
        Tema.Escrever(g, titulo, FonteDoTitulo, Tema.Cores.Texto, Escala.Px(46), Escala.Px(detalhe == "" ? 20 : 13));
        Tema.Escrever(g, detalhe, FonteDoDetalhe, Tema.Cores.TextoSuave, Escala.Px(46), Escala.Px(30));
        Tema.EscreverADireita(g, nivel + "%", FonteDoNumero, cor, Width - margem, Escala.Px(16));

        var barra = new RectangleF(margem, Escala.Px(52), Width - 2 * margem, Escala.Px(4));
        Tema.Preencher(g, barra, barra.Height, Tema.Cores.Botao);
        if (nivel <= 0) return;
        barra.Width = Math.Max(barra.Height, barra.Width * nivel.Value / 100f);
        Tema.Preencher(g, barra, barra.Height, cor);
    }

    private void DesenharIcone(Graphics g, int tamanho, int x, int meio, Color cor)
    {
        int lado = Escala.Px(tamanho);
        using var desenho = icone(lado, cor);
        g.DrawImageUnscaled(desenho, Escala.Px(x), meio - lado / 2);
    }

    private void Exibir(int milissegundos)
    {
        BackColor = Tema.Cores.Fundo;
        Location = lugar(Size);
        if (!Visible) Show();
        Invalidate();

        relogio.Stop();
        relogio.Interval = milissegundos;
        relogio.Start();
    }

    private static bool EmTelaCheia()
    {
        const int ocupado = 2, apresentacao = 4;
        return SHQueryUserNotificationState(out int estado) == 0 && estado is >= ocupado and <= apresentacao;
    }

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int estado);
}

internal static class Cantos
{
    private const int PreferenciaDeCanto = 33, CorDaBorda = 34;

    public static void Arredondar(IntPtr janela)
    {
        int arredondado = 2, borda = 0x2d2a2d;
        DwmSetWindowAttribute(janela, PreferenciaDeCanto, ref arredondado, sizeof(int));
        DwmSetWindowAttribute(janela, CorDaBorda, ref borda, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr janela, int atributo, ref int valor, int tamanho);
}
