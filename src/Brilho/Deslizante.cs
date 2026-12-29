using System;
using System.Drawing;
using System.Windows.Forms;
using Comum;

namespace Brilho;

/// <summary>Barra deslizante de 0 a 100. O evento Mudou só dispara quando a pessoa mexe.</summary>
internal sealed class Deslizante : ControleDesenhado
{
    private const int Passo = 5;
    private readonly Roda roda = new Roda();
    private int valor;

    public Deslizante() => AccessibleRole = AccessibleRole.Slider;

    public event Action Mudou;

    public int Valor
    {
        get => valor;
        set { valor = Math.Max(0, Math.Min(100, value)); Invalidate(); }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        if (e.Button == MouseButtons.Left) Arrastar(e.X);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) Arrastar(e.X);
    }

    protected override void OnMouseWheel(MouseEventArgs e) => Mexer(valor + roda.Girar(e.Delta) * Passo);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Left or Keys.Down) Mexer(valor - Passo);
        if (e.KeyCode is Keys.Right or Keys.Up) Mexer(valor + Passo);
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Tema.Preparar(g);
        float raio = Height / 2f, espessura = Height * 0.28f;
        float bolinha = raio * (MouseEmCima ? 0.86f : 0.76f);
        float x = raio + (Width - 2 * raio) * valor / 100f;

        var trilho = new RectangleF(raio - espessura / 2, raio - espessura / 2, Width - 2 * raio + espessura, espessura);
        Tema.Preencher(g, trilho, espessura, Tema.Cores.Botao);
        trilho.Width = x - raio + espessura;
        Tema.Preencher(g, trilho, espessura, Tema.Cores.Destaque);

        using (var pincel = new SolidBrush(Tema.Cores.Texto))
            g.FillEllipse(pincel, x - bolinha, raio - bolinha, 2 * bolinha, 2 * bolinha);
        if (!Focused) return;
        using var caneta = new Pen(Tema.Cores.Destaque, 2);
        g.DrawEllipse(caneta, x - bolinha, raio - bolinha, 2 * bolinha, 2 * bolinha);
    }

    private void Arrastar(int x)
    {
        float raio = Height / 2f;
        Mexer((int)Math.Round((x - raio) * 100 / (Width - 2 * raio)));
    }

    private void Mexer(int novo)
    {
        int antes = valor;
        Valor = novo;
        if (valor != antes) Mudou?.Invoke();
    }
}
