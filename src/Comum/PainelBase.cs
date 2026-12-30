using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Comum;

/// <summary>Janela que abre ao clicar no ícone da barra. Cuida do ícone, do menu, dos atalhos e das cores.</summary>
public abstract class PainelBase : Form
{
    private readonly NotifyIcon iconeDaBandeja = new NotifyIcon();
    private readonly Timer relogio = new Timer { Interval = 200 };
    private DateTime fechadoEm;
    private bool saindo;

    protected PainelBase(string nome, Config opcoes, IconeDaBarra barra)
    {
        Tema.Cores = Paleta.PorNome(opcoes.Texto("cor"));
        Opcoes = opcoes;
        Barra = barra;
        Text = nome;
        Aviso = new Aviso(DesenharIcone, LugarDoAviso);

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;
        DoubleBuffered = true;
        BackColor = Tema.Cores.Fundo;

        Seletor.Mudou += TrocarCor;
        Controls.Add(Seletor);
    }

    /// <summary>A escala da tela mudou e o app precisa abrir de novo para se redesenhar.</summary>
    public bool PrecisaReabrir { get; private set; }

    protected Config Opcoes { get; }
    protected IconeDaBarra Barra { get; }
    protected Aviso Aviso { get; }
    protected SeletorDeCores Seletor { get; } = new SeletorDeCores();

    protected abstract Bitmap DesenharIcone(int lado, Color cor);
    protected abstract void MontarMenu(ToolStripItemCollection itens);

    protected virtual void AoAbrir() { }
    protected virtual void AoSair() { }
    protected virtual void AoAtalho(int id) { }
    protected virtual void ACadaSegundo() { }

    /// <summary>Coloca o ícone na barra e começa a funcionar, com o painel ainda fechado.</summary>
    public virtual void Iniciar()
    {
        CreateHandle();

        var menu = CriarMenu();
        iconeDaBandeja.Text = Text;
        iconeDaBandeja.Icon = CriarIcone();
        iconeDaBandeja.ContextMenuStrip = menu;
        iconeDaBandeja.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) Alternar(); };

        Barra.Clicado += Alternar;
        Barra.MenuPedido += () =>
        {
            SetForegroundWindow(Handle);
            menu.Show(Cursor.Position);
        };

        relogio.Tick += (_, _) => Verificar();
        relogio.Start();
    }

    public void Abrir()
    {
        AoAbrir();
        Location = AcimaDoIcone(Size, Screen.PrimaryScreen.WorkingArea.Bottom);
        Show();
        Activate();
    }

    private Point LugarDoAviso(Size tamanho) => AcimaDoIcone(tamanho, Visible ? Top : Screen.PrimaryScreen.WorkingArea.Bottom);

    private Point AcimaDoIcone(Size tamanho, int pe)
    {
        var tela = Screen.PrimaryScreen.WorkingArea;
        var icone = Barra.AreaNaTela;
        int margem = Escala.Px(12);
        int x = icone.IsEmpty ? tela.Right : icone.X + icone.Width / 2 - tamanho.Width / 2;
        return new Point(Math.Max(tela.Left, Math.Min(x, tela.Right - tamanho.Width - margem)), pe - tamanho.Height - margem);
    }

    protected void Posicionar(Control controle, int x, int y, int largura, int altura)
    {
        controle.Bounds = new Rectangle(Escala.Px(x), Escala.Px(y), Escala.Px(largura), Escala.Px(altura));
        if (controle.Parent == null) Controls.Add(controle);
    }

    /// <summary>Muda a altura mantendo o pé do painel no lugar.</summary>
    protected void MudarAltura(int largura, int altura)
    {
        int pe = Bottom;
        ClientSize = new Size(Escala.Px(largura), Escala.Px(altura));
        if (Visible) Top = pe - Height;
    }

    protected void RegistrarAtalho(int id, Keys tecla)
    {
        const uint ctrlAlt = 0x0003;
        RegisterHotKey(Handle, id, ctrlAlt, (uint)tecla);
    }

    protected void Sair()
    {
        saindo = true;
        relogio.Stop();
        AoSair();
        iconeDaBandeja.Visible = false;
        Barra.DestroyHandle();
        Application.ExitThread();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Cantos.Arredondar(Handle);
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        Hide();
        fechadoEm = DateTime.UtcNow;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) Hide();
        base.OnKeyDown(e);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!saindo && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnFormClosing(e);
    }

    protected override void WndProc(ref Message m)
    {
        const int atalho = 0x0312;
        if (m.Msg == atalho) AoAtalho(m.WParam.ToInt32());
        base.WndProc(ref m);
    }

    private void Alternar()
    {
        // Clicar no ícone com o painel aberto já o fecha, por perder o foco. Sem isto, ele abriria de novo.
        bool acabouDeFechar = (DateTime.UtcNow - fechadoEm).TotalMilliseconds < 300;
        if (Visible) Hide();
        else if (!acabouDeFechar) Abrir();
    }

    private void Verificar()
    {
        relogio.Interval = 1000;
        if (Escala.Mudou() && !Visible)
        {
            PrecisaReabrir = true;
            Sair();
            return;
        }
        iconeDaBandeja.Visible = !Barra.Atualizar();
        ACadaSegundo();
    }

    private void TrocarCor()
    {
        Opcoes.Gravar("cor", Tema.Cores.Nome);
        Tema.Aplicar(this);
        Barra.Repintar();
        var anterior = iconeDaBandeja.Icon;
        iconeDaBandeja.Icon = CriarIcone();
        if (anterior != null) DestroyIcon(anterior.Handle);
    }

    private Icon CriarIcone()
    {
        using var desenho = DesenharIcone(SystemInformation.SmallIconSize.Width, Tema.Cores.Icone);
        return Icon.FromHandle(desenho.GetHicon());
    }

    private ContextMenuStrip CriarMenu()
    {
        var menu = new ContextMenuStrip { Renderer = new ToolStripProfessionalRenderer(new CoresDoMenu()), ShowImageMargin = false };
        menu.Items.Add("Abrir", null, (_, _) => Abrir());
        MontarMenu(menu.Items);
        menu.Items.Add("-");
        menu.Items.Add("Sair", null, (_, _) => Sair());
        menu.Opening += (_, _) =>
        {
            foreach (ToolStripItem item in menu.Items) item.ForeColor = Tema.Cores.Texto;
        };
        return menu;
    }

    private sealed class CoresDoMenu : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Tema.Cores.Fundo;
        public override Color ImageMarginGradientBegin => Tema.Cores.Fundo;
        public override Color ImageMarginGradientMiddle => Tema.Cores.Fundo;
        public override Color ImageMarginGradientEnd => Tema.Cores.Fundo;
        public override Color MenuBorder => Tema.Cores.Linha;
        public override Color MenuItemBorder => Tema.Cores.Botao;
        public override Color MenuItemSelected => Tema.Cores.Botao;
        public override Color SeparatorDark => Tema.Cores.Linha;
        public override Color SeparatorLight => Tema.Cores.Linha;
    }

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr janela, int id, uint modificadores, uint tecla);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr janela);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icone);
}
