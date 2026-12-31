// Şarkı patlayınca çıkan gösteri: Pati'nin arkasında donut atan Camaro ve gökten yağan paralar.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Patlamadan sonra 32 vuruş, en çok 20 saniye sürer. Yeni patlama süreyi baştan başlatır.
abstract class Gosteri : FrameworkElement
{
    protected BitmapSource[] kare; protected int vurus; protected double sure; protected bool Suruyor { get { return vurus > 0 && sure > 0; } }

    // Resimler arka planda açılır, dinleme modu kapanınca bellekten gider.
    protected Gosteri(string ad, int sutun, int satir)
    {
        Task.Run(() =>
        {
            var s = Kedi.Al(ad); if (s == null) return; /* görsel isteğe bağlı: derlemeye konmadıysa bu gösteri çıkmaz */ int w = s.PixelWidth / sutun, h = s.PixelHeight / satir; var d = new BitmapSource[sutun * satir];
            for (int i = 0; i < d.Length; i++) { var k = new CachedBitmap(new FormatConvertedBitmap(new CroppedBitmap(s, new Int32Rect(i % sutun * w, i / sutun * h, w, h)), PixelFormats.Pbgra32, null, 0), BitmapCreateOptions.None, BitmapCacheOption.OnLoad); k.Freeze(); d[i] = k; }
            kare = d;
        });
    }

    public virtual void Basla() { vurus = 32; sure = 20; }
    public virtual void Vur(double s) { if (vurus > 0) vurus--; }
}

class Araba : Gosteri
{
    const double Tur = 3.17; double faz, yol = 1; bool cikis; public Araba() : base("araba", 8, 6) { }
    public bool Gorunur { get { return yol < 1 || Suruyor; } }
    public override void Basla() { if (!Gorunur) faz = 0; cikis = false; base.Basla(); }

    public void Ilerle(double dt, double bpm)
    {
        if (!Gorunur || kare == null) return; dt = Math.Min(dt, 0.1); sure -= dt;
        // Bir donut 4, 8 ya da 16 vuruş sürer: hangisi gerçek hıza yakınsa.
        double t = Tur; if (bpm > 0) { double en = 99; foreach (var n in new[] { 4, 8, 16 }) { double q = n * 60 / bpm, f = Math.Abs(Math.Log(q / Tur)); if (f < en) { en = f; t = q; } } }
        faz = (faz + dt / t) % 1; if (!Suruyor) cikis = true; yol = cikis ? Math.Min(1, yol + dt / 0.8) : Math.Max(0, yol - dt / 0.9); InvalidateVisual();
    }

    protected override void OnRender(DrawingContext c)
    {
        if (kare == null || yol >= 1) return; double w = Math.Min(ActualWidth * 0.6, ActualHeight * 1.08), h = w * kare[0].PixelHeight / kare[0].PixelWidth;
        // Pati'nin iki yanında birer araba, ayna gibi karşılıklı döner; ekranın kenarlarından kayarak girip çıkarlar.
        var b = kare[(int)(faz * kare.Length) % kare.Length];
        for (int yan = -1; yan <= 1; yan += 2) { double x = ActualWidth * (0.5 + yan * 0.29) + yan * yol * yol * ActualWidth * 0.6; c.PushTransform(new MatrixTransform(-yan, 0, 0, 1, x, ActualHeight * 0.985 - h)); c.DrawImage(b, new Rect(-w / 2, 0, w, h)); c.Pop(); }
    }
}

class Para : Gosteri
{
    class Tane { public int T; public double X, Y, Hiz, Boy, Aci, Don, Tak, TakHiz, Sal; }
    readonly List<Tane> l = new List<Tane>(); readonly Random z = new Random(); double birik, itme; public Para() : base("para", 4, 1) { }
    public override void Vur(double s) { base.Vur(s); itme = Math.Max(itme, s); }

