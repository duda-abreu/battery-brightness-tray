using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Comum;

public enum Peso { Normal, SemiNegrito, Negrito }

/// <summary>Cores e fontes em uso, e os desenhos básicos feitos com elas.</summary>
public static class Tema
{
    private static readonly PrivateFontCollection Colecao = CarregarFontes();
    private static readonly FontFamily Inter = Familia("Inter") ?? new FontFamily("Segoe UI");
    private static readonly FontFamily InterSemi = Familia("Inter SemiBold") ?? Inter;
    private static readonly Dictionary<(Peso, float), Font> Cache = new Dictionary<(Peso, float), Font>();

    private static readonly StringFormat Formato = new StringFormat(StringFormat.GenericTypographic)
    {
        FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoClip,
    };

    public static Paleta Cores { get; set; } = Paleta.Todas[0];

    public static Font Fonte(Peso peso, float tamanho)
    {
        if (Cache.TryGetValue((peso, tamanho), out var fonte)) return fonte;

        var familia = peso == Peso.SemiNegrito ? InterSemi : Inter;
        var estilo = peso == Peso.Negrito ? FontStyle.Bold : FontStyle.Regular;
        return Cache[(peso, tamanho)] = new Font(familia, tamanho * Escala.Fator, estilo, GraphicsUnit.Pixel);
    }

    public static void Preparar(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
    }

    public static float Largura(Graphics g, string texto, Font fonte) =>
        g.MeasureString(texto, fonte, 9999, Formato).Width;

    public static float Altura(Graphics g, Font fonte) => g.MeasureString("0", fonte, 9999, Formato).Height;

    /// <summary>Escreve e devolve onde o texto terminou.</summary>
    public static float Escrever(Graphics g, string texto, Font fonte, Color cor, float x, float y)
    {
        using (var pincel = new SolidBrush(cor)) g.DrawString(texto, fonte, pincel, x, y, Formato);
        return x + Largura(g, texto, fonte);
    }

    public static void EscreverADireita(Graphics g, string texto, Font fonte, Color cor, float direita, float y) =>
        Escrever(g, texto, fonte, cor, direita - Largura(g, texto, fonte), y);

    public static void EscreverNoCentro(Graphics g, string texto, Font fonte, Color cor, RectangleF area)
    {
        var medida = g.MeasureString(texto, fonte, 9999, Formato);
        Escrever(g, texto, fonte, cor, area.X + (area.Width - medida.Width) / 2, area.Y + (area.Height - medida.Height) / 2);
    }

    public static GraphicsPath Arredondado(RectangleF r, float diametro)
    {
        float d = Math.Min(diametro, Math.Min(r.Width, r.Height));
        var caminho = new GraphicsPath();
        caminho.AddArc(r.X, r.Y, d, d, 180, 90);
        caminho.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        caminho.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        caminho.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        caminho.CloseFigure();
        return caminho;
    }

    public static void Preencher(Graphics g, RectangleF r, float diametro, Color cor)
    {
        using var caminho = Arredondado(r, diametro);
        using var pincel = new SolidBrush(cor);
        g.FillPath(pincel, caminho);
    }

    public static void Contornar(Graphics g, RectangleF r, float diametro, Color cor, float espessura)
    {
        using var caminho = Arredondado(r, diametro);
        using var caneta = new Pen(cor, espessura);
        g.DrawPath(caneta, caminho);
    }

    public static void Aplicar(Control controle)
    {
        controle.BackColor = Cores.Fundo;
        foreach (Control filho in controle.Controls) Aplicar(filho);
        controle.Invalidate();
    }

    private static PrivateFontCollection CarregarFontes()
    {
        var colecao = new PrivateFontCollection();
        string pasta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fontes");
        if (Directory.Exists(pasta))
        {
            foreach (string arquivo in Directory.GetFiles(pasta, "*.ttf")) colecao.AddFontFile(arquivo);
        }
        return colecao;
    }

    private static FontFamily Familia(string nome) => Colecao.Families.FirstOrDefault(f => f.Name == nome);
}
