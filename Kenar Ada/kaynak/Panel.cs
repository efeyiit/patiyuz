// Alt adanın ses paneli ile Bluetooth ve arka plan uygulamaları paneli.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Radyo = Windows.Devices.Radios;

// Windows ses nesnesi uygulama başına tektir. Panel ile ritim dinleyicisi onu ayrı türlerle açarsa biri ötekinin nesnesini tanımaz ve hata verir; ikisi de buradan alır.
static class SesKapisi { public static object Ac() { return Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"))); } }

static class SesYonet
{
    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] class Ilke { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISayac { void EnumAudioEndpoints(int a, int d, out IListe l); [PreserveSig] int GetDefaultAudioEndpoint(int a, int r, out ICihaz c); }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IListe { void GetCount(out int n); void Item(int i, out ICihaz c); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ICihaz { void Activate(ref Guid g, int c, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); void OpenPropertyStore(int a, out IDepo d); void GetId([MarshalAs(UnmanagedType.LPWStr)] out string s); }
    [StructLayout(LayoutKind.Sequential)] struct Anahtar { public Guid G; public int P; }
    [StructLayout(LayoutKind.Explicit, Size = 24)] struct Deger { [FieldOffset(0)] public short T; [FieldOffset(8)] public IntPtr P; }
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDepo { void _1(); void _2(); void GetValue(ref Anahtar k, out Deger v); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISes { void _1(); void _2(); void _3(); void _4(); void SetMasterVolumeLevelScalar(float v, ref Guid g); void _6(); void GetMasterVolumeLevelScalar(out float v); void _8(); void _9(); void _10(); void _11(); void SetMute(int m, ref Guid g); void GetMute(out int m); }
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IOturumlar { void _1(); void _2(); void GetSessionEnumerator(out ISira s); }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISira { void GetCount(out int n); void GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IOturum { void GetState(out int s); void _2(); void _3(); void _4(); void _5(); void _6(); void _7(); void _8(); void _9(); void _10(); void _11(); [PreserveSig] int GetProcessId(out int p); [PreserveSig] int IsSystemSoundsSession(); }
    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IKisik { void SetMasterVolume(float v, ref Guid g); void GetMasterVolume(out float v); void SetMute(int m, ref Guid g); void GetMute(out int m); }
    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IIlke { void _1(); void _2(); void _3(); void _4(); void _5(); void _6(); void _7(); void _8(); void _9(); void _10(); [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int rol); }

    public class Cihaz { public string Id, Ad; public bool Secili; }
    public class Uygulama { public string Yol, Ad; public List<IKisik> S = new List<IKisik>(); public bool Sistem; }
    static Guid bos = Guid.Empty;

    static ICihaz Varsayilan() { ICihaz c; return ((ISayac)SesKapisi.Ac()).GetDefaultAudioEndpoint(0, 1, out c) == 0 ? c : null; }
    static T Al<T>(ICihaz c) where T : class { var g = typeof(T).GUID; object o; c.Activate(ref g, 23, IntPtr.Zero, out o); return (T)o; }
    public static bool Oku(out double ses, out bool kisik) { ses = 0; kisik = false; try { var c = Varsayilan(); if (c == null) return false; var s = Al<ISes>(c); float v; int m; s.GetMasterVolumeLevelScalar(out v); s.GetMute(out m); ses = v; kisik = m != 0; return true; } catch (Exception) { return false; } }
    public static void Yaz(double v) { try { var s = Al<ISes>(Varsayilan()); s.SetMasterVolumeLevelScalar((float)Math.Max(0, Math.Min(1, v)), ref bos); if (v > 0) s.SetMute(0, ref bos); } catch (Exception) { } }
    public static void Kis(bool k) { try { Al<ISes>(Varsayilan()).SetMute(k ? 1 : 0, ref bos); } catch (Exception) { } }

    public static List<Cihaz> Cihazlar()
    {
        var l = new List<Cihaz>(); try
        {
            var v = Varsayilan(); string sec = null; if (v != null) v.GetId(out sec); IListe s; ((ISayac)SesKapisi.Ac()).EnumAudioEndpoints(0, 1, out s); int n; s.GetCount(out n);
            for (int i = 0; i < n; i++) { ICihaz c; s.Item(i, out c); string id; c.GetId(out id); IDepo d; c.OpenPropertyStore(0, out d); var k = new Anahtar { G = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), P = 14 }; Deger z; d.GetValue(ref k, out z); l.Add(new Cihaz { Id = id, Ad = z.T == 31 ? Marshal.PtrToStringUni(z.P) : "Ses cihazı", Secili = id == sec }); if (z.T == 31) Marshal.FreeCoTaskMem(z.P); }
        }
        catch (Exception) { }
        return l;
    }

    public static bool Sec(string id) { try { var p = (IIlke)new Ilke(); bool t = true; for (int r = 0; r < 3; r++) t &= p.SetDefaultEndpoint(id, r) == 0; return t; } catch (Exception) { return false; } }

    public static List<Uygulama> Uygulamalar()
    {
        var l = new List<Uygulama>(); try
        {
            ISira s; Al<IOturumlar>(Varsayilan()).GetSessionEnumerator(out s); int n; s.GetCount(out n);
            for (int i = 0; i < n; i++)
            {
                object o; s.GetSession(i, out o); var q = (IOturum)o; int d, p; q.GetState(out d); if (d == 2) continue; q.GetProcessId(out p); bool sis = q.IsSystemSoundsSession() == 0; string y = sis ? "sistem" : Kabuk.Yol(p); if (y == null || p == System.Diagnostics.Process.GetCurrentProcess().Id) continue;
                var u = l.FirstOrDefault(x => x.Yol == y); if (u == null) l.Add(u = new Uygulama { Yol = y, Sistem = sis, Ad = sis ? "Sistem sesleri" : AltAda.Isim(y) }); u.S.Add((IKisik)o);
            }
        }
        catch (Exception) { }
        return l.OrderBy(x => x.Sistem).ToList();
    }

    public static double Seviye(Uygulama u) { try { float v; int m; u.S[0].GetMasterVolume(out v); u.S[0].GetMute(out m); return m != 0 ? 0 : v; } catch (Exception) { return 0; } }
    public static void Seviye(Uygulama u, double v) { foreach (var s in u.S) try { s.SetMasterVolume((float)v, ref bos); s.SetMute(0, ref bos); } catch (Exception) { } }
}

// Alt adanın üstünde açılan kutu. Dışına tıklayınca kapanır.
class AltPanel : Window
{
    readonly TranslateTransform k = new TranslateTransform(); readonly Yay yay; readonly Border dis; bool kapaniyor, basili = true; public string Ad;

    public AltPanel(string ad, string baslik, FrameworkElement ic, Func<double> orta, Func<double> alt)
    {
        Ad = ad; Title = baslik; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; Topmost = true; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = -9000; FontFamily = Tema.Metin; Foreground = Tema.Yazi; UseLayoutRounding = true;
        var t = Tema.Yaz(baslik, 17, Tema.Yazi); t.FontWeight = FontWeights.SemiBold; t.Margin = new Thickness(4, 0, 0, 12); var d = new StackPanel { Width = 340 }; d.Children.Add(t); d.Children.Add(ic);
        Content = dis = new Border { Background = Tema.Zemin, BorderBrush = Tema.Cizgi, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(20), Padding = new Thickness(18, 16, 18, 18), Child = new ScrollViewer { Content = d, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = SystemParameters.PrimaryScreenHeight - 160 }, RenderTransform = k };
        yay = new Yay(18, 0.3, 0.85, 0.1, x => { k.Y = x; dis.Opacity = Math.Max(0, Math.Min(1, 1 - x / 18)); if (kapaniyor && x > 17) Close(); });
        SourceInitialized += delegate { var h = new WindowInteropHelper(this).Handle; Win.SetWindowLong(h, -20, Win.GetWindowLong(h, -20) | 0x08000000 | 0x80); };
        SizeChanged += delegate { Left = Math.Max(8, Math.Min(SystemParameters.PrimaryScreenWidth - ActualWidth - 8, orta() - ActualWidth / 2)); Top = alt() - ActualHeight; };
        yay.Zorla(18);
    }

    public void Ac() { Show(); yay.Git(0); }
    public void Kapan() { if (kapaniyor) return; kapaniyor = true; if (SystemParameters.ClientAreaAnimation) yay.Git(18.5); else Close(); }
    // Panel dışına yeni bir tıklama olduysa true.
    public bool DisariTiklandi(double x, double y, Rect ada) { bool b = Win.GetAsyncKeyState(1) < 0, yeni = b && !basili; basili = b; return yeni && !new Rect(Left, Top, ActualWidth, ActualHeight).Contains(x, y) && !ada.Contains(x, y); }
}

static class Paneller
{
    static TextBlock Ara(string s) { var t = Tema.Yaz(s, 12.5, Tema.Soluk); t.Margin = new Thickness(4, 16, 0, 7); return t; }
    static TextBlock Tek(string s) { var t = Tema.Yaz(s, 13.5, Tema.Yazi); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; return t; }

    static Button Satir(UIElement sol, string ad, string sag, Action a)
    {
        var d = new DockPanel { Width = 312 }; if (sol != null) { var b = new Border { Width = 32, Child = sol, HorizontalAlignment = HorizontalAlignment.Left }; DockPanel.SetDock(b, Dock.Left); d.Children.Add(b); }
        if (sag != null) { var t = Tema.Yaz(sag, 12.5, Tema.Soluk); DockPanel.SetDock(t, Dock.Right); d.Children.Add(t); } d.Children.Add(Tek(ad)); var q = Tema.Dugme("", a); q.Content = d; q.Background = Brushes.Transparent; q.Padding = new Thickness(10, 8, 10, 8); q.Focusable = false; System.Windows.Automation.AutomationProperties.SetName(q, ad); return q;
    }

    static UIElement Simge(string yol) { var b = AltAda.SimgeAl(yol); if (b == null) return Tema.Ikon("\uECAA", 17); var i = new Image { Source = b, Width = 20, Height = 20, HorizontalAlignment = HorizontalAlignment.Left }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); return i; }

    static DockPanel Surgu(UIElement sol, string ad, double deger, Action<double> yaz, out Slider s, out TextBlock yuzde)
    {
        var d = new DockPanel { Margin = new Thickness(4, 4, 4, 4), Height = 32 }; DockPanel.SetDock(sol, Dock.Left); d.Children.Add(sol); var y = Tema.Yaz(((int)Math.Round(deger * 100)).ToString(), 13, Tema.Soluk); y.Width = 32; y.TextAlignment = TextAlignment.Right; DockPanel.SetDock(y, Dock.Right); d.Children.Add(y);
        var q = new Slider { Minimum = 0, Maximum = 1, Value = deger, IsMoveToPointEnabled = true, SmallChange = 0.02, LargeChange = 0.1, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0), Focusable = false }; System.Windows.Automation.AutomationProperties.SetName(q, ad + " sesi");
        q.ValueChanged += (o, e) => { y.Text = ((int)Math.Round(e.NewValue * 100)).ToString(); if (q.Tag == null) yaz(e.NewValue); }; q.PreviewMouseWheel += (o, e) => { q.Value += e.Delta > 0 ? 0.02 : -0.02; e.Handled = true; }; d.Children.Add(q); s = q; yuzde = y; return d;
    }

    public static FrameworkElement Ses(DispatcherTimer zaman)
    {
        var p = new StackPanel(); Action kur = null; kur = () =>
        {
            p.Children.Clear(); double v; bool kisik; if (!SesYonet.Oku(out v, out kisik)) { p.Children.Add(Tema.Yaz("Ses çıkışı bulunamadı. Hoparlör ya da kulaklığın takılı mı?", 13.5, Tema.Soluk)); return; }
            Slider ana; TextBlock yz; var ik = Tema.IkonDugme(kisik ? "\uE74F" : "\uE767", "Sesi kapat ya da aç", 17, null_); ik.Width = ik.Height = 32; ik.Padding = new Thickness(0); ik.Focusable = false; var ad = Surgu(ik, "Ana", v, SesYonet.Yaz, out ana, out yz); p.Children.Add(ad);
            Action<bool> goster = m => { ((TextBlock)ik.Content).Text = m ? "\uE74F" : "\uE767"; ana.Opacity = m ? 0.45 : 1; }; goster(kisik); ik.Click += delegate { double q; bool m; if (SesYonet.Oku(out q, out m)) { SesYonet.Kis(!m); goster(!m); } };
            // Klavyeden değişince de çubuk yerini bulsun.
            zaman.Tick += delegate { double q; bool m; if (ana.IsMouseCaptureWithin || !SesYonet.Oku(out q, out m)) return; goster(m); if (Math.Abs(ana.Value - q) > 0.005) { ana.Tag = 1; ana.Value = q; ana.Tag = null; } };
            var c = SesYonet.Cihazlar(); if (c.Count > 0) p.Children.Add(Ara("Sesin çıkacağı yer")); foreach (var x in c) { var z = x; var i = Tema.Ikon(z.Secili ? "\uE73E" : "\uE7F5", 15); i.HorizontalAlignment = HorizontalAlignment.Left; var b = Satir(i, z.Ad, null, delegate { if (z.Secili) return; if (SesYonet.Sec(z.Id)) kur(); else Bildirim.Goster("Ses çıkışı değiştirilemedi"); }); if (z.Secili) b.Background = Tema.Yuzey; p.Children.Add(b); }
            var u = SesYonet.Uygulamalar(); if (u.Count > 0) p.Children.Add(Ara("Uygulamalar")); foreach (var x in u) { var z = x; Slider s; TextBlock t; var sol = new Border { Width = 32, Child = z.Sistem ? (UIElement)Tema.Ikon("\uE770", 17) : Simge(z.Yol), ToolTip = z.Ad }; var st = new StackPanel(); var n = Tema.Yaz(z.Ad, 12.5, Tema.Soluk); n.Margin = new Thickness(42, 4, 0, -4); st.Children.Add(n); st.Children.Add(Surgu(sol, z.Ad, SesYonet.Seviye(z), q => SesYonet.Seviye(z, q), out s, out t)); p.Children.Add(st); }
            var ay = Satir(null, "Windows ses ayarları", null, delegate { System.Diagnostics.Process.Start("ms-settings:sound"); }); ay.Margin = new Thickness(0, 12, 0, 0); ay.Background = Tema.Yuzey; p.Children.Add(ay);
        }; kur(); return p;
    }

    static void null_() { }

    static readonly Dictionary<string, string> klasorler = new Dictionary<string, string> { { "{6D809377-6AF0-444B-8957-A3773F02200E}", Environment.GetEnvironmentVariable("ProgramW6432") }, { "{7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E}", Environment.GetEnvironmentVariable("ProgramFiles(x86)") }, { "{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}", Environment.SystemDirectory }, { "{F38BF404-1D43-42F2-9305-67DE0B28FC23}", Environment.GetFolderPath(Environment.SpecialFolder.Windows) } };

    // Windows'un simge kaydında olup şu an çalışan uygulamalar.
    public static List<string> ArkaPlan()
    {
        var calisan = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (var p in System.Diagnostics.Process.GetProcesses()) { var y = Kabuk.Yol(p.Id); if (y != null) calisan.Add(y); p.Dispose(); }
        var l = new List<string>(); using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings")) if (k != null) foreach (var a in k.GetSubKeyNames()) using (var s = k.OpenSubKey(a))
                    {
                        var y = s.GetValue("ExecutablePath") as string; if (string.IsNullOrEmpty(y)) continue; foreach (var q in klasorler) if (q.Value != null && y.StartsWith(q.Key, StringComparison.OrdinalIgnoreCase)) y = q.Value + y.Substring(q.Key.Length);
                        var ad = Path.GetFileName(y).ToLowerInvariant(); if (calisan.Contains(y) && ad != "explorer.exe" && ad != "securityhealthsystray.exe" && !l.Contains(y, StringComparer.OrdinalIgnoreCase)) l.Add(y);
                    }
        return l.OrderBy(AltAda.Isim).ToList();
    }

    static Button Anahtar(string kod, string ad, bool acik, Action a)
    {
        var st = new StackPanel { Orientation = Orientation.Horizontal }; var i = Tema.Ikon(kod, 17); var t = Tema.Yaz(ad, 13.5, Tema.Yazi); t.Margin = new Thickness(10, 0, 0, 0); var kn = new StackPanel(); kn.Children.Add(t); var dr = Tema.Yaz(acik ? "Açık" : "Kapalı", 11.5, Tema.Soluk); dr.Margin = new Thickness(10, 0, 0, 0); kn.Children.Add(dr); st.Children.Add(i); st.Children.Add(kn);
        if (acik) { i.Foreground = t.Foreground = Tema.B("#292B2E"); dr.Foreground = Tema.B("#54585D"); }
        var b = Tema.Dugme("", a); b.Content = st; b.Focusable = false; b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Background = acik ? Tema.Vurgu : Tema.Yuzey; b.Padding = new Thickness(14, 10, 14, 11); b.Margin = new Thickness(0, 0, 6, 0); System.Windows.Automation.AutomationProperties.SetName(b, ad + (acik ? " açık" : " kapalı")); return b;
    }

    public static FrameworkElement Arka(Action kapat, Action cubuk, Action hizli)
    {
        var p = new StackPanel(); var ust = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 }; p.Children.Add(ust); var bt = new StackPanel(); p.Children.Add(bt); Radyolar(ust, bt);
        var l = ArkaPlan(); p.Children.Add(Ara("Arka planda çalışanlar")); if (l.Count == 0) { var t = Tema.Yaz("Şu an arka planda uygulama yok.", 13.5, Tema.Soluk); t.Margin = new Thickness(4, 0, 0, 0); p.Children.Add(t); }
        foreach (var x in l) { var y = x; p.Children.Add(Satir(Simge(y), AltAda.Isim(y), null, delegate { kapat(); OneGetir(y); })); }
        var g = Satir(null, "Windows hızlı ayarları", null, delegate { kapat(); hizli(); }); g.Margin = new Thickness(0, 14, 0, 6); g.Background = Tema.Yuzey; p.Children.Add(g); var c = Satir(null, "Asıl görev çubuğunu göster", null, delegate { kapat(); cubuk(); }); c.Background = Tema.Yuzey; p.Children.Add(c); return p;
    }

