using System;
using System.IO;
using Bateria;
using Xunit;

namespace Testes;

public sealed class HistoricoTestes : IDisposable
{
    private static readonly DateTime Inicio = new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
    private readonly string arquivo = Path.GetTempFileName();

    public void Dispose() => File.Delete(arquivo);

    [Fact]
    public void Estima_tempo_restante_pelo_ritmo_de_uso()
    {
        var historico = ComDescarga();
        // Gastou 12% em 2 h e está com 68%.
        Assert.Equal(68 * 2 / 12.0, historico.TempoRestante(Inicio.AddHours(2)).Value.TotalHours, 2);
    }

    [Fact]
    public void Tempo_desligado_nao_conta_como_uso()
    {
        var historico = ComDescarga();
        historico.Adicionar(new Registro(Inicio.AddHours(14), 60, false));
        Assert.Equal(60 * 2 / 12.0, historico.TempoRestante(Inicio.AddHours(14)).Value.TotalHours, 2);
        Assert.Equal(TimeSpan.FromHours(2), historico.UsoDesde(Inicio));
    }

    [Fact]
    public void Recalcula_ao_comecar_a_carregar()
    {
        var historico = ComDescarga();
        var tomada = Inicio.AddHours(2).AddMinutes(2);
        historico.Adicionar(new Registro(tomada, 68, true));
        Assert.Null(historico.TempoRestante(tomada));

        for (int i = 1; i <= 30; i++) historico.Adicionar(new Registro(tomada.AddMinutes(2 * i), 60 + i, true));
        Assert.NotNull(historico.TempoRestante(tomada.AddHours(1)));
    }

    [Fact]
    public void Aproveita_o_ritmo_de_antes_da_carga()
    {
        var historico = ComDescarga();
        for (int i = 1; i <= 30; i++) historico.Adicionar(new Registro(Inicio.AddMinutes(120 + i), 68 + i, true));
        var solto = Inicio.AddMinutes(152);
        historico.Adicionar(new Registro(solto, 98, false));
        Assert.Equal(98 * 2 / 12.0, historico.TempoRestante(solto).Value.TotalHours, 2);
    }

    [Fact]
    public void Nao_estima_com_pouca_variacao()
    {
        var historico = new Historico(arquivo, Inicio);
        for (int i = 0; i <= 20; i++) historico.Adicionar(new Registro(Inicio.AddMinutes(2 * i), 80 - i * 0.1, false));
        Assert.Null(historico.TempoRestante(Inicio.AddMinutes(40)));
    }

    [Fact]
    public void Uso_conta_so_a_partir_do_inicio_pedido() =>
        Assert.Equal(TimeSpan.FromHours(1), ComDescarga().UsoDesde(Inicio.AddHours(1)));

    [Fact]
    public void Descarta_linhas_velhas_ou_estragadas_ao_abrir()
    {
        File.WriteAllLines(arquivo, new[]
        {
            "2025-12-01T10:00:00Z;50;0", "lixo", "2026-01-10T11:00:00Z;200;0", "2026-01-10T11:10:00Z;0.2;0", "2026-01-10T11:30:00Z;45.5;1", "2026-01-10T11:40:00Z;44;0",
        });
        var historico = new Historico(arquivo, Inicio);

        Assert.Equal(2, historico.Registros.Count);
        Assert.Equal(45.5, historico.Registros[0].Porcentagem);
        Assert.True(historico.Registros[0].Carregando);
        Assert.Equal(2, File.ReadAllLines(arquivo).Length);
    }

    [Fact]
    public void Guarda_o_que_foi_adicionado()
    {
        new Historico(arquivo, Inicio).Adicionar(new Registro(Inicio, 73.2, false));
        Assert.Equal(73.2, new Historico(arquivo, Inicio).Ultimo.Porcentagem);
    }

    [Theory]
    [InlineData(30, "30 min")]
    [InlineData(135, "2 h 15")]
    [InlineData(180, "3 h")]
    [InlineData(678, "11 h")]
    public void Escreve_duracao(int minutos, string esperado) =>
        Assert.Equal(esperado, Textos.Duracao(TimeSpan.FromMinutes(minutos)));

    private Historico ComDescarga()
    {
        var historico = new Historico(arquivo, Inicio);
        for (int i = 0; i <= 60; i++) historico.Adicionar(new Registro(Inicio.AddMinutes(2 * i), 80 - i * 0.2, false));
        return historico;
    }
}
