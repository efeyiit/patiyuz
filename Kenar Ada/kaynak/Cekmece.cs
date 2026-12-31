// Sağ adadan çıkan, ona yapışık çekmece. Bütün araçlar bunun içinde açılır.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// Çekmecenin içine konan başlıklı küçük bölüm.
class Levha : Border
{
    protected readonly StackPanel Ic = new StackPanel(); protected readonly TextBlock Baslik; public event Action Kapandi; public Action Kapatici;

    public Levha(string baslik, double en)
    {
        Width = en; Padding = new Thickness(22, 18, 16, 22);
        Baslik = Tema.Yaz(baslik, 17, Tema.Yazi); Baslik.FontWeight = FontWeights.SemiBold; var ust = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var k = Tema.IkonDugme("\uE711", "Kapat", 11, Close); DockPanel.SetDock(k, Dock.Right); ust.Children.Add(k); ust.Children.Add(Baslik); var d = new StackPanel(); d.Children.Add(ust); d.Children.Add(Ic); Child = d;
    }

    public void Koy(UIElement e) { Ic.Children.Add(e); }
    public void Close() { if (Kapatici != null) Kapatici(); }
    public void Bitir() { if (Kapandi != null) Kapandi(); }
}

class Cekmece : Window
{
    const double Bosluk = 56, Kavis = 20; readonly double adaEn, enCok; readonly Canvas kok = new Canvas(); readonly System.Windows.Shapes.Path sekil = new System.Windows.Shapes.Path { Fill = Tema.Zemin }; readonly Grid tutucu = new Grid { ClipToBounds = false }; readonly Canvas kirp = new Canvas();
    readonly Yay en, boy, solma; double g, h, ustSinir, altSinir, orta; FrameworkElement icerik; string ad; Action bitince;
    public bool Acik { get { return ad != null; } } public string Ad { get { return ad; } } public bool Kipirdiyor { get { return g > 0.5; } }

    public Cekmece(double adaEn, double adaBoy, double adaOrta, double enCok)
    {
        this.adaEn = adaEn; this.enCok = enCok; Title = "Kenar Ada çekmecesi"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; FontFamily = Tema.Metin; AllowDrop = true;
        WindowStartupLocation = WindowStartupLocation.Manual; UseLayoutRounding = true; var a = SystemParameters.WorkArea; Width = enCok + Bosluk + Kavis; Height = Math.Min(a.Height - 16, 860); Left = a.Right - adaEn - enCok - Bosluk; Top = Math.Max(a.Top + 8, Math.Min(a.Bottom - 8 - Height, adaOrta - Height / 2));
        orta = adaOrta - Top; ustSinir = orta - adaBoy / 2; altSinir = orta + adaBoy / 2; h = adaBoy;
        kirp.Children.Add(tutucu); kok.Children.Add(sekil); kok.Children.Add(kirp); Content = kok;
        yanasma = new Yay(0, 0.42, 0.95, 0.2, x => ic.X = x); hayaletSol = new Yay(0, 0.2, 1, 0.01, x => { hayalet.Opacity = Math.Max(0, Math.Min(1, x)); if (x < 0.02) hayalet.Source = null; }); tutucu.RenderTransform = ic; kirp.Children.Add(hayalet);
        en = new Yay(0, 0.5, 0.9, 0.3, x => { g = Math.Max(0, x); Ciz(); if (x == en.Hedef) Onbellek(false); if (g < 8 && ad == null) /* son 8 piksel zaten adanın altında kalır */ Bitti(); }); boy = new Yay(h, 0.46, 0.92, 0.3, x => { h = x; Ciz(); }); solma = new Yay(1, 0.2, 1, 0.01, x => tutucu.Opacity = Math.Max(0, Math.Min(1, x)));
        disari.Tick += delegate { DisariBak(); };
        KeyDown += (o, e) => { if (e.Key == Key.Escape && !e.Handled) Kapat(); };
    }

