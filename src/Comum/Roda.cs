using System;

namespace Comum;

/// <summary>Junta os movimentos da roda até dar um passo inteiro. Touchpads mandam muitos movimentos pequenos.</summary>
public sealed class Roda
{
    private const int UmPasso = 120;
    private int acumulado;

    /// <summary>Passos completos desde a última vez: positivo para cima, negativo para baixo.</summary>
    public int Girar(int movimento)
    {
        if (Math.Sign(movimento) != Math.Sign(acumulado)) acumulado = 0;
        acumulado += movimento;
        int passos = acumulado / UmPasso;
        acumulado %= UmPasso;
        return passos;
    }
}
