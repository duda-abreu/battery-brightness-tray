namespace Bateria.Dispositivos;

/// <summary>Um aparelho sem fio e o que ele informou sobre a bateria.</summary>
internal sealed class Aparelho
{
    public string Nome { get; set; }

    /// <summary>Null quando o aparelho não informa a porcentagem.</summary>
    public int? Porcentagem { get; set; }

    /// <summary>Nível aproximado ("alta", "baixa"), para quem não informa a porcentagem.</summary>
    public string Nivel { get; set; }

    public bool Carregando { get; set; }
    public bool Cheio { get; set; }
    public bool Dormindo { get; set; }
    public bool EhHeadset { get; set; }
    public bool EhCorsair { get; set; }
}

/// <summary>Estado do headset principal.</summary>
internal sealed class EstadoDoHeadset
{
    public bool TemReceptor { get; set; }
    public bool Ligado { get; set; }
    public bool Carregando { get; set; }
    public bool Cheio { get; set; }
    public double? Porcentagem { get; set; }
}
