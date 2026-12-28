using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Comum;

public static class Aplicativo
{
    /// <summary>
    /// Roda o app uma vez só. Abrir de novo mostra o painel do que já está aberto,
    /// menos com "--inicio", que é como o Windows o abre ao entrar.
    /// </summary>
    public static void Executar(string nome, string[] argumentos, Func<PainelBase> criarPainel)
    {
        using var pedidoParaAbrir = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{nome}.Abrir", out bool primeiro);
        if (!primeiro)
        {
            if (!argumentos.Contains("--inicio")) pedidoParaAbrir.Set();
            return;
        }

        Escala.Iniciar();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        bool reabrir;
        using (var painel = criarPainel())
        {
            painel.Iniciar();
            var espera = ThreadPool.RegisterWaitForSingleObject(
                pedidoParaAbrir, (_, _) => painel.BeginInvoke((Action)painel.Abrir), null, Timeout.Infinite, false);
            Application.Run();
            espera.Unregister(null);
            reabrir = painel.PrecisaReabrir;
        }

        pedidoParaAbrir.Dispose();
        if (reabrir) Process.Start(Application.ExecutablePath, "--inicio");
    }
}
