using System;
using System.Drawing;
using System.Windows.Forms;

namespace Comum;

/// <summary>Base dos controles desenhados à mão.</summary>
public abstract class ControleDesenhado : Control
{
    protected ControleDesenhado()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        Cursor = Cursors.Hand;
        BackColor = Tema.Cores.Fundo;
    }

    protected bool MouseEmCima { get; private set; }

    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

    protected override void OnMouseEnter(EventArgs e)
    {
        MouseEmCima = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        MouseEmCima = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override bool IsInputKey(Keys tecla) =>
        tecla is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(tecla);
}

/// <summary>Botão em forma de pílula, que pode ficar marcado.</summary>
public sealed class Pilula : ControleDesenhado
{
    private bool marcada;

    public Pilula() => AccessibleRole = AccessibleRole.PushButton;

    public bool Marcada
    {
        get => marcada;
        set { marcada = value; Invalidate(); }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        base.OnMouseDown(e);
    }

    protected override void OnClick(EventArgs e)
    {
        if (e is MouseEventArgs { Button: not MouseButtons.Left }) return;
        base.OnClick(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter) OnClick(EventArgs.Empty);
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Tema.Preparar(g);
        var cores = Tema.Cores;
        var area = new RectangleF(1, 1, Width - 3, Height - 3);

        Tema.Preencher(g, area, area.Height, marcada ? cores.Destaque : cores.Botao);
        if (Focused || MouseEmCima) Tema.Contornar(g, area, area.Height, cores.TextoBotao, 1.4f);
        Tema.EscreverNoCentro(g, Text, Tema.Fonte(Peso.SemiNegrito, 12.5f), marcada ? cores.Fundo : cores.TextoBotao, area);
    }
}

/// <summary>Bolinhas para escolher a paleta. Aceita clique e as setas do teclado.</summary>
public sealed class SeletorDeCores : ControleDesenhado
{
    private readonly ToolTip dica = new ToolTip();
    private int indiceDaDica = -1;

    public SeletorDeCores()
    {
        AccessibleRole = AccessibleRole.Slider;
        AccessibleName = "Cor do app";
    }

    public event Action Mudou;

    private static int Atual => Array.IndexOf(Paleta.Todas, Tema.Cores);
    private float LarguraDaCelula => Width / (float)Paleta.Todas.Length;

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        if (e.Button == MouseButtons.Left) Escolher(IndiceEm(e.X));
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int indice = IndiceEm(e.X);
        if (indice != indiceDaDica)
        {
            indiceDaDica = indice;
            dica.SetToolTip(this, Paleta.Todas[indice].Nome);
        }
        base.OnMouseMove(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Left) Escolher(Atual - 1);
        if (e.KeyCode == Keys.Right) Escolher(Atual + 1);
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Tema.Preparar(g);
        float raio = 5.5f * Escala.Fator, folga = 3 * Escala.Fator, y = Height / 2f;

        for (int i = 0; i < Paleta.Todas.Length; i++)
        {
            float x = LarguraDaCelula * (i + 0.5f);
            using (var pincel = new SolidBrush(Paleta.Todas[i].Destaque))
                g.FillEllipse(pincel, x - raio, y - raio, 2 * raio, 2 * raio);

            if (i != Atual) continue;
            float r = raio + folga;
            using var caneta = new Pen(Focused ? Tema.Cores.Texto : Tema.Cores.TextoSuave, 1.4f * Escala.Fator);
            g.DrawEllipse(caneta, x - r, y - r, 2 * r, 2 * r);
        }
    }

    private int IndiceEm(int x) => Math.Max(0, Math.Min(Paleta.Todas.Length - 1, (int)(x / LarguraDaCelula)));

    private void Escolher(int indice)
    {
        if (indice < 0 || indice >= Paleta.Todas.Length || indice == Atual) return;
        Tema.Cores = Paleta.Todas[indice];
        Invalidate();
        Mudou?.Invoke();
    }
}
