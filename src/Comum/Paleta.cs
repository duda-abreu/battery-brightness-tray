using System;
using System.Drawing;
using System.Linq;

namespace Comum;

/// <summary>
/// Conjunto de cores do app. Todas partem da mesma base e mudam só o matiz, para manter o contraste.
/// </summary>
public sealed class Paleta
{
    private const float SemCor = -1;

    public static readonly Paleta[] Todas =
    {
        new Paleta("Branco", SemCor),
        new Paleta("Rosa", 332),
        new Paleta("Roxo", 268),
        new Paleta("Azul", 212),
        new Paleta("Verde", 152),
        new Paleta("Amarelo", 44),
    };

    public static readonly Color Alerta = Color.FromArgb(0xff, 0x7a, 0x7a);

    private readonly float matiz;

    private Paleta(string nome, float matiz)
    {
        Nome = nome;
        this.matiz = matiz;
        Fundo = Tom(0.06f, 0.10f);
        Linha = Tom(0.03f, 0.17f);
        Botao = Tom(0.13f, 0.20f);
        TextoBotao = Tom(0.75f, 0.83f);
        Destaque = Tom(0.70f, 0.79f);
        Icone = Tom(1f, 0.78f);
        Texto = Tom(0.20f, 0.94f);
        TextoSuave = Tom(0.07f, 0.69f);
        Apagado = Tom(0.05f, 0.57f);
    }

    public string Nome { get; }
    public Color Fundo { get; }
    public Color Linha { get; }
    public Color Botao { get; }
    public Color TextoBotao { get; }
    public Color Destaque { get; }
    public Color Icone { get; }
    public Color Texto { get; }
    public Color TextoSuave { get; }
    public Color Apagado { get; }

    public static Paleta PorNome(string nome) =>
        Todas.FirstOrDefault(p => string.Equals(p.Nome, nome, StringComparison.OrdinalIgnoreCase)) ?? Todas[0];

    private Color Tom(float saturacao, float luz)
    {
        if (matiz == SemCor)
        {
            saturacao = 0;
            if (luz > 0.7f) luz = 0.94f;
        }

        float q = luz < 0.5f ? luz * (1 + saturacao) : luz + saturacao - luz * saturacao;
        float p = 2 * luz - q;
        float h = Math.Max(0, matiz) / 360;
        return Color.FromArgb(Canal(p, q, h + 1 / 3f), Canal(p, q, h), Canal(p, q, h - 1 / 3f));
    }

    private static int Canal(float p, float q, float t)
    {
        if (t < 0) t += 1;
        if (t > 1) t -= 1;

        float v = p;
        if (t < 1 / 6f) v = p + (q - p) * 6 * t;
        else if (t < 1 / 2f) v = q;
        else if (t < 2 / 3f) v = p + (q - p) * (2 / 3f - t) * 6;
        return (int)Math.Round(v * 255);
    }
}