    // İmleç panelden ve adadan çıkıp kısa süre dönmezse kapanır. Düğme basılıyken ve dosya seçme gibi kendi penceremiz öndeyken beklenir.
    bool girdi; readonly System.Diagnostics.Stopwatch ayrilik = new System.Diagnostics.Stopwatch(); const int Sabir = 450; const double Pay = 24;
    void ImlecBak(bool basik)
    {
        Win.P p; if (!Win.GetCursorPos(out p)) return; var ben = new System.Windows.Interop.WindowInteropHelper(this).Handle; double s = Win.Olcek, x = p.X / s - Left, y = p.Y / s - Top, y0 = Math.Max(4, orta - h / 2), sol = SagKenar - g;
        bool ic = x > sol - Pay && y > y0 - Pay && y < y0 + h + Pay && x < SagKenar + Pay || x > SagKenar - Pay && y > ustSinir - Pay && y < altSinir + Pay || Win.Kok(Win.Noktada(p.X, p.Y)) == ben;
        if (ic) { girdi = true; ayrilik.Reset(); return; }
        var on = Win.GetForegroundWindow(); if (!girdi || basik || on != ben && Win.Bizim(on)) { ayrilik.Reset(); return; }
        if (!ayrilik.IsRunning) ayrilik.Restart(); else if (ayrilik.ElapsedMilliseconds >= Sabir) Kapat();
    }

