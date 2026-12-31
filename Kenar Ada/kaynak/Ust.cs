// Üst ada: müzik çalınca ekranın üst ortasında belirir, vuruşlarla hareket eder.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Medya = Windows.Media.Control;
using Akis = Windows.Storage.Streams;

// Ses örneklerinden beş bant seviyesi, vuruş ve tempo çıkarır.
class Ritim
{
    public readonly float[] Bant = new float[5]; public volatile int Vurus; public volatile int Bpm;
    // Dinleme modu için ayrı ayrı vuruşlar: 0 bas davul, 1 trampet ve alkış, 2 zil.
    public readonly int[] Atak = new int[3]; public readonly float[] Siddet = new float[3]; readonly double[] on3 = { -6, -6, -6 }, ort3 = new double[3]; readonly int[] son3 = { -100, -100, -100 }; readonly double[] ham = new double[5];
    readonly double[] f = new double[4], top = new double[5], enYuksek = { .05, .05, .05, .05, .05 }; 
    double onceki = -6, ort; int n, kare, sonVurus = -100;

    // 48 bantlık tayf: 40 Hz ile 14 kHz arası, kulağın duyduğu gibi eşit aralıklı.
    public const int Bantlar = 48; public readonly float[] Cubuk = new float[Bantlar]; const int F = 2048; readonly float[] halka = new float[F]; readonly double[] re = new double[F], im = new double[F]; int hyer, hsay; double doruk = -30;

