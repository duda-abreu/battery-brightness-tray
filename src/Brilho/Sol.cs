using System.Drawing;
using System.Drawing.Imaging;
using Comum;

namespace Brilho;

/// <summary>Ícone do app: um sol em pixel art de 16x16.</summary>
internal static class Sol
{
    private static readonly string[] Pixels =
    {
        ".......##.......",
        ".......##.......",
        "..##........##..",
        "..##........##..",
        ".....######.....",
        "....########....",
        "....#oo#####....",
        "##..#o######..##",
        "##..########..##",
        "....########....",
        "....########....",
        ".....######.....",
        "..##........##..",
        "..##........##..",
        ".......##.......",
        ".......##.......",
    };

    public static Bitmap Desenhar(int lado)
    {
        var imagem = new Bitmap(lado, lado, PixelFormat.Format32bppPArgb);
        for (int y = 0; y < lado; y++)
        {
            for (int x = 0; x < lado; x++)
            {
                char pixel = Pixels[y * 16 / lado][x * 16 / lado];
                if (pixel != '.') imagem.SetPixel(x, y, pixel == 'o' ? Tema.Cores.Texto : Tema.Cores.Icone);
            }
        }
        return imagem;
    }
}
