using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Bateria;

internal sealed class Registro
{
    public Registro(DateTime quando, double porcentagem, bool carregando)
    {
        Quando = quando;
        Porcentagem = porcentagem;
        Carregando = carregando;
    }

    public DateTime Quando { get; } // UTC
    public double Porcentagem { get; }
    public bool Carregando { get; }
}

/// <summary>Leituras do headset nos últimos 14 dias, guardadas em CSV.</summary>
internal sealed class Historico
{
    /// <summary>Sem leitura por mais tempo que isto, o headset estava desligado.</summary>
    public static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(10);

    private static readonly TimeSpan Validade = TimeSpan.FromDays(14);
    private readonly string arquivo;
    private readonly List<Registro> registros = new List<Registro>();

    public Historico(string arquivo, DateTime agora)
    {
        this.arquivo = arquivo;
        if (!File.Exists(arquivo)) return;

        string[] linhas = File.ReadAllLines(arquivo);
        foreach (string linha in linhas)
        {
            var registro = Ler(linha);
            if (registro != null && registro.Quando > agora - Validade && registro.Quando <= agora && VemDepois(registro))
                registros.Add(registro);
        }
        if (registros.Count < linhas.Length) Gravar(() => File.WriteAllLines(arquivo, registros.Select(Linha)));
    }

    public IReadOnlyList<Registro> Registros => registros;
    public Registro Ultimo => registros.Count > 0 ? registros[registros.Count - 1] : null;

    public void Adicionar(Registro registro)
    {
        if (!VemDepois(registro)) return;
        registros.Add(registro);
        Gravar(() => File.AppendAllText(arquivo, Linha(registro) + Environment.NewLine));
    }

    /// <summary>Tempo até acabar (ou encher), pelo ritmo de uso real. Null enquanto não dá para saber.</summary>
    public TimeSpan? TempoRestante(DateTime agora)
    {
        if (Ultimo == null) return null;

        double variacao = 0;
        var emUso = TimeSpan.Zero;
        for (int i = registros.Count - 1; i > 0; i--)
        {
            Registro antes = registros[i - 1], depois = registros[i];
            bool foiCarregado = !Ultimo.Carregando && depois.Porcentagem > antes.Porcentagem + 2;
            if (antes.Carregando != Ultimo.Carregando || foiCarregado || agora - antes.Quando > TimeSpan.FromHours(72)) break;

            var passou = depois.Quando - antes.Quando;
            if (passou > Intervalo) continue;
            emUso += passou;
            variacao += Math.Abs(depois.Porcentagem - antes.Porcentagem) * Math.Sign(
                Ultimo.Carregando ? depois.Porcentagem - antes.Porcentagem : antes.Porcentagem - depois.Porcentagem);
        }

        if (variacao < 5 || emUso < TimeSpan.FromMinutes(20)) return null;
        double falta = Ultimo.Carregando ? 100 - Ultimo.Porcentagem : Ultimo.Porcentagem;
        return TimeSpan.FromHours(falta * emUso.TotalHours / variacao);
    }

    public TimeSpan UsoDesde(DateTime inicio)
    {
        var total = TimeSpan.Zero;
        for (int i = registros.Count - 1; i > 0 && registros[i].Quando > inicio; i--)
        {
            DateTime antes = registros[i - 1].Quando, depois = registros[i].Quando;
            if (depois - antes <= Intervalo) total += depois - (antes > inicio ? antes : inicio);
        }
        return total;
    }

    private bool VemDepois(Registro registro) => Ultimo == null || registro.Quando > Ultimo.Quando;

    private static string Linha(Registro r) => string.Format(
        CultureInfo.InvariantCulture, "{0:yyyy-MM-ddTHH:mm:ssZ};{1:0.#};{2}", r.Quando, r.Porcentagem, r.Carregando ? 1 : 0);

    private static Registro Ler(string linha)
    {
        const DateTimeStyles utc = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;
        string[] campos = linha.Split(';');
        if (campos.Length != 3 ||
            !DateTime.TryParse(campos[0], CultureInfo.InvariantCulture, utc, out var quando) ||
            !double.TryParse(campos[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double porcentagem) ||
            porcentagem < 1 || porcentagem > 100) return null;
        return new Registro(quando, porcentagem, campos[2] == "1");
    }

    private void Gravar(Action gravar)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(arquivo));
            gravar();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Sem disco, o gráfico continua valendo até fechar o app.
        }
    }
}
