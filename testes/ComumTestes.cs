using System.IO;
using System.Linq;
using Comum;
using Xunit;

namespace Testes;

public sealed class ComumTestes
{
    [Fact]
    public void Cor_desconhecida_vira_branco()
    {
        Assert.Equal("Branco", Paleta.PorNome(null).Nome);
        Assert.Equal("Branco", Paleta.PorNome("xadrez").Nome);
        Assert.Equal("Azul", Paleta.PorNome("azul").Nome);
    }

    [Fact]
    public void Toda_paleta_tem_texto_claro_em_fundo_escuro() => Assert.All(Paleta.Todas, p =>
    {
        Assert.True(p.Fundo.GetBrightness() < 0.12f);
        Assert.True(p.Texto.GetBrightness() > 0.9f);
    });

    [Fact]
    public void Roda_junta_movimentos_pequenos()
    {
        var roda = new Roda();
        Assert.Equal(new[] { 0, 0, 0, 1, 0 }, new[] { 30, 30, 30, 30, 30 }.Select(roda.Girar));
        Assert.Equal(-1, roda.Girar(-120));
        Assert.Equal(3, roda.Girar(360));
    }

    [Fact]
    public void Config_guarda_e_corrige_valores()
    {
        string arquivo = Path.GetTempFileName();
        try
        {
            File.WriteAllLines(arquivo, new[] { "jogo=250", "filme=abc", "linha solta" });
            var config = new Config(arquivo);
            Assert.Equal(100, config.Numero("jogo", 80, 0, 100));
            Assert.Equal(45, config.Numero("filme", 45, 0, 100));

            config.Gravar("cor", "Verde");
            Assert.Equal("Verde", new Config(arquivo).Texto("cor"));
        }
        finally
        {
            File.Delete(arquivo);
        }
    }
}