    // Başka bir programa tıklanınca kapanır. Sürükleme sayılmaz, yoksa klasörden panele dosya bırakılamaz.
    readonly System.Windows.Threading.DispatcherTimer disari = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) }; bool basili, yabanci; Win.P basis;
    void DisariBak()
    {
        bool b = Win.GetAsyncKeyState(1) < 0; ImlecBak(b); if (ad == null || b == basili) return; basili = b; Win.P p; if (!Win.GetCursorPos(out p)) return;
        if (b) { basis = p; yabanci = !Win.Bizim(Win.Noktada(p.X, p.Y)); }
        else if (yabanci) { yabanci = false; if (Math.Abs(p.X - basis.X) < 7 && Math.Abs(p.Y - basis.Y) < 7) Kapat(); }
    }

    // Hareket sürerken içerik tek resim gibi taşınır, durunca yeniden keskin çizilir.
    void Onbellek(bool ac) { if (!ac) tutucu.CacheMode = null; else if (tutucu.CacheMode == null) tutucu.CacheMode = new BitmapCache(Win.Olcek) { SnapsToDevicePixels = true }; }
    readonly System.Windows.Controls.Image hayalet = new System.Windows.Controls.Image { IsHitTestVisible = false, Opacity = 0, Stretch = Stretch.Fill }; readonly TranslateTransform ic = new TranslateTransform(); Yay yanasma, hayaletSol;

    void HayaletAl()
    {
        if (icerik == null || icerik.ActualWidth < 1 || !SystemParameters.ClientAreaAnimation) return; double s = Win.Olcek; var r = new System.Windows.Media.Imaging.RenderTargetBitmap((int)(icerik.ActualWidth * s), (int)(icerik.ActualHeight * s), 96 * s, 96 * s, PixelFormats.Pbgra32); r.Render(icerik); r.Freeze();
        hayalet.Source = r; hayalet.Width = icerik.ActualWidth; hayalet.Height = icerik.ActualHeight; Canvas.SetLeft(hayalet, Canvas.GetLeft(tutucu)); Canvas.SetTop(hayalet, Canvas.GetTop(tutucu)); hayaletSol.Zorla(1); hayaletSol.Git(0);
    }

    // Ağır paneli ilk açılıştan önce ekran dışında bir kez çizdirir, böylece ilk basışta takılmaz.
    public async void Isit(FrameworkElement e)
    {
        if (IsVisible || ad != null) return; double l = Left; Left = -9000; ShowActivated = false; Show(); tutucu.Children.Add(e); tutucu.Width = e.Width; UpdateLayout(); await System.Threading.Tasks.Task.Delay(350); if (ad == null) { tutucu.Children.Clear(); Hide(); } ShowActivated = true; Left = l;
    }

    double SagKenar { get { return enCok + Bosluk; } }
    public double EnFazlaBoy { get { return Height - 8; } }

    // bitince: içerik çekmeceden çıkınca bir kez çağrılır.
    public void Ac(string ad, FrameworkElement e, Action bitince)
    {
        var eski = this.bitince; this.bitince = null; if (icerik != null) icerik.SizeChanged -= Degisti; bool degisim = this.ad != null || g > 1; if (degisim) HayaletAl(); if (eski != null) eski(); tutucu.Children.Clear();
        this.ad = ad; this.bitince = bitince; icerik = e; tutucu.Children.Add(e); tutucu.Width = e.Width; e.Measure(new Size(e.Width, double.PositiveInfinity)); double b = Oturt(double.IsNaN(e.Height) ? e.DesiredSize.Height : e.Height); e.SizeChanged += Degisti;
        // Büyük panel oranla değil pikselle esner, yoksa taşması abartılı kaçar.
        double es = e.Width > 700 ? 0.72 : 0.58; en.Esnet(es); boy.Esnet(es); if (!IsVisible) Show(); if (!disari.IsEnabled) { basili = Win.GetAsyncKeyState(1) < 0; yabanci = girdi = false; ayrilik.Reset(); disari.Start(); } if (!degisim) { boy.Zorla(Cekirdek(b)); boy.Git(b, 0.07); } else { boy.Git(b); solma.Zorla(0); solma.Git(1, 0.05); yanasma.Zorla(30); yanasma.Git(0, 0.03); } if (!degisim) { solma.Zorla(0); solma.Git(1, 0.13); yanasma.Zorla(0); } if (Math.Abs(g - e.Width) > 1) Onbellek(true); en.Git(e.Width); Activate();
        Dispatcher.BeginInvoke(new Action(() => { if (icerik == e) e.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)); }), System.Windows.Threading.DispatcherPriority.Input);
    }

    void Degisti(object o, SizeChangedEventArgs e) { if (e.HeightChanged && ad != null) boy.Git(Oturt(e.NewSize.Height)); }

    // Adayla boyu birbirine çok yakınsa eşitler, birleşim yerinde çentik kalmaz.
    double Oturt(double b) { double ada = altSinir - ustSinir; b = Math.Min(b, EnFazlaBoy); return b > ada - 2 * Kavis - 24 && b < ada + 2 * Kavis ? ada : b; }

    public void Kapat() { if (ad == null) return; ad = null; disari.Stop(); en.Esnet(1); boy.Esnet(1); Onbellek(true); boy.Git(Cekirdek(h)); en.Git(0, 0.03); solma.Git(0, 0.08); }

    // Çekmecenin adadan ilk kabardığı boy: hep adanın içinde kalır.
    double Cekirdek(double b) { return Math.Min(150, Math.Min(b, altSinir - ustSinir) * 0.5); }

    void Bitti()
    {
        if (icerik != null) icerik.SizeChanged -= Degisti; tutucu.Children.Clear(); icerik = null; Onbellek(false); hayalet.Source = null; var b = bitince; bitince = null; if (IsVisible) Hide(); if (b != null) b();
    }

    void Ciz()
    {
        double x1 = SagKenar, sol = x1 - g; if (g < 0.5) { sekil.Data = null; return; }
        double y0 = Math.Max(4, orta - h / 2), y1 = y0 + h; if (y1 > Height - 4) { y1 = Height - 4; y0 = Math.Max(4, y1 - h); } double boyu = y1 - y0, r = Math.Min(24, Math.Min(g, boyu) / 2);
        // Hızlıyken ön kenar balon gibi kabarır, durunca düzleşir.
        double sisik = Math.Max(-10, Math.Min(20, en.Hiz * 0.011 + boy.Hiz * 0.006)) * Math.Min(1, g / 90), orta_ = (y0 + y1) / 2;
        var f = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var s = f.Open())
        {
            s.BeginFigure(new Point(sol + r, y0), true, true); Birles(s, x1, sol + r, y0, ustSinir, 1, true); Birles(s, x1, sol + r, y1, altSinir, -1, false);
            s.QuadraticBezierTo(new Point(sol, y1), new Point(sol - sisik * 0.35, y1 - r), true, true); s.QuadraticBezierTo(new Point(sol - sisik * 1.65, orta_), new Point(sol - sisik * 0.35, y0 + r), true, true); s.QuadraticBezierTo(new Point(sol, y0), new Point(sol + r, y0), true, true);
        }
        f.Freeze(); sekil.Data = f; if (icerik == null) return;
        // İçerik çekmecenin sol kenarına ve ortasına bağlıdır; şekil genişledikçe açığa çıkar.
        tutucu.Height = double.IsNaN(icerik.Height) ? double.NaN : Math.Min(icerik.Height, EnFazlaBoy); double ib = double.IsNaN(tutucu.Height) ? icerik.ActualHeight > 0 ? icerik.ActualHeight : icerik.DesiredSize.Height : tutucu.Height;
        Canvas.SetLeft(tutucu, sol); Canvas.SetTop(tutucu, y0 + (boyu - ib) / 2); kirp.Clip = new RectangleGeometry(new Rect(sol, y0, Math.Max(0, x1 - sol), boyu), r, r);
    }

    // Çekmece kenarının adayla birleştiği köşe. Çekmece adanın içindeyken, hizasındayken ve onu aştığında kesintisiz aynı eğriye dönüşür.
    void Birles(StreamGeometryContext s, double x1, double x0, double y, double sinir, int yon, bool ust)
    {
        double icte = (y - sinir) * yon, buyume = Math.Min(1, g / 70); var n = new List<Point[]>();
        if (icte >= 0)
        {
            // Adanın yuvarlak köşesine yaklaşınca kavis küçülür, köşe dolar.
            double k = Math.Max(0, Math.Min(Kavis * buyume, icte - 2)), dolgu = Math.Max(0, Math.Min(24, 24 - icte)); double xs = Math.Max(x0, x1 - k);
            n.Add(new[] { new Point(xs, y) }); if (k > 0.5) n.Add(new[] { new Point(x1, y), new Point(x1, y - k * yon) }); if (dolgu > 0.5) { n.Add(new[] { new Point(x1 + Kavis, Math.Abs(y - sinir) < 0.5 ? sinir : sinir + icte * yon) }); n.Add(new[] { new Point(x1 + Kavis, sinir + 24 * yon) }); }
            n.Add(new[] { new Point(x1 + 2, (k > 0.5 && dolgu <= 0.5 ? y - k * yon : sinir + 24 * yon)) }); n.Add(new[] { new Point(x1 + 2, orta) });
        }
        else
        {
            double tasan = -icte, k = Math.Min(Kavis * buyume, tasan / 2), q = Math.Min(24, tasan - k); q = Math.Min(q, Math.Max(0, x1 - x0));
            n.Add(new[] { new Point(x1 - q, y) }); n.Add(new[] { new Point(x1, y), new Point(x1, y + q * yon) }); n.Add(new[] { new Point(x1, sinir - k * yon) }); n.Add(new[] { new Point(x1, sinir), new Point(x1 + k, sinir) }); n.Add(new[] { new Point(x1 + Kavis, sinir) }); n.Add(new[] { new Point(x1 + Kavis, sinir + 24 * yon) }); n.Add(new[] { new Point(x1 + 2, sinir + 24 * yon) }); n.Add(new[] { new Point(x1 + 2, orta) });
        }
        if (ust) { foreach (var p in n) if (p.Length == 1) s.LineTo(p[0], true, true); else s.QuadraticBezierTo(p[0], p[1], true, true); return; }
        // Alt köşe aynı yolu tersten yürür.
        for (int i = n.Count - 1; i > 0; i--) { var once = n[i - 1][n[i - 1].Length - 1]; if (n[i].Length == 1) s.LineTo(once, true, true); else s.QuadraticBezierTo(n[i][0], once, true, true); }
        s.LineTo(new Point(x0, y), true, true);
    }
    public void Kare(double oran, double boyOrani) { g = icerik.Width * oran; h = Cekirdek(boy.Hedef) + (boy.Hedef - Cekirdek(boy.Hedef)) * boyOrani; tutucu.Opacity = 1; Ciz(); }
}
