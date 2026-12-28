using System;
using System.Runtime.InteropServices;

namespace Comum;

/// <summary>Escala (DPI) da tela onde fica a barra de tarefas.</summary>
public static class Escala
{
    private static readonly IntPtr PorMonitorV2 = new IntPtr(-4);

    public static float Fator { get; private set; } = 1;

    public static void Iniciar()
    {
        SetProcessDpiAwarenessContext(PorMonitorV2);
        float atual = LerDaBarra();
        Fator = atual > 0 ? atual : GetDpiForSystem() / 96f;
    }

    public static int Px(float valor) => (int)Math.Round(valor * Fator);

    public static bool Mudou()
    {
        float atual = LerDaBarra();
        return atual > 0 && Math.Abs(atual - Fator) > 0.01f;
    }

    private static float LerDaBarra() => GetDpiForWindow(FindWindow("Shell_TrayWnd", null)) / 96f;

    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr contexto);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr janela);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForSystem();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string classe, string titulo);
}
