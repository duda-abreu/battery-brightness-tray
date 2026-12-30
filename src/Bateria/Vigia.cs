using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Threading;
using Bateria.Dispositivos;

namespace Bateria;

/// <summary>Consulta os aparelhos de tempos em tempos, fora da interface.</summary>
internal sealed class Vigia : IDisposable
{
    private static readonly TimeSpan CadaConsulta = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan CadaLeituraDeBateria = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan CadaLista = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan CadaListaVazia = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan MinimoEntreListas = TimeSpan.FromSeconds(8);

    private readonly ISynchronizeInvoke interfaceGrafica;
    private readonly Icue icue = new Icue();
    private readonly AutoResetEvent acordar = new AutoResetEvent(false);
    private readonly Leitor leitor = new Leitor(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Leitor.exe"));

    private List<Aparelho> doLeitor = new List<Aparelho>();
    private List<Aparelho> lista = new List<Aparelho>();
    private DateTime ultimaBateria, ultimaLista, ultimaLeitura;
    private bool estavaLigado, faltaBateria, jaConsultou;

    public Vigia(ISynchronizeInvoke interfaceGrafica) => this.interfaceGrafica = interfaceGrafica;

    public event Action<EstadoDoHeadset> HeadsetLido;
    public event Action<List<Aparelho>> ListaLida;

    public void Iniciar() => new Thread(Rodar) { IsBackground = true }.Start();

    public void ConsultarAgora() => acordar.Set();

    public void AparelhosMudaram()
    {
        icue.AparelhoMudou();
        acordar.Set();
    }

    public void Dispose() => leitor.Dispose();

    private void Rodar()
    {
        bool agora = true;
        while (true)
        {
            try
            {
                if (!icue.Ocupado())
                {
                    var headset = LerHeadset(agora);
                    Avisar(() => HeadsetLido?.Invoke(headset));

                    // Se o headset acabou de ligar, o resto fica para depois que o iCUE o reconhecer.
                    if (!icue.Ocupado())
                    {
                        if (agora || Passou(ultimaLista, CadaLista)) LerLista(agora, headset.TemReceptor);
                        agora = false;
                    }
                }
            }
            catch (InvalidOperationException)
            {
                return; // o painel fechou
            }
            agora |= acordar.WaitOne(CadaConsulta);
        }
    }

    private EstadoDoHeadset LerHeadset(bool agora)
    {
        // Ler a bateria acorda o headset, então só quando ele acabou de ligar ou já faz tempo.
        var headset = HeadsetCorsair.Ler(lerBateria: false);
        if (headset.Ligado && !estavaLigado)
        {
            faltaBateria = true;
            if (jaConsultou) icue.AparelhoMudou();
        }
        estavaLigado = headset.Ligado;
        jaConsultou = true;

        bool precisa = agora || faltaBateria || Passou(ultimaBateria, CadaLeituraDeBateria);
        if (headset.Ligado && headset.Porcentagem == null && precisa && !icue.Ocupado()) headset = HeadsetCorsair.Ler(lerBateria: true);

        if (headset.Porcentagem != null)
        {
            ultimaBateria = DateTime.UtcNow;
            faltaBateria = false;
        }
        return headset;
    }

    private void LerLista(bool agora, bool temReceptor)
    {
        var bluetooth = Bluetooth.Listar();
        ultimaLista = DateTime.UtcNow;

        var intervalo = agora ? MinimoEntreListas : doLeitor.Count > 0 ? CadaLista : CadaListaVazia;
        if (Passou(ultimaLeitura, intervalo))
        {
            doLeitor = leitor.Listar() ?? doLeitor;
            ultimaLeitura = DateTime.UtcNow;
        }

        lista = Lista.Juntar(doLeitor, bluetooth, lista, temReceptor);
        var pronta = lista;
        Avisar(() => ListaLida?.Invoke(pronta));
    }

    private static bool Passou(DateTime desde, TimeSpan tempo) => (DateTime.UtcNow - desde).Duration() >= tempo;

    private void Avisar(Action acao) => interfaceGrafica.BeginInvoke(acao, null);
}
