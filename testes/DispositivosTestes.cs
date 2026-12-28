using System.Collections.Generic;
using System.Linq;
using Bateria.Dispositivos;
using Xunit;

namespace Testes;

public sealed class DispositivosTestes
{
    private static readonly string[] Saida =
    {
        "nome=G Pro\ttipo=outro\tbateria=55\tnivel=\tcarregando=1\tcheio=0\tdormindo=0\tfabricante=046D",
        "nome=Virtuoso\ttipo=headset\tbateria=63\tnivel=\tcarregando=0\tcheio=0\tdormindo=0\tfabricante=1B1C",
        "nome=Teclado\ttipo=outro\tbateria=-1\tnivel=Low\tcarregando=0\tcheio=0\tdormindo=1\tfabricante=3554",
        "linha estranha",
        "FIM",
    };

    [Fact]
    public void Le_a_saida_do_leitor()
    {
        var lista = Leitor.Interpretar(Saida);
        Assert.Equal(new[] { "G Pro", "Virtuoso", "Teclado" }, lista.Select(a => a.Nome));
        Assert.Equal(55, lista[0].Porcentagem);
        Assert.True(lista[0].Carregando);
        Assert.True(lista[1].EhHeadset && lista[1].EhCorsair);
        Assert.Null(lista[2].Porcentagem);
        Assert.Equal("baixa", lista[2].Nivel);
    }

    [Fact]
    public void Lista_cortada_nao_vale() => Assert.Null(Leitor.Interpretar(Saida.Take(2)));

    [Fact]
    public void Junta_sem_repetir_e_lembra_quem_dorme()
    {
        var bluetooth = new List<Aparelho> { new Aparelho { Nome = "g pro", Porcentagem = 50 }, new Aparelho { Nome = "Caixa" } };
        var antes = new List<Aparelho> { new Aparelho { Nome = "Teclado", Porcentagem = 33 } };
        var juntos = Lista.Juntar(Leitor.Interpretar(Saida), bluetooth, antes, temHeadsetPrincipal: true);

        Assert.Equal(new[] { "Caixa", "G Pro", "Teclado" }, juntos.Select(a => a.Nome));
        Assert.Equal(55, juntos[1].Porcentagem);
        Assert.Equal(33, juntos[2].Porcentagem);
    }

    [Theory]
    [InlineData(910, 910, 910)]
    [InlineData(909, 2, 910, 909)]
    [InlineData(null, 2, 2, 2, 2, 2, 2)]
    [InlineData(null, 910, 2, 910, 2, 910, 2)]
    [InlineData(null, 0, 1001, 910, 300, 0, 0)]
    public void Bateria_so_vale_com_duas_leituras_iguais(int? esperado, params int[] respostas)
    {
        var fila = new Queue<int>(respostas);
        Assert.Equal(esperado, HeadsetCorsair.Confirmar(() => fila.Dequeue()));
    }

    [Theory]
    [InlineData(9, 0, 620, true)]   // resposta do alvo pedido
    [InlineData(10, 0, null, false)] // de outro alvo
    [InlineData(9, 5, null, true)]  // o headset recusou a propriedade
    public void Interpreta_resposta_da_corsair(byte alvo, byte status, int? esperado, bool doAlvo)
    {
        byte[] resposta = { 0x01, 0x01, 0x02, status, 0x6C, 0x02, 0, 0 };
        Assert.Equal(esperado, HeadsetCorsair.Interpretar(resposta, resposta.Length, alvo, out bool ehDoAlvo));
        Assert.Equal(doAlvo, ehDoAlvo);
    }
}
