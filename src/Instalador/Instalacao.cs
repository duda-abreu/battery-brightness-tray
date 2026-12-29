using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading;
using Comum;
using Microsoft.Win32;

namespace Instalador;

/// <summary>Instala só para o usuário atual, sem precisar de administrador.</summary>
internal sealed class Instalacao
{
    public const string Nome = "Bateria e Brilho";

    private const string ChaveDeInicio = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ChaveDeRemocao = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\BateriaEBrilho";
    private const string Desinstalador = "Desinstalar.exe";
    private static readonly string[] Apps = { "Bateria", "Brilho" };

    public static readonly string PastaPadrao = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Nome);

    public Instalacao(string pasta) => Pasta = Path.GetFullPath(pasta);

    public string Pasta { get; }

    private static string PastaDosAtalhos => Environment.GetFolderPath(Environment.SpecialFolder.Programs);

    public bool Contem(string arquivo) =>
        Path.GetFullPath(arquivo).StartsWith(Pasta + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    public void Instalar(bool bateria, bool brilho)
    {
        FecharApps();
        ApagarArquivos();
        Directory.CreateDirectory(Pasta);

        using (var pacote = AbrirPacote())
        {
            foreach (var arquivo in pacote.Entries.Where(a => FazParte(a, bateria, brilho)))
            {
                string destino = Destino(arquivo);
                Directory.CreateDirectory(Path.GetDirectoryName(destino));
                arquivo.ExtractToFile(destino, overwrite: true);
            }
        }
        File.Copy(Assembly.GetExecutingAssembly().Location, Path.Combine(Pasta, Desinstalador), overwrite: true);

        Registrar("Bateria", bateria);
        Registrar("Brilho", brilho);
        RegistrarRemocao();

        // O Bateria primeiro: o Brilho se encosta nele na barra.
        if (bateria) Abrir("Bateria");
        if (brilho) Abrir("Brilho");
    }

    public void Desinstalar()
    {
        FecharApps();
        foreach (string app in Apps) Registrar(app, instalado: false);
        Registry.CurrentUser.DeleteSubKeyTree(ChaveDeRemocao, throwOnMissingSubKey: false);
        ApagarArquivos();

        foreach (string arquivo in new[] { "bateria.txt", "brilho.txt", "historico.csv" })
            File.Delete(Path.Combine(CriarPastaDeOpcoes(), arquivo));
        ApagarSeVazia(Config.Pasta);
    }

    private static ZipArchive AbrirPacote() =>
        new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("pacote.zip"));

    private static bool FazParte(ZipArchiveEntry arquivo, bool bateria, bool brilho)
    {
        if (arquivo.Name.StartsWith("Bateria.") || arquivo.Name == "Leitor.exe") return bateria;
        if (arquivo.Name.StartsWith("Brilho.")) return brilho;
        return arquivo.Name != "";
    }

    private static string CriarPastaDeOpcoes() => Directory.CreateDirectory(Config.Pasta).FullName;

    private string Caminho(string app) => Path.Combine(Pasta, app + ".exe");

    private void Abrir(string app)
    {
        try
        {
            Process.Start(Caminho(app), "--inicio")?.Dispose();
        }
        catch (Win32Exception e)
        {
            throw new IOException($"O {app} foi instalado, mas o Windows não deixou abrir: {e.Message}", e);
        }
    }

    private string Destino(ZipArchiveEntry arquivo) => Path.Combine(Pasta, arquivo.FullName.Replace('/', '\\'));

    /// <summary>Apaga só o que veio no pacote. O que a pessoa tiver posto na pasta fica.</summary>
    private void ApagarArquivos()
    {
        if (!Directory.Exists(Pasta)) return;

        var arquivos = new List<string> { Path.Combine(Pasta, Desinstalador) };
        using (var pacote = AbrirPacote()) arquivos.AddRange(pacote.Entries.Where(a => a.Name != "").Select(Destino));

        foreach (string arquivo in arquivos.Where(File.Exists)) Insistir(() => File.Delete(arquivo));
        foreach (string pasta in arquivos.Select(Path.GetDirectoryName).Distinct().OrderByDescending(p => p.Length)) ApagarSeVazia(pasta);
    }

    private static void ApagarSeVazia(string pasta)
    {
        if (Directory.Exists(pasta) && !Directory.EnumerateFileSystemEntries(pasta).Any()) Directory.Delete(pasta);
    }

    private void FecharApps()
    {
        foreach (var processo in Apps.SelectMany(Process.GetProcessesByName))
        {
            using (processo)
            {
                try
                {
                    if (!Contem(processo.MainModule.FileName)) continue;
                    processo.Kill();
                    processo.WaitForExit(3000);
                }
                catch (Exception e) when (e is Win32Exception or InvalidOperationException)
                {
                    // Já fechou, ou é de outro usuário.
                }
            }
        }
    }

    /// <summary>O Windows demora um instante para soltar o arquivo de um programa que acabou de fechar.</summary>
    private static void Insistir(Action acao)
    {
        for (int tentativa = 1; ; tentativa++)
        {
            try
            {
                acao();
                return;
            }
            catch (Exception e) when (tentativa < 15 && e is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(200);
            }
        }
    }

    private void Registrar(string app, bool instalado)
    {
        string atalho = Path.Combine(PastaDosAtalhos, app + ".lnk");
        using var inicio = Registry.CurrentUser.CreateSubKey(ChaveDeInicio);
        if (!instalado)
        {
            inicio.DeleteValue(app, throwOnMissingValue: false);
            File.Delete(atalho);
            return;
        }

        inicio.SetValue(app, $"\"{Caminho(app)}\" --inicio");
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link = shell.CreateShortcut(atalho);
        link.TargetPath = Caminho(app);
        link.WorkingDirectory = Pasta;
        link.Save();
    }

    private void RegistrarRemocao()
    {
        string desinstalador = Path.Combine(Pasta, Desinstalador);
        string pasta = Pasta == PastaPadrao ? "" : $" --pasta \"{Pasta}\"";
        using var chave = Registry.CurrentUser.CreateSubKey(ChaveDeRemocao);
        chave.SetValue("DisplayName", Nome);
        chave.SetValue("DisplayVersion", Assembly.GetExecutingAssembly().GetName().Version.ToString(3));
        chave.SetValue("DisplayIcon", desinstalador);
        chave.SetValue("InstallLocation", Pasta);
        chave.SetValue("UninstallString", $"\"{desinstalador}\" --desinstalar{pasta}");
        chave.SetValue("QuietUninstallString", $"\"{desinstalador}\" --desinstalar --silencioso{pasta}");
        chave.SetValue("NoModify", 1);
        chave.SetValue("NoRepair", 1);
    }
}
