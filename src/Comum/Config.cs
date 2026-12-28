using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Comum;

/// <summary>Arquivo de opções no formato "chave=valor", um por linha.</summary>
public sealed class Config
{
    public static readonly string Pasta =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Bateria e Brilho");

    private readonly string arquivo;
    private readonly SortedDictionary<string, string> valores = new SortedDictionary<string, string>();

    public Config(string arquivo)
    {
        this.arquivo = arquivo;
        if (!File.Exists(arquivo)) return;

        foreach (string linha in File.ReadAllLines(arquivo))
        {
            int igual = linha.IndexOf('=');
            if (igual > 0) valores[linha.Substring(0, igual).Trim()] = linha.Substring(igual + 1).Trim();
        }
    }

    public string Texto(string chave) => valores.TryGetValue(chave, out string valor) ? valor : null;

    public int Numero(string chave, int padrao, int minimo, int maximo) =>
        int.TryParse(Texto(chave), out int valor) ? Math.Max(minimo, Math.Min(maximo, valor)) : padrao;

    public void Gravar(string chave, object valor)
    {
        valores[chave] = valor.ToString();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(arquivo));
            File.WriteAllLines(arquivo, valores.Select(v => $"{v.Key}={v.Value}"));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Sem permissão ou disco cheio: a opção vale até fechar o app.
        }
    }
}