    void Tayf(int hiz)
    {
        for (int i = 0; i < F; i++) { re[i] = halka[(hyer + i) % F] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (F - 1))); im[i] = 0; }
        for (int i = 1, j = 0; i < F; i++) { int b = F >> 1; for (; (j & b) != 0; b >>= 1) j ^= b; j ^= b; if (i < j) { double q = re[i]; re[i] = re[j]; re[j] = q; } }
        for (int l = 2; l <= F; l <<= 1) { double a = -2 * Math.PI / l, wr = Math.Cos(a), wi = Math.Sin(a); for (int i = 0; i < F; i += l) { double cr = 1, ci = 0; for (int k = 0; k < l / 2; k++) { int p = i + k, q = p + l / 2; double tr = re[q] * cr - im[q] * ci, ti = re[q] * ci + im[q] * cr; re[q] = re[p] - tr; im[q] = im[p] - ti; re[p] += tr; im[p] += ti; double n_ = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = n_; } } }
        double ust = -90; for (int b = 0; b < Bantlar; b++)
        {
            double f0 = 40 * Math.Pow(350, b / (double)Bantlar), f1 = 40 * Math.Pow(350, (b + 1.0) / Bantlar), i0 = f0 * F / hiz, i1 = Math.Min(F / 2 - 2, f1 * F / hiz), g = 0; if (i1 - i0 < 1) { int k = (int)i0; double o = i0 - k; g = Buyuk(k) * (1 - o) + Buyuk(k + 1) * o; } else for (int k = (int)i0; k <= (int)i1; k++) g = Math.Max(g, Buyuk(k));
            // Tizler doğal olarak zayıftır, oktav başına biraz yükseltilir.
            double db = 20 * Math.Log10(g * 4 / F + 1e-6) + 3.2 * Math.Log(f0 / 40, 2); ust = Math.Max(ust, db); float v = (float)Math.Max(0, Math.Min(1, (db - doruk + 34) / 34)); v = v * v * (1.6f - 0.6f * v); Cubuk[b] += (v - Cubuk[b]) * (v > Cubuk[b] ? 0.72f : 0.17f);
        }
        doruk = ust > doruk ? doruk + (ust - doruk) * 0.25 : Math.Max(-38, doruk - 0.025);
    }

    // Son sesin dalga biçimi. Yukarı geçen sıfır noktasından başlatılır ki çizgi titremesin, akar gibi görünsün.
    double dalgaTepe = 0.05;
    public void DalgaAl(float[] h)
    {
        int adim = 4, n = h.Length * adim, bas = hyer, ilk = 0; for (int i = 1; i < F - n; i++) if (halka[(bas + i - 1) % F] <= 0 && halka[(bas + i) % F] > 0) { ilk = i; break; }
        double t = 0.004; for (int i = 0; i < h.Length; i++) { float x = halka[(bas + ilk + i * adim) % F]; h[i] = x; t = Math.Max(t, Math.Abs(x)); } dalgaTepe = Math.Max(t, dalgaTepe * 0.994); for (int i = 0; i < h.Length; i++) h[i] = (float)(h[i] / Math.Max(0.02, dalgaTepe));
    }

    double Buyuk(int k) { return Math.Sqrt(re[k] * re[k] + im[k] * im[k]); }

    public TempoIzci T; int tVurus; double sesTepe = 0.02; public bool Tutuyor { get { return T != null && T.Tutuyor; } }

    public void Isle(float x, int hiz)
    {
        // Uygulamanın sesi kısıksa da aynı duyulsun; çok yavaş ayarlandığı için sakin ve coşkulu bölüm farkı korunur.
        sesTepe = Math.Max(Math.Abs(x), sesTepe - sesTepe / (hiz * 45.0)); x = (float)(x * Math.Min(60, 0.75 / Math.Max(0.004, sesTepe)));
        if (T == null) T = new TempoIzci(hiz); T.Isle(x); if (T.Vurus != tVurus) { tVurus = T.Vurus; if (T.Tutuyor) { Vurus++; Bpm = (int)Math.Round(T.Bpm); } else Bpm = 0; }
        halka[hyer] = x; hyer = (hyer + 1) % F; if (++hsay >= hiz / 62) { hsay = 0; Tayf(hiz); }
        double[] kes = { 150, 400, 1200, 4000 }; double alt = 0;
        for (int i = 0; i < 4; i++) { f[i] += (1 - Math.Exp(-2 * Math.PI * kes[i] / hiz)) * (x - f[i]); double b = f[i] - alt; top[i] += b * b; alt = f[i]; }
        top[4] += (x - alt) * (x - alt);
        if (++n < hiz / 100) return;
        double bas = 0;
        for (int i = 0; i < 5; i++)
        {
            double r = Math.Sqrt(top[i] / n); if (i == 0) bas = r; ham[i] = r; top[i] = 0;
            enYuksek[i] = Math.Max(Math.Max(r, enYuksek[i] * 0.9985), 0.004);
            float v = (float)Math.Pow(r / enYuksek[i], 0.8); Bant[i] = v > Bant[i] ? Bant[i] + (v - Bant[i]) * 0.6f : Bant[i] + (v - Bant[i]) * 0.14f;
        }
        n = 0;
        // Bas sesin aniden yükseldiği an vuruştur.
        double l = Math.Log10(bas + 1e-4), d = Math.Max(0, l - onceki); onceki += (l - onceki) * 0.5; ort += (d - ort) * 0.01;
        Bolumle(); Atakla(0, ham[0], ham[0] / enYuksek[0], 15); Atakla(1, ham[3] + 0.4 * ham[2], ham[3] / enYuksek[3], 13); Atakla(2, ham[4] + 0.4 * ham[3], ham[4] / enYuksek[4], 8);
        
        if (d > ort * 2.2 + 0.08 && kare - sonVurus > 26) { sonVurus = kare; if (!Tutuyor) Vurus++; }
        ++kare;
    }

    // Şarkının bölümü desibelle ölçülür. Tavan şarkının en dolu yeridir; sessiz giriş "dolu" sanılmasın diye alt sınırı vardır.
    // Parti, dolu bölüm sürdükçe açık kalır. Patlama, sesin son saniyelere göre birden fırladığı andır.
    public volatile float Yogunluk, Yukselis; public volatile int Patlama; public volatile bool Parti; double kisa, uzunE, tavan = -15, bTepe = 0.01, bHiz, bosluk, dolu, sonPatlama = -99, saat, partiSay;

    void Bolumle()
    {
        saat += 0.01; double e = 0; for (int i = 0; i < 5; i++) e += ham[i] * ham[i]; e += ham[0] * ham[0]; kisa += (e - kisa) * 0.022; double L = 10 * Math.Log10(kisa + 1e-7), U = 10 * Math.Log10(uzunE + 1e-7); bool ses = L > -42;
        if (L > tavan) tavan += (L - tavan) * 0.006; else tavan = Math.Max(-26, tavan - 0.0004); double y = Math.Max(0, Math.Min(1, (L - tavan + 13) / 11)); Yogunluk += (float)((y - Yogunluk) * 0.03);
        bHiz += (ham[0] - bHiz) * 0.035; bTepe = Math.Max(bHiz, bTepe * 0.99988); bool az = bHiz < bTepe * 0.3; bool don = false;
        if (az && ses) bosluk += 0.01; else { don = !az && bosluk > 1.6 && dolu > 2; bosluk = 0; if (!az) dolu += 0.01; }
        bool firla = saat > 6 && L - U > 5.5 && L > tavan - 6; if ((firla || don && L > tavan - 7) && saat - sonPatlama > 9) { Patlama++; sonPatlama = saat; Parti = true; partiSay = 0; }
        uzunE += (kisa - uzunE) * 0.0022; float h = ses && dolu > 2 ? (float)Math.Max(0, Math.Min(1, (bosluk - 0.9) / 5)) : 0; Yukselis += (h - Yukselis) * (h > Yukselis ? 0.05f : 0.3f);
        if (!Parti) { partiSay = Yogunluk > 0.8 ? partiSay + 0.01 : 0; if (partiSay > 1.5) { Parti = true; partiSay = 0; } } else { partiSay = Yogunluk < 0.5 && saat - sonPatlama > 3 ? partiSay + 0.01 : 0; if (partiSay > 1.3) { Parti = false; partiSay = 0; } }
    }

    void Atakla(int k, double ses, double dolu, int bekle)
    {
        double l = Math.Log10(ses + 2e-4), d = Math.Max(0, l - on3[k]); on3[k] += (l - on3[k]) * (l > on3[k] ? 0.6 : 0.22); ort3[k] += (d - ort3[k]) * 0.012;
        if (d < ort3[k] * 2.4 + 0.075 || dolu < 0.22 || kare - son3[k] < bekle) return;
        if (k == 1 && dolu < 0.45) return; // bas davulun tıkırtısı trampet sanılmasın, birlikte vururlarsa ikisi de sayılsın
        son3[k] = kare; Siddet[k] = (float)Math.Min(1, 0.25 + 0.75 * dolu * Math.Min(1, d / 0.35)); Atak[k]++;
    }

    public void Sifirla() { if (T != null) T.Sifirla(); bosluk = dolu = saat = partiSay = kisa = uzunE = 0; /* tavan şarkılar arasında korunur: uygulamanın ses düzeyini böylece öğrenir */ sonPatlama = -99; bTepe = 0.01; Yukselis = Yogunluk = 0; Parti = false; Bpm = 0; kare = 0; sonVurus = -100; }
    public void Sondur() { for (int i = 0; i < 5; i++) Bant[i] *= 0.8f; for (int i = 0; i < Bantlar; i++) Cubuk[i] *= 0.86f; }
}

