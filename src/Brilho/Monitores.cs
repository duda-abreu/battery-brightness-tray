using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace Brilho;

/// <summary>Lê e muda o brilho dos monitores por DDC/CI.</summary>
internal static class Monitores
{
    private const byte Brilho = 0x10;
    private const int Tentativas = 4; // monitores costumam ignorar comandos seguidos

    /// <summary>Brilho, de 0 a 100, do primeiro monitor que responder. Null se nenhum responder.</summary>
    public static int? Ler()
    {
        int? porcentagem = null;
        ParaCada(monitor =>
        {
            if (porcentagem == null && LerDe(monitor, out uint atual, out uint maximo))
                porcentagem = (int)Math.Round(atual * 100.0 / maximo);
        });
        return porcentagem;
    }

    /// <summary>Muda o brilho de todos. Devolve false se nenhum aceitar.</summary>
    public static bool Mudar(int porcentagem)
    {
        bool algumAceitou = false;
        ParaCada(monitor =>
        {
            if (!LerDe(monitor, out uint atual, out uint maximo)) return;
            uint novo = (uint)Math.Round(porcentagem * maximo / 100.0);
            algumAceitou |= novo == atual || Tentar(() => SetVCPFeature(monitor, Brilho, novo));
        });
        return algumAceitou;
    }

    private static bool LerDe(IntPtr monitor, out uint atual, out uint maximo)
    {
        uint a = 0, m = 0;
        bool leu = Tentar(() => GetVCPFeatureAndVCPFeatureReply(monitor, Brilho, IntPtr.Zero, out a, out m) && m > 0);
        atual = a;
        maximo = m;
        return leu;
    }

    private static bool Tentar(Func<bool> acao)
    {
        for (int i = 0; i < Tentativas; i++)
        {
            if (acao()) return true;
            Thread.Sleep(120);
        }
        return false;
    }

    private static void ParaCada(Action<IntPtr> acao)
    {
        var telas = new List<IntPtr>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (tela, _, _, _) => { telas.Add(tela); return true; }, IntPtr.Zero);

        foreach (var tela in telas)
        {
            if (!GetNumberOfPhysicalMonitorsFromHMONITOR(tela, out uint quantos) || quantos == 0) continue;
            var monitores = new MonitorFisico[quantos];
            if (!GetPhysicalMonitorsFromHMONITOR(tela, quantos, monitores)) continue;
            try
            {
                foreach (var monitor in monitores) acao(monitor.Handle);
            }
            finally
            {
                DestroyPhysicalMonitors(quantos, monitores);
            }
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorFisico
    {
        public IntPtr Handle;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Descricao;
    }

    private delegate bool AoAcharTela(IntPtr tela, IntPtr dc, IntPtr area, IntPtr dados);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr recorte, AoAcharTela aoAchar, IntPtr dados);

    [DllImport("dxva2.dll")]
    private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr tela, out uint quantos);

    [DllImport("dxva2.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr tela, uint quantos, [Out] MonitorFisico[] monitores);

    [DllImport("dxva2.dll")]
    private static extern bool DestroyPhysicalMonitors(uint quantos, MonitorFisico[] monitores);

    [DllImport("dxva2.dll")]
    private static extern bool GetVCPFeatureAndVCPFeatureReply(IntPtr monitor, byte codigo, IntPtr tipo, out uint atual, out uint maximo);

    [DllImport("dxva2.dll")]
    private static extern bool SetVCPFeature(IntPtr monitor, byte codigo, uint valor);
}