    public void Ilerle(double dt)
    {
        if (kare == null || (!Suruyor && l.Count == 0)) return; dt = Math.Min(dt, 0.1); sure -= dt; itme *= Math.Exp(-dt * 6); double h = ActualHeight;
        if (Suruyor) for (birik += dt * 22; birik >= 1; birik--) { if (l.Count >= 80) continue; double u = z.NextDouble(); l.Add(new Tane { T = z.Next(kare.Length), X = z.NextDouble() * ActualWidth, Boy = h * (0.075 + 0.085 * u), Hiz = h * (0.2 + 0.2 * u), Aci = z.NextDouble() * 360, Don = (z.NextDouble() - 0.5) * 120, Tak = z.NextDouble() * 6.28, TakHiz = 1.6 + z.NextDouble() * 2.6, Sal = h * (0.02 + 0.04 * z.NextDouble()) }); var t = l[l.Count - 1]; t.Y = -t.Boy; }
        // Vuruşta hepsi birlikte hızlanır, aralarda süzülür.
        for (int i = l.Count - 1; i >= 0; i--) { var t = l[i]; t.Y += t.Hiz * dt * (0.75 + 1.9 * itme); t.Aci += t.Don * dt; t.Tak += t.TakHiz * dt * (1 + itme); if (t.Y > h + t.Boy) l.RemoveAt(i); }
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext c)
    {
        foreach (var t in l)
        {
            // Kâğıt havada takla atıyormuş gibi bir ekseni daralıp açılır.
            double a = t.Aci * Math.PI / 180, cs = Math.Cos(a), sn = Math.Sin(a), d = Math.Cos(t.Tak); d = Math.Abs(d) < 0.12 ? (d < 0 ? -0.12 : 0.12) : d;
            c.PushTransform(new MatrixTransform(cs, sn, -sn * d, cs * d, t.X + Math.Sin(t.Tak * 0.7) * t.Sal, t.Y)); c.DrawImage(kare[t.T], new Rect(-t.Boy / 2, -t.Boy / 2, t.Boy, t.Boy)); c.Pop();
        }
    }
}

// Barların okuduğu veriden tek bir "ne kadar vuruyor" değeri çıkarır, 0-1. Hızlı kalkar, biraz yavaş iner; kısık ve gür şarkıda aynı genişlikte oynar.
class Duyarga
{
    readonly int bas, son; double alt = 0.2, ust = 0.6; public double X;
    public Duyarga(int bas, int son) { this.bas = bas; this.son = son; }
    public void Ilerle(double dt, float[] s)
    {
        if (s == null) return; double v = 0; for (int i = bas; i < son; i++) v += s[i]; v /= son - bas;
        ust = v > ust ? ust + (v - ust) * Math.Min(1, dt * 20) : ust + (v - ust) * dt * 0.35; alt = v < alt ? alt + (v - alt) * Math.Min(1, dt * 20) : alt + (v - alt) * dt * 0.35;
        double h = ust < 0.06 ? 0 : Math.Max(0, Math.Min(1, (v - alt) / Math.Max(0.1, ust - alt))); X += (h - X) * (1 - Math.Exp(-dt * (h > X ? 45 : 16)));
    }
}

// Yukarıda, iki yanda dans eden yavru kediler. Döngüde dört zıplayış var, her biri bir vuruş sürer.
class Dalgic : Gosteri
{
    double faz, giris = 1, bas; public Dalgic() : base("dalgic", 8, 4) { }

    public void Ilerle(double dt, bool tutuyor, int vurusNo, double evre, double bas, double orta)
    {
        if (kare == null) return; dt = Math.Min(dt, 0.1); this.bas = bas; giris = Math.Max(0, giris - dt / 0.7);
        // Tempo yoksa dans, sesin gücü kadar ilerler; sessizlikte durur.
        if (tutuyor) { double h = (vurusNo % 4 + evre) / 4, f = h - faz; f -= Math.Round(f); faz += f * (1 - Math.Exp(-dt * 30)); } else faz += dt * 0.75 * Math.Min(1, bas * 0.6 + orta * 0.6); faz -= Math.Floor(faz); InvalidateVisual();
    }

    protected override void OnRender(DrawingContext c)
    {
        if (kare == null) return; double h = ActualHeight * 0.27, w = h * kare[0].PixelWidth / kare[0].PixelHeight; var b = kare[(int)(faz * kare.Length) % kare.Length];
        // Basta ezilip yayılır, boşlukta uzar; ayakları yerinde kalır.
        for (int yan = -1; yan <= 1; yan += 2) { c.PushTransform(new MatrixTransform(-yan * (1 + 0.10 * bas), 0, 0, 1.05 - 0.13 * bas, ActualWidth * (0.5 + yan * 0.31), ActualHeight * 0.335 - giris * giris * ActualHeight * 0.45)); c.DrawImage(b, new Rect(-w / 2, -h, w, h)); c.Pop(); }
    }
}