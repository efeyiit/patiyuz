// Bütün adaların hareketi: hedefi yolda değişse bile hızını koruyan yay.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

class Yay
{
    static readonly List<Yay> etkin = new List<Yay>(); static readonly Stopwatch saat = new Stopwatch(); static TimeSpan son;
    readonly Action<double> uygula; readonly double sert, esik; double sonum; double v, bekle; bool calisiyor;
    public double X, Hedef; public double Hiz { get { return v; } } public bool Duruyor { get { return !calisiyor; } }

    // oran 1 ise taşmaz, küçüldükçe hafifçe esner. sure: yaklaşık varış, saniye.
    public Yay(double ilk, double sure, double oran, double esik, Action<double> uygula)
    {
        X = Hedef = ilk; double w = 5.2 / sure; sert = w * w; sonum = 2 * oran * w; this.esik = esik; this.uygula = uygula;
    }

    // Küçük oran sonda aşıp geri oturtur, 1 düz durdurur.
    public void Esnet(double oran) { sonum = 2 * oran * Math.Sqrt(sert); }

    public void Git(double hedef, double gecikme = 0)
    {
        if (!SystemParameters.ClientAreaAnimation) { Zorla(hedef); return; }
        Hedef = hedef; bekle = gecikme; if (calisiyor || (X == hedef && v == 0)) return;
        calisiyor = true; etkin.Add(this); if (etkin.Count == 1) { saat.Restart(); son = TimeSpan.MinValue; CompositionTarget.Rendering += Kare; }
    }

    public void Zorla(double x) { X = Hedef = x; v = 0; bekle = 0; uygula(x); }

    static void Kare(object o, EventArgs e)
    {
        var an = ((RenderingEventArgs)e).RenderingTime; if (an == son) return; son = an;
        double dt = Math.Min(saat.Elapsed.TotalSeconds, 0.04); saat.Restart();
        for (int i = etkin.Count - 1; i >= 0; i--) if (etkin[i].Ilerle(dt)) { etkin[i].calisiyor = false; etkin.RemoveAt(i); }
        if (etkin.Count == 0) CompositionTarget.Rendering -= Kare;
    }

    bool Ilerle(double dt)
    {
        if (bekle > 0) { bekle -= dt; return false; }
        int n = Math.Max(1, (int)Math.Ceiling(dt / 0.004)); double h = dt / n; for (int i = 0; i < n; i++) { v += ((Hedef - X) * sert - v * sonum) * h; X += v * h; }
        bool bitti = Math.Abs(Hedef - X) < esik && Math.Abs(v) < esik * 20; if (bitti) { X = Hedef; v = 0; } uygula(X); return bitti;
    }
}
