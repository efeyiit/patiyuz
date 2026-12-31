// Dinleme modunda ekranın rastgele yerlerinden, rastgele yönlere ve hızlarda koşan iskeletler: düz, çapraz, dik.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

class Iskelet : FrameworkElement
{
    class Kosan { public double X, Y, Yx, Yy, Aci, Boy, Hiz, Adim, Faz, Kalan; public bool Ayna; }
    const int Kare = 16, EnCok = 3; static BitmapSource[] kareler; readonly Random z = new Random(); readonly List<Kosan> l = new List<Kosan>(); double bekle = 5, sessiz = 99; int sonYon = -1;

    public Iskelet()
    {
        if (kareler != null) return; var s = Kedi.Al("iskelet"); if (s == null) return; int w = s.PixelWidth / Kare; var d = new BitmapSource[Kare];
        for (int i = 0; i < Kare; i++) { var k = new CachedBitmap(new CroppedBitmap(s, new Int32Rect(i * w, 0, w, s.PixelHeight)), BitmapCreateOptions.None, BitmapCacheOption.OnLoad); k.Freeze(); d[i] = k; }
        kareler = d;
    }

    double R(double a, double b) { return a + (b - a) * z.NextDouble(); }
    // Müzik çalmıyorsa vuruş gelmez, yeni iskelet de çıkmaz.
    public void Vur() { sessiz = 0; }

    // 0 düz, 1 çapraz, 2 dik. Aynı yön üst üste gelmez.
    public void Basla(int yon = -1)
    {
        double W = ActualWidth, H = ActualHeight; if (H == 0 || kareler == null) return; if (yon < 0) do yon = z.Next(3); while (yon == sonYon); sonYon = yon;
        double boy = H * R(0.2, 0.5), pay = boy * 0.8, x0, y0, x1, y1; bool ters = z.Next(2) == 0;
        if (yon == 0) { x0 = -pay; x1 = W + pay; y0 = y1 = R(boy * 0.6, H - boy * 0.4); }
        else if (yon == 1) { x0 = -pay; x1 = W + pay; y0 = R(-0.1, 0.25) * H; y1 = R(0.75, 1.1) * H; if (z.Next(2) == 0) { double q = y0; y0 = y1; y1 = q; } }
        else { x0 = R(0.08, 0.92) * W; x1 = x0 + R(-0.08, 0.08) * W; y0 = -pay; y1 = H + pay; if (z.Next(2) == 0) { double q = y0; y0 = y1; y1 = q; } }
        if (ters) { double q = x0; x0 = x1; x1 = q; q = y0; y0 = y1; y1 = q; }
        double dx = x1 - x0, dy = y1 - y0, u = Math.Sqrt(dx * dx + dy * dy), hizli = R(0.75, 1.9); bool sag = Math.Abs(dx) > W * 0.1 ? dx > 0 : z.Next(2) == 0;
        // Resim sola bakar. Gövde gittiği yöne döner; dik koşarken ekranın kenarı zeminmiş gibi durur.
        l.Add(new Kosan { X = x0, Y = y0, Yx = dx / u, Yy = dy / u, Kalan = u, Boy = boy, Ayna = sag, Aci = Math.Atan2(dy, dx) * 180 / Math.PI + (sag ? 0 : 180), Hiz = Math.Sqrt(boy * H * 0.4) * 1.9 * hizli, Adim = 0.56 / Math.Sqrt(hizli) / 1.1, Faz = z.NextDouble() });
    }

    public void Ilerle(double dt)
    {
        dt = Math.Min(dt, 0.1); sessiz += dt; if (sessiz < 2.5 && (bekle -= dt) <= 0) { if (l.Count < EnCok) Basla(); bekle = z.Next(4) == 0 ? R(0.3, 1.2) : R(2.5, 11); }
        if (l.Count == 0) return;
        for (int i = l.Count - 1; i >= 0; i--) { var k = l[i]; double y = k.Hiz * dt; k.X += k.Yx * y; k.Y += k.Yy * y; k.Faz = (k.Faz + dt / k.Adim) % 1; if ((k.Kalan -= y) <= 0) l.RemoveAt(i); }
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext c)
    {
        foreach (var k in l)
        {
            double b = k.Boy, e = b * kareler[0].PixelWidth / kareler[0].PixelHeight; c.PushTransform(new TranslateTransform(k.X, k.Y)); c.PushTransform(new RotateTransform(k.Aci)); if (k.Ayna) c.PushTransform(new ScaleTransform(-1, 1));
            c.DrawImage(kareler[(int)(k.Faz * Kare) % Kare], new Rect(-e / 2, -b / 2, e, b)); if (k.Ayna) c.Pop(); c.Pop(); c.Pop();
        }
    }
}