// Hoparlöre giden sesi dinler. Hiçbir şey kaydetmez.
class Dinleyici
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Sayac { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISayac { void _1(); [PreserveSig] int GetDefaultAudioEndpoint(int akis, int rol, out ICihaz c); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ICihaz { void Activate(ref Guid g, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); void _2(); void GetId([MarshalAs(UnmanagedType.LPWStr)] out string s); }
    [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IIstemci
    {
        void Initialize(int mod, int bayrak, long sure, long donem, IntPtr bicim, IntPtr oturum); void _2(); void _3(); void _4(); void _5();
        void GetMixFormat(out IntPtr b); void _7(); void Start(); void Stop(); void _10(); void _11(); void GetService(ref Guid g, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    }
    [ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IYakala { void GetBuffer(out IntPtr v, out int kare, out int bayrak, out long a, out long b); void ReleaseBuffer(int kare); void GetNextPacketSize(out int n); }

    public readonly Ritim Ritim = new Ritim(); volatile bool acik; Thread is_;

    public void Ac(bool ac)
    {
        if (ac == acik) return; acik = ac; if (!ac) return;
        Ritim.Sifirla(); is_ = new Thread(Dongu) { IsBackground = true, Name = "Ritim" }; is_.Start();
    }

    void Dongu()
    {
        var ben = Thread.CurrentThread;
        while (acik && is_ == ben) { try { Dinle(ben); } catch (COMException) { } catch (InvalidCastException) { return; } if (acik) Thread.Sleep(1000); }
    }

    void Dinle(Thread ben)
    {
        var s = (ISayac)new Sayac(); ICihaz c; if (s.GetDefaultAudioEndpoint(0, 1, out c) != 0) return; string kimlik; c.GetId(out kimlik);
        Guid gi = typeof(IIstemci).GUID, gy = typeof(IYakala).GUID; object o; c.Activate(ref gi, 23, IntPtr.Zero, out o); var ist = (IIstemci)o;
        IntPtr b; ist.GetMixFormat(out b);
        int kanal = Marshal.ReadInt16(b, 2), hiz = Marshal.ReadInt32(b, 4), bit = Marshal.ReadInt16(b, 14);
        ist.Initialize(0, 0x20000, 2000000, 0, b, IntPtr.Zero); Marshal.FreeCoTaskMem(b);
        ist.GetService(ref gy, out o); var y = (IYakala)o; ist.Start(); var t = new float[0]; int tur = 0, sessiz = 0;
        try
        {
            while (acik && is_ == ben)
            {
                Thread.Sleep(12); int n; y.GetNextPacketSize(out n); if (n == 0) { if (++sessiz > 8) Ritim.Sondur(); } else sessiz = 0;
                while (n > 0)
                {
                    IntPtr v; int k, bay; long p, q; y.GetBuffer(out v, out k, out bay, out p, out q);
                    if (bit == 32)
                    {
                        if (t.Length < k * kanal) t = new float[k * kanal]; bool bos = (bay & 2) != 0; if (!bos) Marshal.Copy(v, t, 0, k * kanal);
                        for (int i = 0; i < k; i++) { float x = 0; if (!bos) { for (int j = 0; j < kanal; j++) x += t[i * kanal + j]; x /= kanal; } Ritim.Isle(x, hiz); }
                    }
                    y.ReleaseBuffer(k); y.GetNextPacketSize(out n);
                }
                // Kulaklık takılınca ses başka cihaza geçer, oradan dinlemeye devam et.
                if (++tur % 200 == 0) { ICihaz c2; string k2; if (s.GetDefaultAudioEndpoint(0, 1, out c2) != 0) return; c2.GetId(out k2); if (k2 != kimlik) return; }
            }
        }
        finally { try { ist.Stop(); } catch (COMException) { } Marshal.ReleaseComObject(y); Marshal.ReleaseComObject(ist); }
    }
}

class UstAda : Window
{
    readonly Sivi sivi = new Sivi(); readonly Grid kucuk = new Grid(), buyuk = new Grid(); readonly System.Diagnostics.Stopwatch saat = System.Diagnostics.Stopwatch.StartNew(); bool akiyor;
    readonly Image kapakK = new Image { Stretch = Stretch.UniformToFill }, kapakB = new Image { Stretch = Stretch.UniformToFill }; readonly TextBlock ad, sanatci, tempo; readonly Button oynat, geri, ileri, dinleBut; Dinleme dinleme; Color anaRenk = Color.FromRgb(0xDD, 0xE3, 0xEA); readonly ScaleTransform sure = new ScaleTransform(0, 1);
    readonly Dinleyici din = new Dinleyici(); readonly DispatcherTimer izle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
    Medya.GlobalSystemMediaTransportControlsSessionManager yon; Medya.GlobalSystemMediaTransportControlsSession oturum; string parca = ""; bool tamEkran, caliyor, acik, bakiyor; int sonVurus, tur; DateTime durdu;

    public static Task<T> Bekle<T>(Windows.Foundation.IAsyncOperation<T> o)
    {
        var t = new TaskCompletionSource<T>(); o.Completed = (i, d) => { try { t.TrySetResult(i.GetResults()); } catch (Exception e) { t.TrySetException(e); } }; return t.Task;
    }

    static Border Kapak(Image i, double b, double k)
    {
        var g = new Grid { Width = b, Height = b, Clip = new RectangleGeometry(new Rect(0, 0, b, b), k, k) }; g.Children.Add(new Border { Background = Tema.B("#42464B"), Child = Tema.Ikon("\uE8D6", b * 0.45) }); ((TextBlock)((Border)g.Children[0]).Child).Foreground = Tema.Soluk; g.Children.Add(i); return new Border { Child = g, VerticalAlignment = VerticalAlignment.Center };
    }

    public UstAda()
    {
        Title = "Müzik adası"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true; FontFamily = Tema.Metin;
        WindowStartupLocation = WindowStartupLocation.Manual; Width = 600; Height = 270; sivi.Coskulu = Ayar.Al("cosku", "1") == "1"; Top = 0; Ortala();
        var kc = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; kc.Children.Add(Kapak(kapakK, 22, 6)); kucuk.Children.Add(kc);

        var b = new DockPanel { Margin = new Thickness(14, 12, 14, 12) }; var kp = Kapak(kapakB, 92, 12); DockPanel.SetDock(kp, Dock.Left); b.Children.Add(kp);
        var y = new Grid { Margin = new Thickness(14, 0, 0, 0) }; foreach (var h in new[] { GridLength.Auto, GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto }) y.RowDefinitions.Add(new RowDefinition { Height = h });
        ad = Tema.Yaz("", 15, Tema.Yazi); ad.FontWeight = FontWeights.SemiBold; ad.TextWrapping = TextWrapping.NoWrap; ad.TextTrimming = TextTrimming.CharacterEllipsis; y.Children.Add(ad);
        sanatci = Tema.Yaz("", 13, Tema.Soluk); sanatci.TextWrapping = TextWrapping.NoWrap; sanatci.TextTrimming = TextTrimming.CharacterEllipsis; Grid.SetRow(sanatci, 1); y.Children.Add(sanatci);
        tempo = Tema.Yaz("", 12.5, Tema.Soluk); var d = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; Grid.SetRow(d, 2);
        geri = Dugme("\uE892", "Önceki şarkı", o => o.TrySkipPreviousAsync()); oynat = Dugme("\uE769", "Duraklat", o => o.TryTogglePlayPauseAsync()); ileri = Dugme("\uE893", "Sonraki şarkı", o => o.TrySkipNextAsync());
        d.Children.Add(geri); d.Children.Add(oynat); d.Children.Add(ileri); dinleBut = Tema.IkonDugme("\uE706", "Şarkı dinleme modunu aç", 16, DinlemeAc); dinleBut.Focusable = false; dinleBut.Width = dinleBut.Height = 36; dinleBut.Padding = new Thickness(0); dinleBut.Margin = new Thickness(8, 0, 0, 0); d.Children.Add(dinleBut); tempo.Margin = new Thickness(12, 0, 0, 0); d.Children.Add(tempo); y.Children.Add(d);
        var ray = new Grid { Height = 3 }; ray.Children.Add(new Border { Background = Tema.Cizgi, CornerRadius = new CornerRadius(1.5) }); ray.Children.Add(new Border { Background = Tema.Vurgu, CornerRadius = new CornerRadius(1.5), RenderTransform = sure }); Grid.SetRow(ray, 3); y.Children.Add(ray);
        b.Children.Add(y); buyuk.Children.Add(b); buyuk.Width = 380; buyuk.Height = 116; buyuk.Visibility = Visibility.Collapsed; buyuk.HorizontalAlignment = HorizontalAlignment.Center;
        kucuk.Height = 34; kucuk.VerticalAlignment = VerticalAlignment.Top; kucuk.IsHitTestVisible = false; buyuk.VerticalAlignment = VerticalAlignment.Top;
        var ic = new Grid(); ic.Children.Add(sivi); ic.Children.Add(kucuk); ic.Children.Add(buyuk); Content = ic;
        SourceInitialized += delegate { var h = new WindowInteropHelper(this).Handle; Win.SetWindowLong(h, -20, Win.GetWindowLong(h, -20) | 0x08000000 | 0x80); };
        izle.Tick += delegate { Izle(); };
    }

    public bool Coskulu { set { sivi.Coskulu = value; Ak(true); } }

    // Mod yalnızca buradan açılır; müzik adası kaybolunca kendiliğinden kapanır.
    void DinlemeAc()
    {
        if (dinleme != null) { DinlemeKapat(false); return; }
        dinleme = new Dinleme(true); dinleme.Isik.Renk = anaRenk; dinleme.Isik.Kapak = kapakB.Source; dinleme.Basla(new WindowInteropHelper(this).Handle); dinleBut.Background = Tema.Vurgu; ((TextBlock)dinleBut.Content).Foreground = Tema.B("#292B2E"); System.Windows.Automation.AutomationProperties.SetName(dinleBut, "Şarkı dinleme modunu kapat");
    }

    void DinlemeKapat(bool hemen)
    {
        if (dinleme == null) return; if (hemen) dinleme.Bitir(); else dinleme.Bitis(); dinleme = null; dinleBut.Background = Brushes.Transparent; ((TextBlock)dinleBut.Content).ClearValue(TextBlock.ForegroundProperty); System.Windows.Automation.AutomationProperties.SetName(dinleBut, "Şarkı dinleme modunu aç");
    }

    public void DinlemeYenile() { if (dinleme != null) { DinlemeKapat(true); DinlemeAc(); } }
    public void DinlemeGucu() { if (dinleme != null) { dinleme.Isik.Guc = Dinleme.Guc; dinleme.Isik.Tarz = Ayar.Al("dinletarz", "Karışık"); } }

    void Ortala() { Left = (SystemParameters.PrimaryScreenWidth - Width) / 2; }

    // Akış yalnızca hareket varken çizilir, durulunca işlemciyi bırakır.
    void Ak(bool ac)
    {
        if (ac == akiyor) return; akiyor = ac; saat.Restart(); if (ac) CompositionTarget.Rendering += Ciz; else CompositionTarget.Rendering -= Ciz;
    }

    Button Dugme(string kod, string ad, Func<Medya.GlobalSystemMediaTransportControlsSession, object> a)
    {
        var b = Tema.IkonDugme(kod, ad, 16, delegate { try { if (oturum != null) a(oturum); } catch (Exception) { } tur = 0; }); b.Focusable = false; b.Width = b.Height = 36; b.Padding = new Thickness(0); b.Margin = new Thickness(0, 0, 4, 0); return b;
    }

    public async void Basla()
    {
        try { yon = await Bekle(Medya.GlobalSystemMediaTransportControlsSessionManager.RequestAsync()); izle.Start(); } catch (Exception) { Bildirim.Goster("Müzik bilgisine erişilemedi, müzik adası açılamadı"); }
    }

    public void Kapat() { izle.Stop(); DinlemeKapat(true); Ak(false); din.Ac(false); Close(); }

    async void Izle()
    {
        if (tur++ % 18 == 0 && !bakiyor) { bakiyor = true; try { await Bak(); } catch (Exception) { oturum = null; caliyor = false; } finally { bakiyor = false; } }
        if (tur % 8 == 1) tamEkran = Win.TamEkranVar(); bool goster = oturum != null && (caliyor || acik || (DateTime.Now - durdu).TotalSeconds < 60) && !tamEkran && !Secim.Acik;
        if (goster && !IsVisible) { Ortala(); Show(); Opacity = 0; BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(180))); }
        else if (!goster && IsVisible) { Buyut(false); Ak(false); sivi.Yari = sivi.Derin = 0; Hide(); }
        din.Ac(goster && caliyor); if (goster) Ak(true);
        if (!goster) { if (!tamEkran && !Secim.Acik) DinlemeKapat(false); return; }
        Win.P p; if (!Win.GetCursorPos(out p)) return; double s = Win.Olcek, x = p.X / s - Left - Width / 2, y = p.Y / s - Top;
        bool ust = Math.Abs(x) < sivi.HedefYari + (acik ? 16 : 0) && y >= 0 && y < sivi.HedefDerin + (acik ? 18 : 0);
        if (ust != acik) Buyut(ust);
    }

    async Task Bak()
    {
        var l = yon.GetSessions(); Medya.GlobalSystemMediaTransportControlsSession o = null; var c = Medya.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        var su = yon.GetCurrentSession(); if (su != null && su.GetPlaybackInfo().PlaybackStatus == c) o = su; if (o == null) o = l.FirstOrDefault(z => z.GetPlaybackInfo().PlaybackStatus == c) ?? su;
        if (o == null) { oturum = null; caliyor = false; return; }
        var b = o.GetPlaybackInfo(); bool simdi = b.PlaybackStatus == c; if (caliyor && !simdi) durdu = DateTime.Now; caliyor = simdi; oturum = o;
        ((TextBlock)oynat.Content).Text = simdi ? "\uE769" : "\uE768"; System.Windows.Automation.AutomationProperties.SetName(oynat, simdi ? "Duraklat" : "Oynat"); geri.IsEnabled = b.Controls.IsPreviousEnabled; ileri.IsEnabled = b.Controls.IsNextEnabled;
        var t = o.GetTimelineProperties(); double top = (t.EndTime - t.StartTime).TotalSeconds, yer = (t.Position - t.StartTime).TotalSeconds + (simdi && t.LastUpdatedTime.Year > 2000 ? (DateTimeOffset.Now - t.LastUpdatedTime).TotalSeconds : 0); sure.ScaleX = top > 0 ? Math.Max(0, Math.Min(1, yer / top)) : 0;
        var m = await Bekle(o.TryGetMediaPropertiesAsync()); var yeni = o.SourceAppUserModelId + "|" + m.Title + "|" + m.Artist + "|" + (m.Thumbnail != null); if (yeni == parca) return;
        parca = yeni; din.Ritim.Sifirla(); ad.Text = string.IsNullOrWhiteSpace(m.Title) ? "Çalan ses" : m.Title; sanatci.Text = m.Artist; ImageSource r = null;
        if (m.Thumbnail != null) try
            {
                using (var a = await Bekle(m.Thumbnail.OpenReadAsync())) using (var k = new Akis.DataReader(a.GetInputStreamAt(0)))
                {
                    var is_ = k.LoadAsync((uint)a.Size); var z = new TaskCompletionSource<bool>(); is_.Completed = (i, q) => z.TrySetResult(true); await z.Task; var v = new byte[k.UnconsumedBufferLength]; k.ReadBytes(v);
                    var bi = new BitmapImage(); bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; bi.DecodePixelHeight = 200; bi.StreamSource = new MemoryStream(v); bi.EndInit(); bi.Freeze(); r = bi;
                }
            }
            catch (Exception) { }
        kapakK.Source = kapakB.Source = r; anaRenk = Baskin(r as BitmapSource); sivi.Renk = anaRenk; if (dinleme != null) { dinleme.Isik.Renk = anaRenk; dinleme.Isik.Kapak = r; }
    }

    void Buyut(bool b)
    {
        if (acik == b) return; acik = b; kucuk.Visibility = b ? Visibility.Collapsed : Visibility.Visible; buyuk.Visibility = b ? Visibility.Visible : Visibility.Collapsed; sivi.HedefYari = b ? 196 : 58; sivi.HedefDerin = b ? 124 : 38; if (caliyor && b) sivi.Vur(0.3);
        if (SystemParameters.ClientAreaAnimation) (b ? buyuk : kucuk).BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200)) { BeginTime = TimeSpan.FromMilliseconds(b ? 90 : 60), FillBehavior = FillBehavior.Stop });
    }

    static readonly float[] sessiz = new float[5];

    void Ciz(object o, EventArgs e)
    {
        double dt = saat.Elapsed.TotalSeconds; if (dt < 0.012) return; saat.Restart(); var r = din.Ritim; bool oyna = caliyor && SystemParameters.ClientAreaAnimation;
        if (r.Vurus != sonVurus) { sonVurus = r.Vurus; if (oyna) sivi.Vur(0.35 + 0.65 * r.Bant[0]); }
        sivi.Ilerle(dt, oyna ? r.Bant : sessiz); tempo.Text = r.Bpm > 0 ? r.Bpm + " BPM" : ""; if (!oyna && sivi.Durgun) Ak(false);
    }

    // Kapağın en canlı rengi sıvının ışığı olur.
    static Color Baskin(BitmapSource b)
    {
        var ilk = Color.FromRgb(0xD9, 0xDC, 0xE0); if (b == null) return ilk; var k = new FormatConvertedBitmap(new TransformedBitmap(b, new ScaleTransform(24.0 / b.PixelWidth, 24.0 / b.PixelHeight)), PixelFormats.Bgra32, null, 0);
        var v = new byte[k.PixelWidth * k.PixelHeight * 4]; k.CopyPixels(v, k.PixelWidth * 4, 0); double r = 0, g = 0, m = 0, t = 0;
        for (int i = 0; i < v.Length; i += 4) { double en = Math.Max(v[i], Math.Max(v[i + 1], v[i + 2])), az = Math.Min(v[i], Math.Min(v[i + 1], v[i + 2])), a = en < 40 ? 0 : (en - az) / en; a = a * a * en; m += v[i] * a; g += v[i + 1] * a; r += v[i + 2] * a; t += a; }
        if (t < 2000) return Color.FromRgb(0xDD, 0xE3, 0xEA); double y = 235 / Math.Max(1, Math.Max(r, Math.Max(g, m)) / t); return Color.FromRgb((byte)Math.Min(255, r / t * y), (byte)Math.Min(255, g / t * y), (byte)Math.Min(255, m / t * y));
    }

    public void Oynat(bool b) { Ak(true); Buyut(b); sivi.Vur(0.9); }

    // Geliştirme: örnek vuruşların "an" saniye sonrasını gösterir.
    public void Ornek(bool b, double an)
    {
        ad.Text = "Cornfield Chase"; sanatci.Text = "Hans Zimmer"; tempo.Text = "96 BPM"; sure.ScaleX = 0.4; Left = -9000; Show(); Buyut(b); var f = new float[5]; int vurus = -1;
        for (double t = 0; t < an; t += 1 / 60.0) { double q = t % 0.5; if ((int)(t / 0.5) != vurus) { vurus = (int)(t / 0.5); sivi.Vur(0.95); } f[0] = (float)Math.Exp(-q * 7); f[1] = 0.4f; f[2] = 0.35f; f[3] = 0.45f; f[4] = (float)(0.5 * Math.Exp(-(t % 0.25) * 9)); sivi.Ilerle(1 / 60.0, f); }
    }
}
