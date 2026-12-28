using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace Bateria.Dispositivos;

/// <summary>
/// Conversa com o Leitor.exe, que conhece aparelhos de outras marcas. Ele fica aberto entre as leituras
/// porque os drivers lembram quem já responderam, para não acordar aparelhos à toa.
/// </summary>
internal sealed class Leitor : IDisposable
{
    private const string FimDaLista = "FIM";
    private static readonly TimeSpan Limite = TimeSpan.FromSeconds(40);

    private readonly string caminho;
    private Process processo;

    public Leitor(string caminho) => this.caminho = caminho;

    /// <summary>Devolve null se não deu para ler agora.</summary>
    public List<Aparelho> Listar()
    {
        if (!File.Exists(caminho)) return new List<Aparelho>();
        try
        {
            if (processo == null || processo.HasExited) Abrir();
            using var travou = new Timer(_ => Encerrar(), null, Limite, Timeout.InfiniteTimeSpan);
            processo.StandardInput.WriteLine();
            processo.StandardInput.Flush();
            return Interpretar(LerLinhas(processo.StandardOutput));
        }
        catch (Exception e) when (e is IOException or InvalidOperationException or Win32Exception)
        {
            return null;
        }
    }

    public void Dispose()
    {
        if (processo == null) return;
        try
        {
            processo.StandardInput.Close(); // sem entrada, ele termina sozinho
            if (!processo.WaitForExit(1500)) Encerrar();
        }
        catch (Exception e) when (e is IOException or InvalidOperationException)
        {
            // Já tinha fechado.
        }
        processo.Dispose();
    }

    /// <summary>Lê as linhas "chave=valor" separadas por tabulação. Null se a lista veio cortada.</summary>
    internal static List<Aparelho> Interpretar(IEnumerable<string> linhas)
    {
        var aparelhos = new List<Aparelho>();
        foreach (string linha in linhas)
        {
            if (linha == FimDaLista) return aparelhos;

            var campos = Separar(linha);
            if (!campos.TryGetValue("nome", out string nome) || nome == "") continue;
            aparelhos.Add(new Aparelho
            {
                Nome = nome,
                Porcentagem = int.TryParse(campos["bateria"], out int valor) && valor is >= 0 and <= 100 ? valor : null,
                Nivel = Traduzir(campos["nivel"]),
                Carregando = campos["carregando"] == "1",
                Cheio = campos["cheio"] == "1",
                Dormindo = campos["dormindo"] == "1",
                EhHeadset = campos["tipo"] == "headset",
                EhCorsair = campos["fabricante"] == "1B1C",
            });
        }
        return null;
    }

    private void Abrir()
    {
        processo?.Dispose();
        processo = Process.Start(new ProcessStartInfo(caminho)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.UTF8,
        });
    }

    private void Encerrar()
    {
        try
        {
            processo.Kill();
        }
        catch (Exception e) when (e is InvalidOperationException or Win32Exception)
        {
            // Já tinha fechado.
        }
    }

    private static IEnumerable<string> LerLinhas(TextReader saida)
    {
        string linha;
        while ((linha = saida.ReadLine()) != null) yield return linha;
    }

    private static Dictionary<string, string> Separar(string linha)
    {
        var campos = new Dictionary<string, string>
        {
            ["bateria"] = "", ["nivel"] = "", ["carregando"] = "", ["cheio"] = "", ["dormindo"] = "", ["tipo"] = "", ["fabricante"] = "",
        };
        foreach (string campo in linha.Split('\t'))
        {
            int igual = campo.IndexOf('=');
            if (igual > 0) campos[campo.Substring(0, igual)] = campo.Substring(igual + 1).Trim();
        }
        return campos;
    }

    private static string Traduzir(string nivel) => nivel.ToLowerInvariant() switch
    {
        "" => null,
        "full" => "cheia",
        "high" or "good" => "alta",
        "medium" => "média",
        "low" => "baixa",
        "critical" or "empty" => "no fim",
        _ => nivel,
    };
}
