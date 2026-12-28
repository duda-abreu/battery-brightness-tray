using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Comum;

/// <summary>Mensagem curta no pé da tela. Não rouba o foco nem recebe cliques.</summary>
public sealed class Aviso : Form
{
    private const int NaoAtiva = 0x08000000, SemBotaoNaBarra = 0x80, CliqueAtravessa = 0x20, SempreVisivel = 0x8;

    private readonly Timer relogio = new Timer();
    private readonly Func<int, Bitmap> icone;
    private string texto = "";

    public Aviso(Func<int, Bitmap> icone)
    {
        this.icone = icone;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        DoubleBuffered = true;
        Opacity = 0.96;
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

    /// <summary>Devolve false, sem mostrar nada, se houver um jogo ou filme em tela cheia.</summary>
    public bool Mostrar(string mensagem, int milissegundos)
    {
        if (EmTelaCheia()) return false;

        texto = mensagem;
        BackColor = Tema.Cores.Fundo;
        using (var g = CreateGraphics())
            Size = new Size((int)Tema.Largura(g, texto, FonteDoTexto) + Escala.Px(78), Escala.Px(50));

        var area = Screen.PrimaryScreen.WorkingArea;
        Location = new Point(area.Left + (area.Width - Width) / 2, area.Bottom - Height - Escala.Px(40));
        if (!Visible) Show();
        Invalidate();

        relogio.Stop();
        relogio.Interval = milissegundos;
        relogio.Start();
        return true;
    }

    private static Font FonteDoTexto => Tema.Fonte(Peso.SemiNegrito, 17);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Cantos.Arredondar(Handle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Tema.Preparar(e.Graphics);
        int lado = Escala.Px(16);
        using (var desenho = icone(lado)) e.Graphics.DrawImageUnscaled(desenho, Escala.Px(20), (Height - lado) / 2);
        var area = new RectangleF(Escala.Px(44), 0, Width - Escala.Px(62), Height);
        Tema.EscreverNoCentro(e.Graphics, texto, FonteDoTexto, Tema.Cores.Texto, area);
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
