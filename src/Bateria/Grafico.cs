using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using Comum;

namespace Bateria;

/// <summary>Bateria nas últimas 24 horas. Passar o mouse mostra o valor de cada momento.</summary>
internal sealed class Grafico : ControleDesenhado
{
    private static readonly TimeSpan Periodo = TimeSpan.FromHours(24);
    private readonly Historico historico;
    private int? mouse;

    public Grafico(Historico historico)
    {
        this.historico = historico;
        TabStop = false;
        Cursor = Cursors.Default;
        AccessibleName = "Bateria nas últimas 24 horas";
    }

    private float Topo => Escala.Px(20);
    private float Pe => Height - Escala.Px(2);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        mouse = e.X;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        mouse = null;
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Tema.Preparar(g);
        var inicio = DateTime.UtcNow - Periodo;
        var visiveis = historico.Registros.Where(r => r.Quando >= inicio).ToList();

        using (var linha = new Pen(Tema.Cores.Linha))
        {
            g.DrawLine(linha, 0, Topo, Width, Topo);
            g.DrawLine(linha, 0, Pe, Width, Pe);
        }
        foreach (var trecho in Separar(visiveis)) DesenharTrecho(g, trecho.Select(r => Ponto(r, inicio)).ToArray());

        string detalhe = visiveis.Count == 0 ? "aparece conforme você usa" : mouse.HasValue ? Marcar(g, visiveis, inicio) : "";
        var fonte = Tema.Fonte(Peso.Normal, 11.5f);
        Tema.Escrever(g, "Últimas 24 h", fonte, Tema.Cores.Apagado, 0, 0);
        Tema.EscreverADireita(g, detalhe, fonte, Tema.Cores.TextoSuave, Width - 1, 0);
    }

    /// <summary>Quebra a linha onde o headset ficou desligado.</summary>
    private static List<List<Registro>> Separar(List<Registro> registros)
    {
        var trechos = new List<List<Registro>>();
        Registro anterior = null;
        foreach (var registro in registros)
        {
            if (anterior == null || registro.Quando - anterior.Quando > Historico.Intervalo) trechos.Add(new List<Registro>());
            trechos[trechos.Count - 1].Add(registro);
            anterior = registro;
        }
        return trechos;
    }

    private PointF Ponto(Registro r, DateTime inicio) => new PointF(
        (float)((r.Quando - inicio).TotalHours / Periodo.TotalHours) * (Width - 1),
        Topo + (Pe - Topo) * (float)(1 - r.Porcentagem / 100));

    private void DesenharTrecho(Graphics g, PointF[] pontos)
    {
        if (pontos.Length == 1)
        {
            Circulo(g, pontos[0], 1.5f, Tema.Cores.Destaque);
            return;
        }

        var area = pontos.Concat(new[] { new PointF(pontos[pontos.Length - 1].X, Pe), new PointF(pontos[0].X, Pe) }).ToArray();
        using var fundo = new SolidBrush(Color.FromArgb(38, Tema.Cores.Destaque));
        using var caneta = new Pen(Tema.Cores.Destaque, 2 * Escala.Fator)
        {
            LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round,
        };
        g.FillPolygon(fundo, area);
        g.DrawLines(caneta, pontos);
    }

    private string Marcar(Graphics g, List<Registro> visiveis, DateTime inicio)
    {
        var perto = visiveis.OrderBy(r => Math.Abs(Ponto(r, inicio).X - mouse.Value)).First();
        var ponto = Ponto(perto, inicio);
        using (var linha = new Pen(Tema.Cores.Apagado)) g.DrawLine(linha, ponto.X, Topo, ponto.X, Pe);
        Circulo(g, ponto, 4, Tema.Cores.Texto);
        return $"{perto.Quando.ToLocalTime():HH:mm}  {Math.Round(perto.Porcentagem)}%{(perto.Carregando ? " carregando" : "")}";
    }

    private static void Circulo(Graphics g, PointF centro, float raio, Color cor)
    {
        float r = raio * Escala.Fator;
        using var pincel = new SolidBrush(cor);
        g.FillEllipse(pincel, centro.X - r, centro.Y - r, 2 * r, 2 * r);
    }
}
