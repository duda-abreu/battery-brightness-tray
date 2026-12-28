using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Comum;

namespace Instalador;

/// <summary>
/// Sem argumentos, abre a janela de instalação. Opções:
/// --silencioso instala os dois apps sem perguntar; --desinstalar remove; --pasta escolhe onde instalar.
/// </summary>
internal static class Program
{
    [STAThread]
    private static int Main(string[] argumentos)
    {
        bool silencioso = argumentos.Contains("--silencioso");
        int pasta = Array.IndexOf(argumentos, "--pasta");
        var instalacao = new Instalacao(pasta >= 0 && pasta + 1 < argumentos.Length ? argumentos[pasta + 1] : Instalacao.PastaPadrao);

        Escala.Iniciar();
        Application.EnableVisualStyles();
        try
        {
            if (argumentos.Contains("--desinstalar")) Desinstalar(instalacao, silencioso);
            else if (silencioso) instalacao.Instalar(bateria: true, brilho: true);
            else Application.Run(new Janela(instalacao));
            return 0;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            if (!silencioso) MessageBox.Show(e.Message, Instalacao.Nome, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    private static void Desinstalar(Instalacao instalacao, bool silencioso)
    {
        if (!silencioso && MessageBox.Show(
                "Remover o Bateria e o Brilho deste computador?", Instalacao.Nome,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        // Um programa aberto não consegue apagar o próprio arquivo, então continua a partir de uma cópia.
        if (instalacao.Contem(Application.ExecutablePath))
        {
            string copia = Path.Combine(Path.GetTempPath(), "Desinstalar-Bateria-e-Brilho.exe");
            File.Copy(Application.ExecutablePath, copia, overwrite: true);
            Process.Start(copia, $"--desinstalar --silencioso --pasta \"{instalacao.Pasta}\"");
            return;
        }
        instalacao.Desinstalar();
    }
}
