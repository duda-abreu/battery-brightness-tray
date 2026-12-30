using System;
using System.ComponentModel;
using System.Diagnostics;

namespace Bateria.Dispositivos;

/// <summary>
/// O iCUE usa o mesmo receptor. Se alguém pergunta algo ao headset enquanto ele ainda está reconhecendo o
/// aparelho, as respostas se misturam e ele avisa "bateria em nível crítico" sem ser verdade.
/// </summary>
internal sealed class Icue
{
    internal static readonly TimeSpan TempoParaAbrir = TimeSpan.FromSeconds(60);
    internal static readonly TimeSpan TempoParaReconhecer = TimeSpan.FromSeconds(15);

    private readonly Func<TimeSpan?> abertoHa;
    private readonly Func<TimeSpan> relogio;
    private readonly object trava = new object();
    private TimeSpan? mudouEm;

    public Icue() : this(AbertoHa, () => TimeSpan.FromSeconds((double)Stopwatch.GetTimestamp() / Stopwatch.Frequency))
    {
    }

    internal Icue(Func<TimeSpan?> abertoHa, Func<TimeSpan> relogio)
    {
        this.abertoHa = abertoHa;
        this.relogio = relogio;
    }

    /// <summary>Um aparelho foi ligado ou conectado, e o iCUE vai conversar com ele.</summary>
    public void AparelhoMudou()
    {
        // Avisos repetidos não prorrogam a espera, senão ela poderia não acabar.
        lock (trava)
        {
            if (!Reconhecendo) mudouEm = relogio();
        }
    }

    /// <summary>True enquanto é melhor não falar com o headset. Sem o iCUE aberto, nunca espera.</summary>
    public bool Ocupado()
    {
        var aberto = abertoHa();
        if (aberto == null) return false;
        lock (trava) return aberto < TempoParaAbrir || Reconhecendo;
    }

    private bool Reconhecendo => mudouEm != null && relogio() - mudouEm < TempoParaReconhecer;

    private static TimeSpan? AbertoHa()
    {
        TimeSpan? menor = null;
        foreach (var processo in Process.GetProcessesByName("iCUE"))
        {
            using (processo)
            {
                try
                {
                    var tempo = (DateTime.Now - processo.StartTime).Duration();
                    if (menor == null || tempo < menor) menor = tempo;
                }
                catch (Exception e) when (e is InvalidOperationException or Win32Exception)
                {
                    menor ??= TimeSpan.MaxValue; // está aberto, mas o Windows não diz desde quando
                }
            }
        }
        return menor;
    }
}
