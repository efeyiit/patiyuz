// Alt ada: açık ve sabitlenen uygulamalar. Yer kaplamaz, üstüne pencere gelince saklanır. Asıl görev çubuğu gizlenir.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// Belgeler\Kenar Ada\ayar.txt içindeki basit ayarlar.
static class Ayar
{
    static readonly string Dosya = Path.Combine(Path.GetDirectoryName(NotKarti.Dosya), "ayar.txt"); static readonly Dictionary<string, string> d = new Dictionary<string, string>();
    static Ayar() { try { if (File.Exists(Dosya)) foreach (var s in File.ReadAllLines(Dosya)) { int i = s.IndexOf('='); if (i > 0) d[s.Substring(0, i)] = s.Substring(i + 1); } } catch (IOException) { } }
    public static string Al(string k, string ilk) { string v; return d.TryGetValue(k, out v) ? v : ilk; }
    public static void Koy(string k, string v) { d[k] = v; try { Directory.CreateDirectory(Path.GetDirectoryName(Dosya)); File.WriteAllLines(Dosya, d.Select(x => x.Key + "=" + x.Value)); } catch (IOException) { } }
}

static class Kabuk
{
    [StructLayout(LayoutKind.Sequential)] public struct Cubuk { public int Boy; public IntPtr H; public uint Mesaj; public uint Kenar; public Win.R R; public IntPtr L; }
    [StructLayout(LayoutKind.Sequential)] struct Anahtar { public Guid G; public int P; }
    [StructLayout(LayoutKind.Sequential)] struct Boyut { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Bilgi { public int Boy, En, Yuk; public short Duz, Bit; public int S, B, X, Y, K, O; }
    [StructLayout(LayoutKind.Explicit, Size = 24)] struct Deger { [FieldOffset(0)] public short T; [FieldOffset(8)] public IntPtr P; }
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDepo { void _1(); void _2(); [PreserveSig] int GetValue(ref Anahtar k, out Deger v); }
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IResimci { [PreserveSig] int GetImage(Boyut b, int f, out IntPtr h); }
    delegate bool Gez(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(Gez g, IntPtr l);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int k);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint k);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int p);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int k);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern void keybd_event(byte k, byte s, uint f, IntPtr e);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessage(string s);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool b, int p);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder s, ref int n);
    [DllImport("shell32.dll")] public static extern IntPtr SHAppBarMessage(uint m, ref Cubuk c);
    [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid g, [MarshalAs(UnmanagedType.Interface)] out IDepo d);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string s, IntPtr b, ref Guid g, [MarshalAs(UnmanagedType.Interface)] out IResimci o);
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref Deger v);
    [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr h, uint b, uint n, byte[] v, ref Bilgi i, uint u);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d);

    public class Pencere { public IntPtr H; public string Ad, Anahtar; }

    static string Kimlik(IntPtr h)
    {
        var g = new Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"); IDepo d; if (SHGetPropertyStoreForWindow(h, ref g, out d) != 0) return null;
        var k = new Anahtar { G = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), P = 5 }; Deger v; string s = null; if (d.GetValue(ref k, out v) == 0 && v.T == 31) s = Marshal.PtrToStringUni(v.P); PropVariantClear(ref v); Marshal.ReleaseComObject(d); return s;
    }

    public static string PencereYolu(IntPtr h) { int p; GetWindowThreadProcessId(h, out p); return Yol(p); }
    public static string Yol(int p)
    {
        var h = OpenProcess(0x1000, false, p); if (h == IntPtr.Zero) return null; try { var s = new StringBuilder(1024); int n = 1024; return QueryFullProcessImageName(h, 0, s, ref n) ? s.ToString() : null; } finally { CloseHandle(h); }
    }

    static readonly Dictionary<IntPtr, string> bellek = new Dictionary<IntPtr, string>();

    public static List<Pencere> Pencereler()
    {
        var l = new List<Pencere>(); int ben = System.Diagnostics.Process.GetCurrentProcess().Id;
        EnumWindows((h, _) =>
        {
            if (!IsWindowVisible(h)) return true; int s = Win.GetWindowLong(h, -20); bool uyg = (s & 0x40000) != 0;
            if (!uyg && ((s & 0x80) != 0 || (s & 0x08000000) != 0 || GetWindow(h, 4) != IntPtr.Zero)) return true;
            int gizli; if (DwmGetWindowAttribute(h, 14, out gizli, 4) == 0 && gizli != 0) return true;
            var a = new StringBuilder(256); if (GetWindowText(h, a, 256) == 0) return true; int p; GetWindowThreadProcessId(h, out p); if (p == ben) return true;
            var c = new StringBuilder(64); Win.GetClassName(h, c, 64); if (c.ToString() == "Progman") return true;
            string k; if (!bellek.TryGetValue(h, out k)) { var id = Kimlik(h); k = id != null && id.Contains("!") ? "shell:AppsFolder\\" + id : Yol(p); if (k == null) return true; bellek[h] = k; }
            l.Add(new Pencere { H = h, Ad = a.ToString(), Anahtar = k }); return true;
        }, IntPtr.Zero);
        foreach (var h in bellek.Keys.Except(l.Select(x => x.H)).ToList()) bellek.Remove(h);
        return l;
    }

    public static void OneAl(IntPtr h) { if (IsIconic(h)) ShowWindowAsync(h, 9); SetForegroundWindow(h); }
    public static void Kucult(IntPtr h) { ShowWindowAsync(h, 6); }

    public static BitmapSource Simge(string yol, int b)
    {
        var g = typeof(IResimci).GUID; IResimci r; if (SHCreateItemFromParsingName(yol, IntPtr.Zero, ref g, out r) != 0) return null; IntPtr h; int s = r.GetImage(new Boyut { X = b, Y = b }, 4, out h); Marshal.ReleaseComObject(r); if (s != 0) return null;
        var i = new Bilgi { Boy = 40, En = b, Yuk = -b, Duz = 1, Bit = 32 }; var v = new byte[b * b * 4]; var dc = GetDC(IntPtr.Zero); try { GetDIBits(dc, h, 0, (uint)b, v, ref i, 0); } finally { ReleaseDC(IntPtr.Zero, dc); Win.DeleteObject(h); }
        // Kabuk kimi simgeyi alfasıyla çarpılmış, kimini düz verir; yanlış okunursa kenarlar tırtıklı görünür.
        bool saydam = false, duz = false; for (int q = 0; q < v.Length; q += 4) { byte al = v[q + 3]; if (al != 0) saydam = true; if (v[q] > al || v[q + 1] > al || v[q + 2] > al) duz = true; }
        var z = BitmapSource.Create(b, b, 96, 96, !saydam ? PixelFormats.Bgr32 : duz ? PixelFormats.Bgra32 : PixelFormats.Pbgra32, null, v, b * 4); z.Freeze(); return z;
    }
}

