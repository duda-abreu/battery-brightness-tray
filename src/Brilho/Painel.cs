using System;
using System.Collections.Concurrent;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Comum;
using Timer = System.Windows.Forms.Timer;

namespace Brilho;

internal sealed class Painel : PainelBase
{
    private const int LarguraDoPainel = 340, AlturaNormal = 230, AlturaComErro = 252;
    private const int AtalhoMais = 1, AtalhoMenos = 2;

    private static readonly (string Nome, int Padrao)[] Perfis = { ("Jogo", 100), ("Estudo", 60), ("Filme", 45) };

    private readonly Deslizante deslizante = new Deslizante { AccessibleName = "Brilho do monitor" };
    private readonly Pilula[] botoes = new Pilula[Perfis.Length];
    private readonly Timer esperaParaEnviar = new Timer { Interval = 130 };
    private readonly Timer esperaDaTela = new Timer { Interval = 3000 };
    private readonly BlockingCollection<Action> comandos = new BlockingCollection<Action>(); // DDC/CI é lento: roda fora da interface
    private bool sabeOBrilho; // antes da primeira leitura, somar ao valor atual deixaria a tela escura
    private bool semResposta;

    public Painel(Config opcoes) : base("Brilho", opcoes, new IconeDaBarra("Brilho (barra)", "Bateria (barra)"))
    {
        Barra.Largura = () => Escala.Px(32);
        Barra.Desenhar = (g, area) =>
        {
            int lado = Escala.Px(16);
            using var sol = Sol.Desenhar(lado);
            g.DrawImageUnscaled(sol, (area.Width - lado) / 2, (area.Height - lado) / 2);
        };
        Barra.RodaGirada += passos => Somar(5 * passos);

        MudarAltura(LarguraDoPainel, AlturaNormal);
        Posicionar(deslizante, 18, 106, 304, 24);
        CriarPerfis();
        Posicionar(Seletor, 98, 196, 144, 22);

        deslizante.Enabled = false;
        deslizante.Mudou += AoMexer;
        esperaParaEnviar.Tick += (_, _) => { esperaParaEnviar.Stop(); Enviar(deslizante.Valor); };
        esperaDaTela.Tick += (_, _) => { esperaDaTela.Stop(); Reler(); };
    }

    public override void Iniciar()
    {
        base.Iniciar();
        new Thread(ExecutarComandos) { IsBackground = true }.Start();
        RegistrarAtalho(AtalhoMais, Keys.PageUp);
        RegistrarAtalho(AtalhoMenos, Keys.PageDown);
        AtualizarBotoes();
        Reler();
    }

    protected override Bitmap DesenharIcone(int lado, Color cor) => Sol.Desenhar(lado);

    protected override void MontarMenu(ToolStripItemCollection itens)
    {
        itens.Add("-");
        for (int i = 0; i < Perfis.Length; i++)
        {
            int perfil = i;
            itens.Add(Perfis[i].Nome, null, (_, _) => Usar(ValorDoPerfil(perfil)));
        }
    }

    protected override void AoAbrir()
    {
        Reler();
        deslizante.Select();
    }

    protected override void AoAtalho(int id) => Somar(id == AtalhoMais ? 10 : -10);

    protected override void WndProc(ref Message m)
    {
        const int telaMudou = 0x007E;
        if (m.Msg == telaMudou)
        {
            // Monitor novo ou acordando: leva um tempo até responder.
            esperaDaTela.Stop();
            esperaDaTela.Start();
        }
        base.WndProc(ref m);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Tema.Preparar(g);
        var cores = Tema.Cores;
        int margem = Escala.Px(22);
        string numero = sabeOBrilho ? deslizante.Valor + "%" : "--";

        Tema.Escrever(g, "Brilho do Monitor", Tema.Fonte(Peso.SemiNegrito, 15), cores.TextoSuave, margem, Escala.Px(18));
        Tema.Escrever(g, numero, Tema.Fonte(Peso.Negrito, 48), cores.Texto, Escala.Px(20), Escala.Px(38));
        if (semResposta)
            Tema.Escrever(g, "Sem resposta: ative o DDC/CI no menu do monitor", Tema.Fonte(Peso.Normal, 11.5f), cores.TextoSuave, margem, Escala.Px(226));
    }

    private int ValorDoPerfil(int i) => Opcoes.Numero(Perfis[i].Nome.ToLower(), Perfis[i].Padrao, 0, 100);

    private void CriarPerfis()
    {
        var dica = new ToolTip();
        for (int i = 0; i < botoes.Length; i++)
        {
            int perfil = i;
            var botao = botoes[i] = new Pilula();
            Posicionar(botao, 22 + i * 100, 148, 96, 34);
            dica.SetToolTip(botao, "Clique direito: salvar o brilho atual neste perfil");
            botao.Click += (_, _) => Usar(ValorDoPerfil(perfil));
            botao.MouseUp += (_, e) => { if (e.Button == MouseButtons.Right) SalvarPerfil(perfil); };
        }
        AtualizarBotoes();
    }

    private void SalvarPerfil(int i)
    {
        Opcoes.Gravar(Perfis[i].Nome.ToLower(), deslizante.Valor);
        AtualizarBotoes();
        Aviso.Mostrar($"{Perfis[i].Nome} salvo em {deslizante.Valor}%", 1100);
    }

    private void Usar(int valor)
    {
        deslizante.Valor = valor;
        AoMexer();
    }

    private void Somar(int diferenca)
    {
        if (!sabeOBrilho)
        {
            Reler();
            Aviso.Mostrar("O monitor não respondeu", 1100);
            return;
        }
        Usar(deslizante.Valor + diferenca);
        Aviso.Mostrar($"Brilho {deslizante.Valor}%", 1100);
    }

    private void AoMexer()
    {
        AtualizarBotoes();
        esperaParaEnviar.Stop();
        esperaParaEnviar.Start();
    }

    private void AtualizarBotoes()
    {
        for (int i = 0; i < botoes.Length; i++)
        {
            int valor = ValorDoPerfil(i);
            botoes[i].Text = $"{Perfis[i].Nome} {valor}%";
            botoes[i].AccessibleName = botoes[i].Text;
            botoes[i].Marcada = valor == deslizante.Valor;
        }
        Invalidate();
    }

    private void Enviar(int valor) => comandos.Add(() =>
    {
        bool aceitou = Monitores.Mudar(valor);
        BeginInvoke(() => AoResponder(aceitou));
    });

    private void Reler() => comandos.Add(() =>
    {
        int? valor = Monitores.Ler();
        BeginInvoke(() =>
        {
            if (valor.HasValue && !esperaParaEnviar.Enabled) deslizante.Valor = valor.Value;
            AoResponder(valor.HasValue);
            AtualizarBotoes();
        });
    });

    private void AoResponder(bool respondeu)
    {
        sabeOBrilho = deslizante.Enabled = respondeu;
        if (semResposta == !respondeu) return;
        semResposta = !respondeu;
        MudarAltura(LarguraDoPainel, semResposta ? AlturaComErro : AlturaNormal);
        Invalidate();
    }

    private void ExecutarComandos()
    {
        foreach (var comando in comandos.GetConsumingEnumerable())
        {
            try
            {
                comando();
            }
            catch (InvalidOperationException)
            {
                return; // o painel fechou no meio do comando
            }
        }
    }

    private void BeginInvoke(Action acao) => base.BeginInvoke(acao);
}
