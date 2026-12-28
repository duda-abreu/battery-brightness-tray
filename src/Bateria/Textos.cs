using System;

namespace Bateria;

internal static class Textos
{
    public static string Duracao(TimeSpan tempo)
    {
        int minutos = (int)Math.Round(tempo.TotalMinutes);
        if (minutos < 60) return $"{minutos} min";
        if (minutos < 600 && minutos % 60 >= 5) return $"{minutos / 60} h {minutos % 60:00}";
        return $"{Math.Round(minutos / 60.0)} h";
    }

    public static string Quando(DateTime utc)
    {
        var local = utc.ToLocalTime();
        if (local.Date == DateTime.Today) return $"às {local:HH:mm}";
        if (local.Date == DateTime.Today.AddDays(-1)) return $"ontem às {local:HH:mm}";
        return $"em {local:dd/MM}";
    }
}
