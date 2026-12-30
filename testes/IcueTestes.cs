using System;
using Bateria.Dispositivos;
using Xunit;

namespace Testes;

public sealed class IcueTestes
{
    private TimeSpan? aberto = TimeSpan.FromHours(1);
    private TimeSpan agora = TimeSpan.FromMinutes(5);

    private Icue Novo() => new Icue(() => aberto, () => agora);

    [Fact]
    public void Espera_o_icue_reconhecer_o_headset()
    {
        var icue = Novo();
        Assert.False(icue.Ocupado());

        icue.AparelhoMudou();
        Assert.True(icue.Ocupado());

        agora += TimeSpan.FromSeconds(10);
        icue.AparelhoMudou(); // não recomeça a contagem
        agora += TimeSpan.FromSeconds(6);
        Assert.False(icue.Ocupado());
    }

    [Fact]
    public void Espera_o_icue_terminar_de_abrir()
    {
        aberto = TimeSpan.FromSeconds(20);
        Assert.True(Novo().Ocupado());
    }

    [Fact]
    public void Nao_espera_sem_o_icue()
    {
        aberto = null;
        var icue = Novo();
        icue.AparelhoMudou();
        Assert.False(icue.Ocupado());
    }
}
