using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace Bateria.Dispositivos;

/// <summary>Acesso direto a uma interface HID (USB), com tempo limite em cada operação.</summary>
internal sealed class InterfaceHid : IDisposable
{
    private const uint LerEGravar = 0xC0000000;
    private const int Compartilhado = 3, Existente = 3, Assincrono = 0x40000000;

    private readonly SafeFileHandle arquivo;
    private readonly ManualResetEvent pronto = new ManualResetEvent(false);

    // O Windows escreve nesta memória enquanto a operação está pendente, então ela não pode mudar de lugar.
    private readonly IntPtr operacao = Marshal.AllocHGlobal(Marshal.SizeOf<NativeOverlapped>());
    private readonly IntPtr memoria;
    private readonly int tamanho;

    private InterfaceHid(SafeFileHandle arquivo, int tamanho)
    {
        this.arquivo = arquivo;
        this.tamanho = tamanho;
        memoria = Marshal.AllocHGlobal(tamanho);
    }

    /// <summary>Devolve null se outro programa estiver com a interface só para ele.</summary>
    public static InterfaceHid Abrir(string caminho, int tamanho)
    {
        var arquivo = CreateFile(caminho, LerEGravar, Compartilhado, IntPtr.Zero, Existente, Assincrono, IntPtr.Zero);
        return arquivo.IsInvalid ? null : new InterfaceHid(arquivo, tamanho);
    }

    public bool Enviar(byte[] dados, int limiteMs)
    {
        Marshal.Copy(dados, 0, memoria, tamanho);
        return Concluir(WriteFile(arquivo, memoria, tamanho, IntPtr.Zero, Preparar()), limiteMs) >= 0;
    }

    /// <summary>Devolve quantos bytes chegaram, ou -1 se nada chegou a tempo.</summary>
    public int Receber(byte[] dados, int limiteMs)
    {
        int lidos = Concluir(ReadFile(arquivo, memoria, tamanho, IntPtr.Zero, Preparar()), limiteMs);
        if (lidos > 0) Marshal.Copy(memoria, dados, 0, lidos);
        return lidos;
    }

    public void Dispose()
    {
        arquivo.Dispose();
        pronto.Dispose();
        Marshal.FreeHGlobal(operacao);
        Marshal.FreeHGlobal(memoria);
    }

    /// <summary>Caminhos das interfaces de um fabricante com a página de uso e o tamanho pedidos.</summary>
    public static List<string> Procurar(int fabricante, int paginaDeUso, int tamanho)
    {
        var achados = new List<string>();
        HidD_GetHidGuid(out var classe);
        const int presentes = 0x02, interfaces = 0x10;
        var lista = SetupDiGetClassDevs(ref classe, null, IntPtr.Zero, presentes | interfaces);
        if (lista == new IntPtr(-1)) return achados;

        try
        {
            string marca = $"vid_{fabricante:x4}";
            var item = new DadosDaInterface { Tamanho = Marshal.SizeOf<DadosDaInterface>() };
            for (int i = 0; SetupDiEnumDeviceInterfaces(lista, IntPtr.Zero, ref classe, i, ref item); i++)
            {
                string caminho = LerCaminho(lista, ref item);
                if (caminho != null && caminho.IndexOf(marca, StringComparison.OrdinalIgnoreCase) >= 0 &&
                    Combina(caminho, paginaDeUso, tamanho)) achados.Add(caminho);
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(lista);
        }
        return achados;
    }

    private IntPtr Preparar()
    {
        pronto.Reset();
        var dados = new NativeOverlapped { EventHandle = pronto.SafeWaitHandle.DangerousGetHandle() };
        Marshal.StructureToPtr(dados, operacao, false);
        return operacao;
    }

    private int Concluir(bool terminou, int limiteMs)
    {
        const int pendente = 997;
        if (!terminou && Marshal.GetLastWin32Error() != pendente) return -1;

        bool aTempo = pronto.WaitOne(limiteMs);
        if (!aTempo) CancelIoEx(arquivo, operacao);
        bool ok = GetOverlappedResult(arquivo, operacao, out int bytes, true);
        return aTempo && ok ? bytes : -1;
    }

    private static string LerCaminho(IntPtr lista, ref DadosDaInterface item)
    {
        SetupDiGetDeviceInterfaceDetail(lista, ref item, IntPtr.Zero, 0, out int tamanho, IntPtr.Zero);
        if (tamanho <= 0) return null;

        var detalhe = Marshal.AllocHGlobal(tamanho);
        try
        {
            Marshal.WriteInt32(detalhe, IntPtr.Size == 8 ? 8 : 6);
            bool ok = SetupDiGetDeviceInterfaceDetail(lista, ref item, detalhe, tamanho, out _, IntPtr.Zero);
            return ok ? Marshal.PtrToStringUni(detalhe + 4) : null;
        }
        finally
        {
            Marshal.FreeHGlobal(detalhe);
        }
    }

    private static bool Combina(string caminho, int paginaDeUso, int tamanho)
    {
        using var arquivo = CreateFile(caminho, 0, Compartilhado, IntPtr.Zero, Existente, 0, IntPtr.Zero);
        if (arquivo.IsInvalid || !HidD_GetPreparsedData(arquivo, out var dados)) return false;

        HidP_GetCaps(dados, out var formato);
        HidD_FreePreparsedData(dados);
        return formato.PaginaDeUso == paginaDeUso && formato.Entrada == tamanho && formato.Saida == tamanho;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DadosDaInterface { public int Tamanho; public Guid Classe; public int Opcoes; public IntPtr Reservado; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Formato
    {
        public ushort Uso, PaginaDeUso, Entrada, Saida, Recurso;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 27)] public ushort[] Resto;
    }

    [DllImport("hid.dll")]
    private static extern void HidD_GetHidGuid(out Guid classe);

    [DllImport("hid.dll")]
    private static extern bool HidD_GetPreparsedData(SafeFileHandle arquivo, out IntPtr dados);

    [DllImport("hid.dll")]
    private static extern bool HidD_FreePreparsedData(IntPtr dados);

    [DllImport("hid.dll")]
    private static extern int HidP_GetCaps(IntPtr dados, out Formato formato);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SetupDiGetClassDevs(ref Guid classe, string enumerador, IntPtr janela, int opcoes);

    [DllImport("setupapi.dll")]
    private static extern bool SetupDiEnumDeviceInterfaces(IntPtr lista, IntPtr aparelho, ref Guid classe, int indice, ref DadosDaInterface item);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    private static extern bool SetupDiGetDeviceInterfaceDetail(
        IntPtr lista, ref DadosDaInterface item, IntPtr detalhe, int tamanho, out int necessario, IntPtr aparelho);

    [DllImport("setupapi.dll")]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr lista);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern SafeFileHandle CreateFile(string nome, uint acesso, int compartilhar, IntPtr seguranca, int criar, int opcoes, IntPtr modelo);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadFile(SafeFileHandle arquivo, IntPtr dados, int tamanho, IntPtr lidos, IntPtr operacao);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool WriteFile(SafeFileHandle arquivo, IntPtr dados, int tamanho, IntPtr gravados, IntPtr operacao);

    [DllImport("kernel32.dll")]
    private static extern bool CancelIoEx(SafeFileHandle arquivo, IntPtr operacao);

    [DllImport("kernel32.dll")]
    private static extern bool GetOverlappedResult(SafeFileHandle arquivo, IntPtr operacao, out int bytes, bool esperar);
}