    // Penceresi varsa öne alır, yoksa uygulamayı yeniden çağırır; çoğu uygulama kendi penceresini açar.
    static void OneGetir(string y)
    {
        var w = Kabuk.Pencereler().FirstOrDefault(q => string.Equals(Kabuk.PencereYolu(q.H), y, StringComparison.OrdinalIgnoreCase)); if (w != null) { Kabuk.OneAl(w.H); return; }
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(y) { WorkingDirectory = Path.GetDirectoryName(y) }); } catch (Exception) { Bildirim.Goster(AltAda.Isim(y) + " buradan açılamadı. Asıl görev çubuğundan deneyebilirsin."); }
    }

    static async void Radyolar(Panel ust, StackPanel bt)
    {
        try
        {
            await UstAda.Bekle(Radyo.Radio.RequestAccessAsync()); var l = await UstAda.Bekle(Radyo.Radio.GetRadiosAsync()); ust.Children.Clear(); bt.Children.Clear(); bool acik = false;
            foreach (var x in l.Where(x => x.Kind == Radyo.RadioKind.Bluetooth || x.Kind == Radyo.RadioKind.WiFi).OrderBy(x => x.Kind == Radyo.RadioKind.Bluetooth ? 0 : 1))
            {
                var r = x; bool a = r.State == Radyo.RadioState.On, b = r.Kind == Radyo.RadioKind.Bluetooth; if (b) acik = a;
                ust.Children.Add(Anahtar(b ? "\uE702" : "\uE701", b ? "Bluetooth" : "Wi-Fi", a, async delegate { try { await UstAda.Bekle(r.SetStateAsync(a ? Radyo.RadioState.Off : Radyo.RadioState.On)); await Task.Delay(500); } catch (Exception) { Bildirim.Goster("Değiştirilemedi, Windows izin vermedi"); } Radyolar(ust, bt); }));
            }
            if (!acik) return; bt.Children.Add(Ara("Bluetooth cihazları"));
            var c = await UstAda.Bekle(Windows.Devices.Enumeration.DeviceInformation.FindAllAsync(Windows.Devices.Bluetooth.BluetoothDevice.GetDeviceSelectorFromConnectionStatus(Windows.Devices.Bluetooth.BluetoothConnectionStatus.Connected)));
            foreach (var x in c) { var i = Tema.Ikon("\uE702", 15); i.HorizontalAlignment = HorizontalAlignment.Left; bt.Children.Add(Satir(i, x.Name, "Bağlı", null_)); }
            var q = Tema.Ikon("\uE710", 14); q.HorizontalAlignment = HorizontalAlignment.Left; bt.Children.Add(Satir(q, c.Count == 0 ? "Bağlı cihaz yok, cihaz bağla" : "Başka cihaz bağla", null, delegate { System.Diagnostics.Process.Start("ms-settings:bluetooth"); }));
        }
        catch (Exception) { bt.Children.Clear(); bt.Children.Add(Tema.Yaz("Bluetooth bilgisine ulaşılamadı.", 13, Tema.Soluk)); }
    }
}
