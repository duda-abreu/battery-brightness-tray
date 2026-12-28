using System;
using System.IO;
using Comum;

namespace Brilho;

internal static class Program
{
    [STAThread]
    private static void Main(string[] argumentos) =>
        Aplicativo.Executar("Brilho", argumentos, () => new Painel(new Config(Path.Combine(Config.Pasta, "brilho.txt"))));
}
