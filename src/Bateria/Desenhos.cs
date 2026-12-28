using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using Comum;

namespace Bateria;

/// <summary>Ícones do app, todos em vetor.</summary>
internal static class Desenhos
{
    public static Bitmap Headset(int lado, Color cor)
    {
        var imagem = new Bitmap(lado, lado, PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(imagem);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.ScaleTransform(lado / 16f, lado / 16f);

        using (var caneta = new Pen(cor, 1.7f))
        {
            g.DrawArc(caneta, 2.4f, 2.4f, 11.2f, 11.2f, 180, 180);
            g.DrawLine(caneta, 2.4f, 7.9f, 2.4f, 10);
            g.DrawLine(caneta, 13.6f, 7.9f, 13.6f, 10);
        }
        Tema.Preencher(g, new RectangleF(1.5f, 8.4f, 3.8f, 5.8f), 2.6f, cor);
        Tema.Preencher(g, new RectangleF(10.7f, 8.4f, 3.8f, 5.8f), 2.6f, cor);
        return imagem;
    }

    /// <summary>Raio de "carregando". A largura é 2/3 da altura.</summary>
    public static void Raio(Graphics g, float x, float y, float altura, Color cor)
    {
        float u = altura / 12;
        var pontos = new[] { (5.2f, 0.5f), (0.6f, 7.1f), (3.6f, 7.1f), (2.8f, 11.5f), (7.4f, 4.9f), (4.4f, 4.9f) }
            .Select(p => new PointF(x + p.Item1 * u, y + p.Item2 * u))
            .ToArray();
        using var pincel = new SolidBrush(cor);
        using var caneta = new Pen(cor, u) { LineJoin = LineJoin.Round };
        g.FillPolygon(pincel, pontos);
        g.DrawPolygon(caneta, pontos);
    }

    public static void MicrofoneMudo(Graphics g, float x, float y, float altura, Color cor)
    {
        var antes = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(altura / 12, altura / 12);

        using var pincel = new SolidBrush(cor);
        using var caneta = new Pen(cor, 1.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using (var vaoDoRisco = new GraphicsPath())
        {
            vaoDoRisco.AddPolygon(new[] { new PointF(-1.2f, 1.6f), new PointF(0.4f, 0), new PointF(11.2f, 10.8f), new PointF(9.6f, 12.4f) });
            g.SetClip(vaoDoRisco, CombineMode.Exclude);
        }
        using (var capsula = Tema.Arredondado(new RectangleF(3.1f, 0.4f, 3.8f, 6.8f), 3.8f)) g.FillPath(pincel, capsula);
        g.DrawArc(caneta, 1.6f, 2.6f, 6.8f, 6.6f, 0, 180);
        g.DrawLine(caneta, 5, 9.4f, 5, 11.2f);
        g.DrawLine(caneta, 3.2f, 11.3f, 6.8f, 11.3f);
        g.ResetClip();
        g.DrawLine(caneta, 0.4f, 1.4f, 9.6f, 10.8f);
        g.Restore(antes);
    }
}
