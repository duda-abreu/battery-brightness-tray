using System;
using System.IO;
using Comum;

namespace Bateria;

internal static class Program
{
    [STAThread]
    private static void Main(string[] argumentos) => Aplicativo.Executar("Bateria", argumentos, () => new Painel(
        new Config(Path.Combine(Config.Pasta, "bateria.txt")),
        new Historico(Path.Combine(Config.Pasta, "historico.csv"), DateTime.UtcNow)));
}