class AltAda : Window
{
    class Uyg { public string Anahtar, Ad; public bool Sabit; public List<Kabuk.Pencere> P = new List<Kabuk.Pencere>(); }
    readonly StackPanel sira = new StackPanel { Orientation = Orientation.Horizontal }; readonly TextBlock saat, tarih; readonly Onizleme on = new Onizleme(); Button ustBut, sesBut, arkaBut; AltPanel panel; int ustSure, onUzak; readonly DispatcherTimer izle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) }; readonly Dictionary<string, BitmapSource> simgeler = new Dictionary<string, BitmapSource>(); readonly Dictionary<string, Border> cizgiler = new Dictionary<string, Border>();
    readonly List<string> sabit; string imza = ""; IntPtr h, onceki; Window menu; int menuUzak; readonly DispatcherTimer hizli = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) }; readonly TranslateTransform kay = new TranslateTransform(); readonly Dictionary<Button, Uyg> dugmeler = new Dictionary<Button, Uyg>(); readonly Dictionary<Button, Yay> olcekler = new Dictionary<Button, Yay>(); Yay genis, inis; Border govde; bool ustunde, sakli, cubukAcik; int kenarda, uzakta; DateTime cubukAn; List<Kabuk.Pencere> son = new List<Kabuk.Pencere>(); readonly uint yeniCubuk = Kabuk.RegisterWindowMessage("TaskbarCreated"); readonly bool gelistirme;
    public static bool Etkin { get { return Ayar.Al("altada", "1") == "1"; } }

    public AltAda(bool gelistirme)
    {
        this.gelistirme = gelistirme; Title = "Alt ada"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true; FontFamily = Tema.Metin; Width = Math.Min(1500, SystemParameters.PrimaryScreenWidth); Height = 72; UseLayoutRounding = true; WindowStartupLocation = WindowStartupLocation.Manual; Left = -9000;
        var k = new StackPanel { Orientation = Orientation.Horizontal }; var pen = new System.Windows.Controls.Primitives.UniformGrid { Rows = 2, Columns = 2, Width = 22, Height = 22 }; for (int i = 0; i < 4; i++) pen.Children.Add(new Border { Background = Tema.Yazi, Margin = new Thickness(1), CornerRadius = new CornerRadius(1.5) });
        var b = Dugme(pen, "Başlat", delegate { Kabuk.keybd_event(0x5B, 0, 0, IntPtr.Zero); Kabuk.keybd_event(0x5B, 0, 2, IntPtr.Zero); }); k.Children.Add(b); k.Children.Add(sira);
        var hz = Dugme(Tema.Ikon("\uE767", 16), "Ses", delegate { PanelAc("ses"); }); hz.Width = 38; hz.Margin = new Thickness(6, 0, 0, 0); hz.PreviewMouseWheel += (o, e) => { double v; bool m; if (SesYonet.Oku(out v, out m)) SesYonet.Yaz(v + (e.Delta > 0 ? 0.02 : -0.02)); }; sesBut = hz; k.Children.Add(hz);
        var gc = Dugme(Tema.Ikon("\uE70E", 13), "Bluetooth ve arka plan uygulamaları", delegate { PanelAc("arka"); }); gc.Width = 38; arkaBut = gc; k.Children.Add(gc);
        saat = Tema.Yaz("", 14, Tema.Yazi); saat.FontWeight = FontWeights.SemiBold; tarih = Tema.Yaz("", 13, Tema.Soluk); tarih.Margin = new Thickness(9, 0, 0, 0); saat.TextWrapping = tarih.TextWrapping = TextWrapping.NoWrap; var zs = new StackPanel { Orientation = Orientation.Horizontal }; zs.Children.Add(saat); zs.Children.Add(tarih);
        var sd = Dugme(zs, "Takvim ve bildirimler", delegate { Tus(0x4E); }); sd.Width = double.NaN; sd.Padding = new Thickness(11, 0, 11, 0); k.Children.Add(sd);
        k.HorizontalAlignment = HorizontalAlignment.Center;
        Content = govde = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Height = 58, RenderTransform = kay, Background = Tema.Zemin, BorderBrush = Tema.Cizgi, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(20), Padding = new Thickness(6, 4, 6, 4), Child = k };
        genis = new Yay(200, 0.34, 0.85, 0.2, q => govde.Width = Math.Max(60, q)); inis = new Yay(0, 0.36, 0.82, 0.2, q => kay.Y = q); SizeChanged += delegate { Ortala(); };
        SourceInitialized += delegate { h = new WindowInteropHelper(this).Handle; Win.SetWindowLong(h, -20, Win.GetWindowLong(h, -20) | 0x08000000 | 0x80); HwndSource.FromHwnd(h).AddHook(Mesaj); if (!gelistirme) CubukGizle(); };
        hizli.Tick += delegate { Saklan(); };
        izle.Tick += delegate { Yenile(); };
        var s = Ayar.Al("sabit", null); sabit = s != null ? s.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).ToList() : CubuktanAl();
    }

    public void Basla() { Yenile(); Show(); izle.Start(); if (!gelistirme) hizli.Start(); }

    // Windows tuşu + verilen tuş
    static void Tus(byte t) { Kabuk.keybd_event(0x5B, 0, 0, IntPtr.Zero); Kabuk.keybd_event(t, 0, 0, IntPtr.Zero); Kabuk.keybd_event(t, 0, 2, IntPtr.Zero); Kabuk.keybd_event(0x5B, 0, 2, IntPtr.Zero); }

    static IntPtr Cubuk { get { return Kabuk.FindWindow("Shell_TrayWnd", null); } }

    void CubukGoster() { cubukAcik = true; cubukAn = DateTime.Now; var c = Cubuk; Kabuk.ShowWindow(c, 8); Kabuk.SetForegroundWindow(c); }

    void Saklan()
    {
        if (!IsVisible) { on.Gizle(); return; } Buyut(); Win.P p; if (!Win.GetCursorPos(out p)) return; double s = Win.Olcek, x = p.X / s, y = p.Y / s, orta = Left + ActualWidth / 2; var e = Win.Ekran; Bekle(x, y); if (panel != null && panel.DisariTiklandi(x, y, new Rect(orta - govde.ActualWidth / 2, Ust, govde.ActualWidth, govde.ActualHeight + 8))) PanelKapat();
        bool kenar = p.Y >= e.Bottom - 2 && p.Y < e.Bottom && Math.Abs(x - orta) < govde.ActualWidth / 2 + 200 && Win.GetAsyncKeyState(1) >= 0; kenarda = kenar ? kenarda + 1 : 0;
        bool uzerinde = !sakli && (kenar || (Math.Abs(x - orta) < govde.ActualWidth / 2 + 20 && y > Top - 20)); uzakta = uzerinde || menu != null || panel != null || (on.Kimin != null && on.Icinde(x, y)) ? 0 : uzakta + 1;
        bool sakla = cubukAcik || (ustunde && (sakli ? kenarda < 3 : uzakta >= 14)); if (sakla == sakli) return;
        sakli = sakla; double h = sakla ? ActualHeight + 12 : 0; if (!sakla) { Topmost = false; Topmost = true; uzakta = 0; }
        inis.Git(h);
    }

    public AltPanel PanelYap(string ad)
    {
        var z = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) }; var ic = ad == "ses" ? Paneller.Ses(z) : Paneller.Arka(PanelKapat, CubukGoster, delegate { Tus(0x41); }); var b = ad == "ses" ? sesBut : arkaBut;
        var p = new AltPanel(ad, ad == "ses" ? "Ses" : "Bağlantılar ve arka plan", ic, () => Ortasi(b), () => Ust - 8); z.Start(); p.Closed += delegate { z.Stop(); if (panel == p) panel = null; }; return p;
    }

    void PanelKapat() { if (panel != null) { var p = panel; panel = null; p.Kapan(); } }
    void PanelAc(string ad) { bool ayni = panel != null && panel.Ad == ad; PanelKapat(); MenuKapat(); on.Gizle(); if (ayni) return; panel = PanelYap(ad); panel.Ac(); }

    double Ust { get { return Top + ActualHeight - govde.ActualHeight; } }
    double Ortasi(Button b) { return Left + b.TranslatePoint(new Point(b.ActualWidth / 2, 0), this).X; }
    void OnGoster(Button b) { var u = dugmeler[b]; on.Goster(b, u.Ad, u.P, Ortasi(b), Ust - 8); }

    // Simgenin üstünde yarım saniyeden az bekleyince önizleme çıkar; biri açıkken diğerine geçmek beklemez.
    void Bekle(double x, double y)
    {
        Button b = null; if (!sakli && menu == null && panel == null && y > Ust && y < Ust + govde.ActualHeight) foreach (var q in dugmeler.Keys) if (Math.Abs(x - Ortasi(q)) < q.ActualWidth / 2) { b = q; break; }
        if (b != ustBut) { ustBut = b; ustSure = 0; }
        if (b != null) { onUzak = 0; if (++ustSure == (on.Kimin != null ? 3 : 16) && on.Kimin != b) OnGoster(b); return; }
        if (on.Kimin != null) { onUzak = on.Icinde(x, y) ? 0 : onUzak + 1; if (onUzak > 9) on.Gizle(); }
    }

    // İlk açılışta görev çubuğuna sabitlenmiş uygulamalarla başlar.
    static List<string> CubuktanAl()
    {
        var l = new List<string>();
        try
        {
            dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); var k = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
            if (Directory.Exists(k)) foreach (var f in Directory.GetFiles(k, "*.lnk")) { string t = s.CreateShortcut(f).TargetPath; if (string.IsNullOrEmpty(t) && Path.GetFileName(f) == "File Explorer.lnk") t = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"); if (!string.IsNullOrEmpty(t) && File.Exists(t) && !l.Contains(t, StringComparer.OrdinalIgnoreCase)) l.Add(t); }
        }
        catch (Exception) { }
        return l;
    }

    IntPtr Mesaj(IntPtr w, int m, IntPtr a, IntPtr b, ref bool t)
    {
        if (!gelistirme && m == yeniCubuk) CubukGizle();
        return IntPtr.Zero;
    }

    Kabuk.Cubuk C() { return new Kabuk.Cubuk { Boy = Marshal.SizeOf(typeof(Kabuk.Cubuk)), H = h }; }

    void CubukGizle()
    {
        var c = C(); int durum = (int)Kabuk.SHAppBarMessage(4, ref c); if (Ayar.Al("cubukEski", "") == "") Ayar.Koy("cubukEski", durum.ToString());
        // Otomatik gizleme çubuğun ayırdığı yeri bırakır, pencereyi gizlemek de kenarda çıkmasını önler.
        c = C(); c.L = (IntPtr)(durum | 1); Kabuk.SHAppBarMessage(10, ref c); Kabuk.ShowWindow(Cubuk, 0);
    }

    public void YenidenYerles() { Ortala(); }

    public void Kapat()
    {
        izle.Stop(); hizli.Stop(); MenuKapat(); if (panel != null) panel.Close(); on.Close(); Kabuk.ShowWindow(Cubuk, 8);
        var eski = Ayar.Al("cubukEski", ""); if (eski != "") { var c = C(); c.L = (IntPtr)int.Parse(eski); Kabuk.SHAppBarMessage(10, ref c); Ayar.Koy("cubukEski", ""); }
        Close();
    }

    void Ortala() { if (gelistirme) return; var e = Win.Ekran; double s = Win.Olcek; Left = e.Left / s + (e.Width / s - ActualWidth) / 2; Top = e.Bottom / s - ActualHeight - 6; }

    Button Dugme(object ic, string ad, Action a)
    {
        var b = Tema.IkonDugme("", ad, 10, a); b.Content = ic; b.Width = 48; b.Height = 48; b.Padding = new Thickness(0); b.Focusable = false; b.ToolTip = ad; return b;
    }

    public static BitmapSource SimgeAl(string y) { try { return Kucult(Kabuk.Simge(y, 256)); } catch (Exception) { return null; } }

    public static string Isim(string k)
    {
        if (k.StartsWith("shell:")) return null; if (k.EndsWith("PhoneExperienceHost.exe", StringComparison.OrdinalIgnoreCase)) return "Telefon Bağlantısı"; try { var v = System.Diagnostics.FileVersionInfo.GetVersionInfo(k).FileDescription; return string.IsNullOrWhiteSpace(v) ? Path.GetFileNameWithoutExtension(k) : v; } catch (IOException) { return Path.GetFileNameWithoutExtension(k); }
    }

    void Yenile()
    {
        saat.Text = DateTime.Now.ToString("HH:mm"); tarih.Text = DateTime.Now.ToString("d MMMM dddd", new System.Globalization.CultureInfo("tr-TR")); bool tam = !gelistirme && (Win.TamEkranVar() || Secim.Acik); if (IsLoaded) Visibility = tam ? Visibility.Hidden : Visibility.Visible;
        var f = Win.GetForegroundWindow(); if (f != h && f != IntPtr.Zero) onceki = f;
        if (menu != null) { Win.P p; Win.GetCursorPos(out p); double s = Win.Olcek; var r = new Rect(menu.Left, menu.Top, menu.ActualWidth, Top + ActualHeight - menu.Top); r.Inflate(20, 20); menuUzak = r.Contains(p.X / s, p.Y / s) ? 0 : menuUzak + 1; if (menuUzak >= 2) MenuKapat(); }
        son = Kabuk.Pencereler();
        if (!gelistirme)
        {
            var ada = new Rect((Left + (ActualWidth - govde.ActualWidth) / 2) * Win.Olcek, (Top + ActualHeight - govde.ActualHeight) * Win.Olcek, govde.ActualWidth * Win.Olcek, govde.ActualHeight * Win.Olcek);
            ustunde = son.Any(x => { Win.R r; return !Kabuk.IsIconic(x.H) && Win.GetWindowRect(x.H, out r) && r.Rt > r.L && r.B > r.T && ada.IntersectsWith(new Rect(r.L, r.T, r.Rt - r.L, r.B - r.T)); });
            var c = Cubuk; if (cubukAcik && f != c && (DateTime.Now - cubukAn).TotalSeconds > 2) { Win.P p; Win.GetCursorPos(out p); if (p.Y < Win.Ekran.Bottom - 70 * Win.Olcek) cubukAcik = false; }
            if (!cubukAcik && Kabuk.IsWindowVisible(c)) Kabuk.ShowWindow(c, 0);
        }
        var l = sabit.Select(x => new Uyg { Anahtar = x, Sabit = true }).ToList();
        foreach (var p in son.OrderBy(x => x.H.ToInt64())) { var u = l.FirstOrDefault(x => string.Equals(x.Anahtar, p.Anahtar, StringComparison.OrdinalIgnoreCase)); if (u == null) l.Add(u = new Uyg { Anahtar = p.Anahtar }); u.P.Add(p); }
        var yeni = string.Join("|", l.Select(x => x.Anahtar + ":" + x.P.Count + ":" + x.Sabit)); if (yeni != imza) { imza = yeni; ustBut = null; on.Gizle(); Kur(l); } else { foreach (var b in dugmeler) { var a = b.Value; var c = l.FirstOrDefault(x => x.Anahtar == a.Anahtar); if (c != null) a.P = c.P; } Genislet(); }
        foreach (var u in l) { Border c; if (cizgiler.TryGetValue(u.Anahtar, out c)) { bool on = u.P.Any(x => x.H == onceki && !Kabuk.IsIconic(x.H)); double ce = u.P.Count == 0 ? 0 : on ? 18 : 6; if (!(c.Tag is double) || (double)c.Tag != ce) { c.Tag = ce; c.BeginAnimation(WidthProperty, new System.Windows.Media.Animation.DoubleAnimation(double.IsNaN(c.Width) ? 0 : c.Width, ce, TimeSpan.FromMilliseconds(220)) { EasingFunction = new System.Windows.Media.Animation.CubicEase() }); } c.Background = on ? Tema.Vurgu : Tema.Soluk; } }
    }

    const double Simge = 32;

    // Büyük simgeden ekrana birebir oturan, büyüyünce de net kalan boyuta indirir.
    static BitmapSource Kucult(BitmapSource b)
    {
        if (b == null) return null; int n = (int)Math.Round(Simge * Win.Olcek) * 2; var d = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(d, BitmapScalingMode.HighQuality);
        using (var c = d.RenderOpen()) c.DrawImage(b, new Rect(0, 0, n, n)); var r = new RenderTargetBitmap(n, n, 96, 96, PixelFormats.Pbgra32); r.Render(d); r.Freeze(); return r;
    }

    // Simgeler imlece yaklaştıkça büyür.
    void Buyut()
    {
        Win.P p; if (!Win.GetCursorPos(out p)) return; double x = p.X / Win.Olcek - Left, y = p.Y / Win.Olcek; bool ic = !sakli && y > Top && Math.Abs(x - ActualWidth / 2) < govde.ActualWidth / 2 + 10;
        foreach (var o in olcekler) { double m = o.Key.TranslatePoint(new Point(o.Key.ActualWidth / 2, 0), this).X, d = (x - m) / 44, h = ic ? 1 + 0.2 * Math.Exp(-d * d) : 1; if (Math.Abs(o.Value.Hedef - h) > 0.004) o.Value.Git(h); }
    }

    void Kur(List<Uyg> l)
    {
        var eskiler = new HashSet<string>(cizgiler.Keys); sira.Children.Clear(); cizgiler.Clear(); olcekler.Clear(); dugmeler.Clear(); double en = Math.Max(30, Math.Min(48, (SystemParameters.PrimaryScreenWidth - 260) / Math.Max(1, l.Count)));
        foreach (var x in l)
        {
            var u = x; u.Ad = Isim(u.Anahtar) ?? (u.P.Count > 0 ? u.P[0].Ad : "Uygulama"); BitmapSource r; if (!simgeler.TryGetValue(u.Anahtar, out r)) simgeler[u.Anahtar] = r = Kucult(Kabuk.Simge(u.Anahtar, 256));
            var g = new Grid { Width = en, Height = 48 }; FrameworkElement si; g.Children.Add(si = r != null ? (FrameworkElement)new Image { Source = r, Width = Simge, Height = Simge, SnapsToDevicePixels = true } : Tema.Ikon("\uECAA", 22)); var c = new Border { Height = 3, CornerRadius = new CornerRadius(1.5), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 2) }; g.Children.Add(c); cizgiler[u.Anahtar] = c; var ol = new ScaleTransform(1, 1); si.RenderTransform = ol; si.RenderTransformOrigin = new Point(0.5, 0.62); RenderOptions.SetBitmapScalingMode(si, BitmapScalingMode.HighQuality); var ya = new Yay(1, 0.26, 0.8, 0.002, q => { q = Math.Max(0, q); ol.ScaleX = ol.ScaleY = q; }); if (IsLoaded && !eskiler.Contains(u.Anahtar)) { ya.Zorla(0.2); ya.Git(1); }
            var b = Dugme(g, u.Ad, delegate { }); b.Width = en; b.Click += delegate { Tikla(u, b); }; b.MouseRightButtonUp += delegate { MenuAc(u, b); }; b.MouseUp += (o, e) => { if (e.ChangedButton == MouseButton.Middle) Calistir(u); }; b.ToolTip = null; dugmeler[b] = u; olcekler[b] = ya; sira.Children.Add(b);
        }
        Genislet();
    }

    void Genislet()
    {
        var ick = (FrameworkElement)govde.Child; ick.InvalidateMeasure(); ick.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); double yeniEn = ick.DesiredSize.Width + 14; if (Math.Abs(genis.Hedef - yeniEn) < 0.5) return; if (IsLoaded) genis.Git(yeniEn); else genis.Zorla(yeniEn);
    }

    void Tikla(Uyg u, Button b)
    {
        MenuKapat(); var ot = Win.GetForegroundWindow(); if (ot != h && ot != IntPtr.Zero) onceki = ot; if (u.P.Count > 1) { OnGoster(b); return; } on.Gizle(); ustSure = 100;
        if (u.P.Count == 0) Calistir(u); else if (u.P[0].H == onceki && !Kabuk.IsIconic(onceki)) Kabuk.Kucult(onceki); else Kabuk.OneAl(u.P[0].H);
    }

    static void Calistir(Uyg u)
    {
        try { if (u.Anahtar.StartsWith("shell:")) System.Diagnostics.Process.Start("explorer.exe", u.Anahtar); else System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(u.Anahtar) { WorkingDirectory = Path.GetDirectoryName(u.Anahtar) }); } catch (Exception e) { Bildirim.Goster(u.Ad + " açılamadı: " + e.Message); }
    }

    public string OnDene() { var b = dugmeler.FirstOrDefault(x => x.Value.P.Count > 0).Key; if (b == null) return "acik pencere yok"; OnGoster(b); var r = on.Sayi + " / " + dugmeler[b].P.Count + " canli, boyut " + (int)on.ActualWidth + "x" + (int)on.ActualHeight; on.Gizle(); return r; }
    public void Oynat(bool s) { Left = 300; Top = 300; inis.Git(s ? ActualHeight + 12 : 0); foreach (var o in olcekler.Values) o.Git(s ? 1.34 : 1); }

    void MenuKapat() { if (menu != null) { var m = menu; menu = null; m.Close(); } }

    void MenuAc(Uyg u, Button b)
    {
        MenuKapat(); PanelKapat(); on.Gizle(); menuUzak = 0; var p = new StackPanel { Width = 270 };
        Action<string, string, Action> ekle = (kod, ad, a) => { var i = new DockPanel { Width = 246 }; var s = Tema.Ikon(kod, 13); s.Width = 24; DockPanel.SetDock(s, Dock.Left); i.Children.Add(s); var t = Tema.Yaz(ad, 13, Tema.Yazi); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; i.Children.Add(t); var d = Tema.Dugme("", delegate { MenuKapat(); a(); }); d.Content = i; d.Background = Brushes.Transparent; d.Padding = new Thickness(8, 8, 8, 8); d.Focusable = false; System.Windows.Automation.AutomationProperties.SetName(d, ad); p.Children.Add(d); };
        foreach (var x in u.P.Take(12)) { var w = x; ekle("\uE737", w.Ad, delegate { Kabuk.OneAl(w.H); }); }
        if (u.P.Count > 0) p.Children.Add(new Border { Height = 1, Background = Tema.Cizgi, Margin = new Thickness(8, 5, 8, 5) });
        ekle("\uE710", u.P.Count > 0 ? "Yeni pencere" : "Aç", delegate { Calistir(u); });
        ekle(u.Sabit ? "\uE77A" : "\uE718", u.Sabit ? "Sabitlemeyi kaldır" : "Adaya sabitle", delegate { if (u.Sabit) sabit.Remove(u.Anahtar); else sabit.Add(u.Anahtar); Ayar.Koy("sabit", string.Join("|", sabit)); Yenile(); });
        if (u.P.Count > 0) ekle("\uE711", u.P.Count > 1 ? "Bütün pencereleri kapat" : "Kapat", delegate { foreach (var x in u.P) Kabuk.PostMessage(x.H, 0x10, IntPtr.Zero, IntPtr.Zero); });
        menu = new Window { Title = "Alt ada menüsü", WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, ShowActivated = false, Topmost = true, SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.Manual, Left = -9000, FontFamily = Tema.Metin, Content = new Border { Background = Tema.Zemin, BorderBrush = Tema.Cizgi, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(6), Child = p } };
        var m = menu; m.SourceInitialized += delegate { var y = new WindowInteropHelper(m).Handle; Win.SetWindowLong(y, -20, Win.GetWindowLong(y, -20) | 0x08000000 | 0x80); };
        m.SizeChanged += delegate { m.Left = Math.Max(8, Math.Min(SystemParameters.PrimaryScreenWidth - m.ActualWidth - 8, Left + b.TranslatePoint(new Point(b.ActualWidth / 2, 0), this).X - m.ActualWidth / 2)); m.Top = Top + ActualHeight - govde.ActualHeight - m.ActualHeight - 8; }; var mk = new TranslateTransform(); ((UIElement)m.Content).RenderTransform = mk; var my = new Yay(14, 0.24, 0.9, 0.1, q => { mk.Y = q; ((UIElement)m.Content).Opacity = Math.Max(0, Math.Min(1, 1 - q / 14)); }); my.Zorla(14); m.Show(); my.Git(0);
    }
}
