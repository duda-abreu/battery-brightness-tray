using Bateria;
using Xunit;

namespace Testes;

public sealed class AlertaTestes
{
    private readonly Alerta alerta = new Alerta("Headset");

    [Fact]
    public void Avisa_uma_vez_em_cada_nivel()
    {
        Assert.Null(Usando(25));
        Assert.Equal("Headset com 20% de bateria", Usando(20));
        Assert.Null(Usando(19));
        Assert.Null(Usando(21));
        Assert.Null(Usando(19));
        Assert.NotNull(Usando(10));
        Assert.Null(Usando(9));
        Assert.NotNull(Usando(5));
        Assert.Null(Usando(4));
    }

    [Fact]
    public void Volta_a_avisar_depois_de_carregar()
    {
        Usando(20);
        Assert.Null(alerta.Verificar(50, true, false, 20));
        Assert.Equal("Headset carregado", alerta.Verificar(100, true, true, 20));
        Assert.Null(alerta.Verificar(100, true, true, 20));
        Assert.NotNull(Usando(18));
    }

    [Fact]
    public void Respeita_o_limite_escolhido()
    {
        Assert.Null(alerta.Verificar(3, false, false, 0));
        Assert.Null(alerta.Verificar(100, true, true, 0));
        Assert.Null(alerta.Verificar(15, false, false, 10));
        Assert.NotNull(alerta.Verificar(9, false, false, 10));
    }

    private string Usando(int porcentagem) => alerta.Verificar(porcentagem, false, false, 20);
}
