using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Comum;

namespace Instalador;

internal sealed class Janela : Form
{
    private readonly Instalacao instalacao;
    private readonly Pilula bateria = new Pilula { Text = "Bateria", Marcada = true };
    private readonly Pilula brilho = new Pilula { Text = "Brilho", Marcada = true };
    private readonly Pilula instalar = new Pilula { Text = "Instalar", Marcada = true };
    private string mensagem = "Eles abrem junto com o Windows e ficam ao lado do relógio.";
    private bool terminou;

    public Janela(Instalacao instalacao)
    {
        this.instalacao = instalacao;
        Text = "Instalar " + Instalacao.Nome;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        BackColor = Tema.Cores.Fundo;
        ClientSize = new Size(Escala.Px(400), Escala.Px(230));

        Adicionar(bateria, 24, 92, 172);
        Adicionar(brilho, 204, 92, 172);
        Adicionar(instalar, 24, 172, 352);
        bateria.Click += (_, _) => Alternar(bateria);
        brilho.Click += (_, _) => Alternar(brilho);
        instalar.Click += async (_, _) => await AoClicar();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Tema.Preparar(e.Graphics);
        int margem = Escala.Px(24);
        Tema.Escrever(e.Graphics, Instalacao.Nome, Tema.Fonte(Peso.Negrito, 24), Tema.Cores.Texto, margem, Escala.Px(20));
        Tema.Escrever(e.Graphics, "Escolha o que instalar", Tema.Fonte(Peso.Normal, 13), Tema.Cores.TextoSuave, margem, Escala.Px(60));
        Tema.Escrever(e.Graphics, mensagem, Tema.Fonte(Peso.Normal, 12), Tema.Cores.TextoSuave, margem, Escala.Px(142));
    }

    private void Adicionar(Control controle, int x, int y, int largura)
    {
        controle.Bounds = new Rectangle(Escala.Px(x), Escala.Px(y), Escala.Px(largura), Escala.Px(38));
        Controls.Add(controle);
    }

    private void Alternar(Pilula opcao)
    {
        opcao.Marcada = !opcao.Marcada;
        instalar.Enabled = bateria.Marcada || brilho.Marcada;
    }

    private async Task AoClicar()
    {
        if (terminou)
        {
            Close();
            return;
        }

        bateria.Enabled = brilho.Enabled = instalar.Enabled = false;
        Mostrar("Instalando");
        try
        {
            bool comBateria = bateria.Marcada, comBrilho = brilho.Marcada;
            await Task.Run(() => instalacao.Instalar(comBateria, comBrilho));
            terminou = true;
            instalar.Text = "Fechar";
            Mostrar("Pronto. Procure os ícones ao lado do relógio.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            bateria.Enabled = brilho.Enabled = true;
            Mostrar("Não deu certo. Tente de novo.");
            MessageBox.Show(this, e.Message, Instalacao.Nome, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        instalar.Enabled = true;
    }

    private void Mostrar(string texto)
    {
        mensagem = texto;
        Invalidate();
    }
}
