using System.Linq;

namespace Bateria;

/// <summary>Decide quando avisar sobre a bateria de um aparelho, sem repetir o mesmo aviso.</summary>
internal sealed class Alerta
{
    private const int NenhumAviso = 101;

    private readonly string aparelho;
    private int menorAviso = NenhumAviso;
    private bool avisouCheio;

    public Alerta(string aparelho) => this.aparelho = aparelho;

    /// <param name="limite">Porcentagem do primeiro aviso. Depois dele vêm 10% e 5%. Zero desliga.</param>
    public string Verificar(int porcentagem, bool carregando, bool cheio, int limite)
    {
        if (carregando)
        {
            menorAviso = NenhumAviso;
            if (!cheio || avisouCheio) return null;
            avisouCheio = true;
            return limite > 0 ? $"{aparelho} carregado" : null;
        }

        avisouCheio = false;
        if (porcentagem > limite + 5) menorAviso = NenhumAviso;

        int nivel = new[] { limite, 10, 5 }
            .Where(n => n <= limite && porcentagem <= n)
            .DefaultIfEmpty(NenhumAviso)
            .Min();
        if (limite == 0 || nivel >= menorAviso) return null;

        menorAviso = nivel;
        return $"{aparelho} com {porcentagem}% de bateria";
    }
}
