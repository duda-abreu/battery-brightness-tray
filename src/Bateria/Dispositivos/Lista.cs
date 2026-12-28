using System;
using System.Collections.Generic;
using System.Linq;

namespace Bateria.Dispositivos;

internal static class Lista
{
    private const int Maximo = 8;

    /// <summary>Junta os aparelhos do leitor e do Bluetooth sem repetir.</summary>
    /// <param name="anteriores">Lista de antes, para manter a última bateria de quem está dormindo.</param>
    /// <param name="temHeadsetPrincipal">O headset Corsair já aparece no alto do painel e fica fora da lista.</param>
    public static List<Aparelho> Juntar(
        IEnumerable<Aparelho> doLeitor, IEnumerable<Aparelho> doBluetooth, IReadOnlyCollection<Aparelho> anteriores, bool temHeadsetPrincipal)
    {
        var juntos = doLeitor.Where(a => !(temHeadsetPrincipal && a.EhCorsair && a.EhHeadset)).ToList();
        foreach (var aparelho in juntos.Where(a => a.Dormindo))
            aparelho.Porcentagem ??= Achar(anteriores, aparelho.Nome)?.Porcentagem;

        foreach (var aparelho in doBluetooth)
        {
            var repetido = Achar(juntos, aparelho.Nome);
            if (repetido == null) juntos.Add(aparelho);
            else repetido.Porcentagem ??= aparelho.Porcentagem;
        }
        return juntos.OrderBy(a => a.Nome, StringComparer.CurrentCultureIgnoreCase).Take(Maximo).ToList();
    }

    private static Aparelho Achar(IEnumerable<Aparelho> lista, string nome) =>
        lista.FirstOrDefault(a => string.Equals(a.Nome, nome, StringComparison.CurrentCultureIgnoreCase));
}
