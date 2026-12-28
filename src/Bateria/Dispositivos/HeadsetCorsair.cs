using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Bateria.Dispositivos;

/// <summary>
/// Headsets Corsair que falam o protocolo Bragi, como o Virtuoso.
/// Pedido: 02 alvo 02 propriedade. Resposta: 01 origem 02 status valor (4 bytes).
/// Referências: ckb-next (usb_bragi.c) e Wireless-Device-Battery-Monitor (corsair.cpp).
/// </summary>
internal static class HeadsetCorsair
{
    private const int Fabricante = 0x1B1C, PaginaDeUso = 0xFF42, Tamanho = 64;
    private const byte Bateria = 0x0F, Carga = 0x10, AparelhosLigados = 0x36;
    private const byte Receptor = 0x08;
    private const int Carregando = 1, Cheio = 3;

    /// <param name="lerBateria">False só pergunta ao receptor se o headset está ligado, sem acordar o headset.</param>
    public static EstadoDoHeadset Ler(bool lerBateria)
    {
        var estado = new EstadoDoHeadset();
        foreach (string caminho in InterfaceHid.Procurar(Fabricante, PaginaDeUso, Tamanho))
        {
            using var usb = InterfaceHid.Abrir(caminho, Tamanho);
            if (usb == null) continue;

            estado.TemReceptor = true;
            foreach (byte alvo in AcharAlvos(usb))
            {
                if (alvo != Receptor)
                {
                    estado.Ligado = true;
                    if (!lerBateria) return estado;
                }
                if (LerBateria(usb, alvo, estado)) return estado;
            }
        }
        return estado;
    }

    /// <summary>Valor da resposta, ou null se ela for de outro alvo ou recusar o pedido.</summary>
    internal static int? Interpretar(byte[] resposta, int tamanho, byte alvo, out bool ehDoAlvo)
    {
        ehDoAlvo = tamanho >= 8 && resposta[2] == 0x02 && resposta[1] == (alvo & 0x07);
        return ehDoAlvo && resposta[3] == 0 ? BitConverter.ToInt32(resposta, 4) : null;
    }

    /// <summary>
    /// A resposta não diz a qual propriedade pertence, e o iCUE conversa com o mesmo receptor. Um código de
    /// carga (0 a 3) pode chegar no lugar da bateria, então só vale quando duas leituras seguidas combinam.
    /// </summary>
    internal static int? Confirmar(Func<int?> ler)
    {
        const int minimo = 10, maximo = 1000, tolerancia = 20, tentativas = 6;
        int? anterior = null;
        for (int i = 0; i < tentativas; i++)
        {
            int? lida = ler();
            if (lida is < minimo or > maximo) lida = null;
            if (lida != null && anterior != null && Math.Abs(lida.Value - anterior.Value) <= tolerancia) return lida;
            anterior = lida;
        }
        return null;
    }

    private static List<byte> AcharAlvos(InterfaceHid usb)
    {
        var alvos = new List<byte>();
        int? ligados = Pedir(usb, Receptor, AparelhosLigados);
        if (ligados == null)
        {
            alvos.Add(Receptor); // pelo cabo não há receptor: o próprio headset responde
            return alvos;
        }

        for (int i = 1; i <= 7; i++)
        {
            if ((ligados.Value >> i & 1) != 0) alvos.Add((byte)(Receptor | i));
        }
        return alvos;
    }

    private static bool LerBateria(InterfaceHid usb, byte alvo, EstadoDoHeadset estado)
    {
        int? milesimos = Confirmar(() => Pedir(usb, alvo, Bateria));
        if (milesimos == null) return false;

        int? carga = Pedir(usb, alvo, Carga);
        estado.Ligado = true;
        estado.Porcentagem = milesimos / 10.0;
        estado.Cheio = carga == Cheio;
        estado.Carregando = carga is Carregando or Cheio;
        return true;
    }

    private static int? Pedir(InterfaceHid usb, byte alvo, byte propriedade)
    {
        const int limiteMs = 400;
        var dados = new byte[Tamanho];
        dados[0] = 0x02;
        dados[1] = alvo;
        dados[2] = 0x02;
        dados[3] = propriedade;
        if (!usb.Enviar(dados, limiteMs)) return null;

        var relogio = Stopwatch.StartNew();
        while (relogio.ElapsedMilliseconds < limiteMs)
        {
            int lidos = usb.Receber(dados, (int)Math.Max(1, limiteMs - relogio.ElapsedMilliseconds));
            if (lidos < 0) return null;
            int? valor = Interpretar(dados, lidos, alvo, out bool ehDoAlvo);
            if (ehDoAlvo) return valor;
        }
        return null;
    }
}
