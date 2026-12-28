using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Bateria.Dispositivos;

/// <summary>Aparelhos Bluetooth conectados e a bateria que eles informam ao Windows.</summary>
internal static class Bluetooth
{
    private static readonly Propriedade Container = new Propriedade("8C7ED206-3F8A-4827-B3AB-AE9E1FAEFC6C", 2);
    private static readonly Propriedade Bateria = new Propriedade("104EA319-6EE2-4701-BD47-8DDBF425BBE5", 2);
    private static readonly Propriedade Conectado = new Propriedade("83DA6326-97A6-4088-9453-A1923F573B29", 15);
    private static readonly Propriedade Identificador = new Propriedade("78C34FC8-104A-4ACA-9EA4-524D52996E57", 256);
    private static readonly Propriedade NomeAmigavel = new Propriedade("A45C254E-DF1C-4EFD-8020-67D146A850E0", 14);

    public static List<Aparelho> Listar()
    {
        // Cada aparelho aparece várias vezes, uma por serviço. O container junta todas.
        var nos = new Dictionary<string, No>();
        foreach (string enumerador in new[] { "BTHENUM", "BTHLE" }) Percorrer(enumerador, nos);

        return nos.Values
            .Where(no => no.Nome != null && no.Conectado)
            .Select(no => new Aparelho { Nome = no.Nome, Porcentagem = no.Bateria })
            .ToList();
    }

    private static void Percorrer(string enumerador, Dictionary<string, No> nos)
    {
        const int presentes = 0x02, todasAsClasses = 0x04;
        var lista = SetupDiGetClassDevs(IntPtr.Zero, enumerador, IntPtr.Zero, presentes | todasAsClasses);
        if (lista == new IntPtr(-1)) return;

        try
        {
            var item = new DadosDoAparelho { Tamanho = Marshal.SizeOf<DadosDoAparelho>() };
            for (int i = 0; SetupDiEnumDeviceInfo(lista, i, ref item); i++)
            {
                byte[] container = Ler(lista, ref item, Container);
                if (container == null) continue;

                string chave = BitConverter.ToString(container);
                if (!nos.TryGetValue(chave, out var no)) nos[chave] = no = new No();
                Preencher(no, lista, ref item);
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(lista);
        }
    }

    private static void Preencher(No no, IntPtr lista, ref DadosDoAparelho item)
    {
        byte[] bateria = Ler(lista, ref item, Bateria);
        if (bateria != null && bateria[0] <= 100) no.Bateria = bateria[0];

        byte[] conectado = Ler(lista, ref item, Conectado);
        if (conectado != null && conectado[0] != 0) no.Conectado = true;

        // Só o nó "DEV_" é o aparelho em si; os outros têm nome de serviço.
        string id = Texto(Ler(lista, ref item, Identificador));
        if (id != null && id.IndexOf(@"\DEV_", StringComparison.OrdinalIgnoreCase) > 0)
            no.Nome = Texto(Ler(lista, ref item, NomeAmigavel)) ?? no.Nome;
    }

    private static byte[] Ler(IntPtr lista, ref DadosDoAparelho item, Propriedade propriedade)
    {
        var dados = new byte[512];
        bool ok = SetupDiGetDeviceProperty(lista, ref item, ref propriedade, out _, dados, dados.Length, out int tamanho, 0);
        if (!ok || tamanho < 1) return null;
        Array.Resize(ref dados, tamanho);
        return dados;
    }

    private static string Texto(byte[] dados) => dados == null ? null : Encoding.Unicode.GetString(dados).TrimEnd('\0');

    private sealed class No
    {
        public string Nome;
        public int? Bateria;
        public bool Conectado;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DadosDoAparelho { public int Tamanho; public Guid Classe; public int Instancia; public IntPtr Reservado; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Propriedade
    {
        public Guid Grupo;
        public int Id;
        public Propriedade(string grupo, int id) { Grupo = new Guid(grupo); Id = id; }
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SetupDiGetClassDevs(IntPtr classe, string enumerador, IntPtr janela, int opcoes);

    [DllImport("setupapi.dll")]
    private static extern bool SetupDiEnumDeviceInfo(IntPtr lista, int indice, ref DadosDoAparelho item);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, EntryPoint = "SetupDiGetDevicePropertyW")]
    private static extern bool SetupDiGetDeviceProperty(
        IntPtr lista, ref DadosDoAparelho item, ref Propriedade propriedade, out int tipo, byte[] dados, int tamanho, out int necessario, int opcoes);

    [DllImport("setupapi.dll")]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr lista);
}
