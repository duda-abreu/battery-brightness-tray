using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Comum;

/// <summary>
/// Ícone dentro da barra de tarefas, ao lado da bandeja. É uma janela filha da própria barra,
/// então fica sempre à vista, sem ir para a setinha de ícones ocultos.
/// </summary>
public sealed class IconeDaBarra : NativeWindow
{
    private const int EstiloFilha = 0x40000000, EstiloVisivel = 0x10000000, EstiloCortaIrmas = 0x04000000;
    private const int EstiloEmCamadas = 0x00080000, EstiloNaoAtiva = 0x08000000;

    private readonly string titulo;
    private readonly string[] vizinhos;
    private readonly Roda roda = new Roda();
    private Rectangle posicao;
    private bool mouseEmCima;

    /// <param name="titulo">Título da janela, usado pelos outros ícones para se alinharem.</param>
    /// <param name="vizinhos">Títulos dos ícones que ficam entre este e a bandeja.</param>
    public IconeDaBarra(string titulo, params string[] vizinhos)
    {
        this.titulo = titulo;
        this.vizinhos = vizinhos;
    }

    public event Action Clicado;
    public event Action MenuPedido;
    public event Action<int> RodaGirada;

    public Func<int> Largura { get; set; }
    public Action<Graphics, Size> Desenhar { get; set; }

    public Rectangle AreaNaTela =>
        Handle != IntPtr.Zero && GetWindowRect(Handle, out var r) ? r.ParaRectangle() : Rectangle.Empty;

    /// <summary>Cria ou reposiciona o ícone. Devolve false se não deu para entrar na barra.</summary>
    public bool Atualizar()
    {
        var barra = FindWindow("Shell_TrayWnd", null);
        if (barra == IntPtr.Zero || !GetWindowRect(barra, out var areaDaBarra)) return false;
        if (!AcharLimite(barra, out int direita)) return false;
        if (Handle == IntPtr.Zero && !Criar(barra)) return false;

        int largura = Largura();
        var nova = new Rectangle(direita - largura - areaDaBarra.Esquerda, 0, largura, areaDaBarra.Base - areaDaBarra.Topo);
        const uint semAtivar = 0x10;
        SetWindowPos(Handle, IntPtr.Zero, nova.X, nova.Y, nova.Width, nova.Height, semAtivar);
        if (nova != posicao)
        {
            posicao = nova;
            Repintar();
        }
        return true;
    }

    public void Repintar()
    {
        if (Handle == IntPtr.Zero || posicao.Width < 1 || posicao.Height < 1) return;

        using var imagem = new Bitmap(posicao.Width, posicao.Height, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(imagem))
        {
            g.Clear(Color.FromArgb(1, Color.White)); // quase transparente, para ainda receber cliques
            Tema.Preparar(g);
            if (mouseEmCima)
            {
                var area = new RectangleF(1, Escala.Px(4), imagem.Width - 2, imagem.Height - Escala.Px(8));
                Tema.Preencher(g, area, Escala.Px(10), Color.FromArgb(36, Color.White));
            }
            Desenhar(g, imagem.Size);
        }
        Publicar(imagem);
    }

    protected override void WndProc(ref Message m)
    {
        const int mouseAtivar = 0x21, mouseMoveu = 0x200, mouseSaiu = 0x2A3;
        const int soltouEsquerdo = 0x202, soltouDireito = 0x205, girouRoda = 0x20A;

        switch (m.Msg)
        {
            case mouseAtivar:
                const int naoAtivar = 3;
                m.Result = (IntPtr)naoAtivar;
                return;
            case mouseMoveu when !mouseEmCima:
                mouseEmCima = true;
                Repintar();
                PedirAvisoDeSaida();
                break;
            case mouseSaiu:
                mouseEmCima = false;
                Repintar();
                break;
            case soltouEsquerdo:
                Clicado?.Invoke();
                return;
            case soltouDireito:
                MenuPedido?.Invoke();
                return;
            case girouRoda:
                int passos = roda.Girar((short)(m.WParam.ToInt64() >> 16));
                if (passos != 0) RodaGirada?.Invoke(passos);
                return;
        }
        base.WndProc(ref m);
    }

    private bool AcharLimite(IntPtr barra, out int direita)
    {
        var vizinho = vizinhos
            .Select(nome => FindWindowEx(barra, IntPtr.Zero, null, nome))
            .FirstOrDefault(j => j != IntPtr.Zero && IsWindowVisible(j));
        if (vizinho == IntPtr.Zero) vizinho = FindWindowEx(barra, IntPtr.Zero, "TrayNotifyWnd", null);

        bool achou = GetWindowRect(vizinho, out var area);
        direita = area.Esquerda;
        return achou;
    }

    private bool Criar(IntPtr barra)
    {
        try
        {
            CreateHandle(new CreateParams
            {
                Caption = titulo,
                Parent = barra,
                Style = EstiloFilha | EstiloVisivel | EstiloCortaIrmas,
                ExStyle = EstiloEmCamadas | EstiloNaoAtiva,
                Width = 1,
                Height = 1,
            });
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
        posicao = Rectangle.Empty;
        return true;
    }

    private void Publicar(Bitmap imagem)
    {
        var tela = GetDC(IntPtr.Zero);
        var memoria = CreateCompatibleDC(tela);
        var bitmap = imagem.GetHbitmap(Color.FromArgb(0));
        var anterior = SelectObject(memoria, bitmap);

        var tamanho = new Tamanho { Largura = imagem.Width, Altura = imagem.Height };
        var origem = new Ponto();
        var mistura = new Mistura { Opacidade = 255, UsaAlfa = 1 };
        const int comAlfa = 2;
        UpdateLayeredWindow(Handle, tela, IntPtr.Zero, ref tamanho, memoria, ref origem, 0, ref mistura, comAlfa);

        SelectObject(memoria, anterior);
        DeleteObject(bitmap);
        DeleteDC(memoria);
        ReleaseDC(IntPtr.Zero, tela);
    }

    private void PedirAvisoDeSaida()
    {
        const int saida = 2;
        var pedido = new PedidoDeMouse { Opcoes = saida, Janela = Handle };
        pedido.Tamanho = Marshal.SizeOf(pedido);
        TrackMouseEvent(ref pedido);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Area
    {
        public int Esquerda, Topo, Direita, Base;
        public Rectangle ParaRectangle() => Rectangle.FromLTRB(Esquerda, Topo, Direita, Base);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Ponto { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Tamanho { public int Largura, Altura; }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct Mistura { public byte Operacao, Reservado, Opacidade, UsaAlfa; }

    [StructLayout(LayoutKind.Sequential)]
    private struct PedidoDeMouse { public int Tamanho, Opcoes; public IntPtr Janela; public int Espera; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string classe, string titulo);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr pai, IntPtr depoisDe, string classe, string titulo);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr janela, out Area area);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr janela);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr janela, IntPtr ordem, int x, int y, int largura, int altura, uint opcoes);

    [DllImport("user32.dll")]
    private static extern bool TrackMouseEvent(ref PedidoDeMouse pedido);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr janela);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr janela, IntPtr dc);

    [DllImport("user32.dll")]
    private static extern bool UpdateLayeredWindow(
        IntPtr janela, IntPtr dcTela, IntPtr posicao, ref Tamanho tamanho, IntPtr dcOrigem, ref Ponto origem,
        int corChave, ref Mistura mistura, int opcoes);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr dc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr dc, IntPtr objeto);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr objeto);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr dc);
}
