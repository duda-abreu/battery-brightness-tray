using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace Bateria;

/// <summary>Microfone e volume do headset no Windows (Core Audio).</summary>
internal static class SomDoHeadset
{
    private const string Marca = "corsair";
    private const int Saida = 0, Entrada = 1;

    private static readonly Guid IdDoVolume = typeof(IAudioEndpointVolume).GUID;
    private static Guid semOrigem = Guid.Empty;

    /// <summary>Null se o headset não tem microfone ativo.</summary>
    public static bool? MicrofoneMudo() => ComDispositivos(Entrada, microfones =>
        microfones.Count == 0 ? (bool?)null : microfones.All(m => m.GetMute(out bool mudo) == 0 && mudo));

    public static bool? AlternarMicrofone()
    {
        bool mudo = MicrofoneMudo() != true;
        ComDispositivos(Entrada, microfones =>
        {
            foreach (var microfone in microfones) microfone.SetMute(mudo, ref semOrigem);
            return true;
        });
        return MicrofoneMudo();
    }

    /// <summary>Devolve o volume novo, de 0 a 100, ou null se o headset não está ativo.</summary>
    public static int? MudarVolume(int diferenca) => ComDispositivos(Saida, saidas =>
    {
        if (saidas.Count == 0 || saidas[0].GetMasterVolumeLevelScalar(out float atual) != 0) return (int?)null;
        int novo = Math.Max(0, Math.Min(100, (int)Math.Round(atual * 100) + diferenca));
        saidas[0].SetMasterVolumeLevelScalar(novo / 100f, ref semOrigem);
        return novo;
    });

    private static T ComDispositivos<T>(int fluxo, Func<List<IAudioEndpointVolume>, T> usar)
    {
        var dispositivos = Procurar(fluxo);
        try
        {
            return usar(dispositivos);
        }
        finally
        {
            foreach (var dispositivo in dispositivos) Soltar(dispositivo);
        }
    }

    /// <summary>No cabo, o headset aparece duas vezes. O que o Windows está usando vem primeiro.</summary>
    private static List<IAudioEndpointVolume> Procurar(int fluxo)
    {
        var achados = new List<IAudioEndpointVolume>();
        IMMDeviceEnumerator enumerador = null;
        IMMDeviceCollection colecao = null;
        try
        {
            enumerador = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            if (enumerador.GetDefaultAudioEndpoint(fluxo, 0, out var padrao) == 0) Adicionar(padrao, achados);

            const int ativos = 1;
            if (enumerador.EnumAudioEndpoints(fluxo, ativos, out colecao) != 0) return achados;
            colecao.GetCount(out int quantos);
            for (int i = 0; i < quantos; i++)
            {
                if (colecao.Item(i, out var dispositivo) == 0) Adicionar(dispositivo, achados);
            }
        }
        catch (COMException)
        {
            // Serviço de áudio parado: segue como se o headset não estivesse lá.
        }
        finally
        {
            Soltar(colecao);
            Soltar(enumerador);
        }
        return achados;
    }

    private static void Adicionar(IMMDevice dispositivo, List<IAudioEndpointVolume> achados)
    {
        try
        {
            if (LerNome(dispositivo).IndexOf(Marca, StringComparison.OrdinalIgnoreCase) < 0) return;
            const int todosOsContextos = 23;
            var id = IdDoVolume;
            if (dispositivo.Activate(ref id, todosOsContextos, IntPtr.Zero, out object volume) == 0)
                achados.Add((IAudioEndpointVolume)volume);
        }
        finally
        {
            Soltar(dispositivo);
        }
    }

    private static string LerNome(IMMDevice dispositivo)
    {
        if (dispositivo.OpenPropertyStore(0, out var propriedades) != 0) return "";
        try
        {
            var nome = new Chave { Grupo = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), Id = 14 };
            if (propriedades.GetValue(ref nome, out var valor) != 0) return "";
            const int texto = 31;
            string lido = valor.Tipo == texto ? Marshal.PtrToStringUni(valor.Ponteiro) : "";
            PropVariantClear(ref valor);
            return lido;
        }
        finally
        {
            Soltar(propriedades);
        }
    }

    // Solta na hora: isto roda a cada poucos segundos e o coletor do .NET demoraria a passar.
    private static void Soltar(object com)
    {
        if (com != null) Marshal.ReleaseComObject(com);
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct Chave { public Guid Grupo; public int Id; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Valor { public ushort Tipo, R1, R2, R3; public IntPtr Ponteiro, Resto; }

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref Valor valor);

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int fluxo, int estados, out IMMDeviceCollection colecao);
        [PreserveSig] int GetDefaultAudioEndpoint(int fluxo, int papel, out IMMDevice dispositivo);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out int quantos);
        [PreserveSig] int Item(int indice, out IMMDevice dispositivo);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid id, int contexto, IntPtr parametros, [MarshalAs(UnmanagedType.IUnknown)] out object objeto);
        [PreserveSig] int OpenPropertyStore(int acesso, out IPropertyStore propriedades);
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out int quantos);
        [PreserveSig] int GetAt(int indice, out Chave chave);
        [PreserveSig] int GetValue(ref Chave chave, out Valor valor);
    }

    // A ordem dos métodos é a da interface do Windows; os que não são usados só ocupam o lugar.
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr aviso);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr aviso);
        [PreserveSig] int GetChannelCount(out int canais);
        [PreserveSig] int SetMasterVolumeLevel(float decibeis, ref Guid origem);
        [PreserveSig] int SetMasterVolumeLevelScalar(float nivel, ref Guid origem);
        [PreserveSig] int GetMasterVolumeLevel(out float decibeis);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float nivel);
        [PreserveSig] int SetChannelVolumeLevel(int canal, float decibeis, ref Guid origem);
        [PreserveSig] int SetChannelVolumeLevelScalar(int canal, float nivel, ref Guid origem);
        [PreserveSig] int GetChannelVolumeLevel(int canal, out float decibeis);
        [PreserveSig] int GetChannelVolumeLevelScalar(int canal, out float nivel);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mudo, ref Guid origem);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mudo);
    }
}
