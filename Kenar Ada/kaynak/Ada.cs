// Kenar Ada: imleç ekranın sağ kenarına gelince açılan araç çubuğu.
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using D = System.Drawing;
using F = System.Windows.Forms;
using Ocr = Windows.Media.Ocr;
using Img = Windows.Graphics.Imaging;

[assembly: System.Reflection.AssemblyTitle("Kenar Ada")]
[assembly: System.Reflection.AssemblyProduct("Kenar Ada")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

static class Win
{
    [StructLayout(LayoutKind.Sequential)] public struct P { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct R { public int L, T, Rt, B; }
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out P p);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr h);
    [DllImport("user32.dll")] public static extern bool AddClipboardFormatListener(IntPtr h);

    public static D.Rectangle Ekran = F.Screen.PrimaryScreen.Bounds;
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(P p);
    public static IntPtr Noktada(int x, int y) { return WindowFromPoint(new P { X = x, Y = y }); }
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f); public static IntPtr Kok(IntPtr h) { return GetAncestor(h, 3); } // açılır liste gibi alt pencerelerin sahibi
    static readonly uint kendi = (uint)System.Diagnostics.Process.GetCurrentProcess().Id; public static bool Bizim(IntPtr h) { uint p; GetWindowThreadProcessId(h, out p); return p == kendi; }
    static double olcek;
    public static double Olcek
    {
        get
        {
            if (olcek == 0) using (var g = D.Graphics.FromHwnd(IntPtr.Zero)) olcek = g.DpiX / 96.0;
            return olcek;
        }
    }

    public static bool TamEkranVar()
    {
        var h = GetForegroundWindow(); R r;
        if (h == IntPtr.Zero || !GetWindowRect(h, out r)) return false;
        var s = new StringBuilder(64); GetClassName(h, s, 64);
        var c = s.ToString();
        if (c == "Progman" || c == "WorkerW" || c.StartsWith("Shell_")) return false;
        // Başlığı olan büyütülmüş pencere ekranı kaplasa da tam ekran sayılmaz.
        if (IsZoomed(h) && (GetWindowLong(h, -16) & 0xC00000) == 0xC00000) return false;
        var e = Ekran;
        // Büyütülmüş pencere görev çubuğunu kapatmaz, tam ekran oyun ve video kapatır.
        return r.L <= e.Left && r.T <= e.Top && r.Rt >= e.Right && r.B >= e.Bottom;
    }

    public static BitmapSource Kaynak(D.Bitmap b)
    {
        var h = b.GetHbitmap();
        try
        {
            var s = Imaging.CreateBitmapSourceFromHBitmap(h, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            s.Freeze(); return s;
        }
        finally { DeleteObject(h); }
    }

    public static D.Bitmap Yakala(D.Rectangle r)
    {
        var b = new D.Bitmap(r.Width, r.Height, D.Imaging.PixelFormat.Format32bppRgb);
        using (var g = D.Graphics.FromImage(b)) g.CopyFromScreen(r.Location, D.Point.Empty, r.Size);
        return b;
    }

    public static bool Pano(object veri)
    {
        // Pano başka bir programda açıksa birkaç kez dener.
        try { F.Clipboard.SetDataObject(veri, true, 8, 60); return true; }
        catch (ExternalException) { return false; }
    }
}

static class Yazici
{
    static Task<Ocr.OcrResult> Bekle(Windows.Foundation.IAsyncOperation<Ocr.OcrResult> o)
    {
        var t = new TaskCompletionSource<Ocr.OcrResult>();
        o.Completed = (i, d) => { try { t.TrySetResult(i.GetResults()); } catch (Exception e) { t.TrySetException(e); } };
        return t.Task;
    }

    static async Task<Ocr.OcrResult> Oku(D.Bitmap b, string dil)
    {
        var m = Ocr.OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language(dil)) ?? Ocr.OcrEngine.TryCreateFromUserProfileLanguages();
        if (m == null) throw new InvalidOperationException("Windows'ta yazı okuma dili kurulu değil.");
        // Küçük yazılar büyütülünce daha doğru okunuyor.
        double k = Math.Min(b.Width < 1100 && b.Height < 700 ? 3.0 : 2.0, Ocr.OcrEngine.MaxImageDimension / (double)Math.Max(b.Width, b.Height));
        int w = Math.Max(40, (int)(b.Width * k)), h = Math.Max(40, (int)(b.Height * k));
        using (var y = new D.Bitmap(w, h, D.Imaging.PixelFormat.Format32bppArgb))
        {
            using (var g = D.Graphics.FromImage(y))
            {
                g.Clear(b.GetPixel(0, 0));
                g.InterpolationMode = D.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(b, 0, 0, (int)(b.Width * k), (int)(b.Height * k));
            }
            var d = y.LockBits(new D.Rectangle(0, 0, w, h), D.Imaging.ImageLockMode.ReadOnly, D.Imaging.PixelFormat.Format32bppArgb);
            var p = new byte[w * h * 4];
            Marshal.Copy(d.Scan0, p, 0, p.Length);
            y.UnlockBits(d);
            using (var s = Img.SoftwareBitmap.CreateCopyFromBuffer(Windows.Security.Cryptography.CryptographicBuffer.CreateFromByteArray(p), Img.BitmapPixelFormat.Bgra8, w, h, Img.BitmapAlphaMode.Premultiplied))
                return await Bekle(m.RecognizeAsync(s));
        }
    }

    class Satir_ { public string T; public double L, R, U, A, Ilk; public double Boy { get { return A - U; } } public double En { get { return R - L; } } }

    // birlestir: alt satıra taşan cümleleri tek satır yapar, liste ve menüleri ayrı bırakır.
    static string Metin(Ocr.OcrResult r, bool birlestir)
    {
        var s = r.Lines.Select(l => new Satir_ { T = l.Text.Trim(), L = l.Words.Min(w => w.BoundingRect.Left), R = l.Words.Max(w => w.BoundingRect.Right), U = l.Words.Min(w => w.BoundingRect.Top), A = l.Words.Max(w => w.BoundingRect.Bottom), Ilk = l.Words[0].BoundingRect.Width }).Where(x => x.T.Length > 0).ToList();
        if (s.Count == 0) return "";
        // Önce sayfadaki bloklar bulunur: üst üste duran, yazı boyu benzeyen satırlar aynı bloktur. Yan yana sütunlar karışmaz.
        var bloklar = new List<List<Satir_>>();
        foreach (var x in s.OrderBy(x => x.U))
        {
            List<Satir_> en = null; double iyi = double.MaxValue;
            foreach (var b in bloklar)
            {
                var o = b[b.Count - 1]; double boy = Math.Max(o.Boy, x.Boy), ara = x.U - o.A, ortak = Math.Min(o.R, x.R) - Math.Max(o.L, x.L);
                if (Math.Min(o.Boy, x.Boy) / boy > 0.55 && ara > -boy * 0.5 && ara < boy * 1.25 && ortak > Math.Min(o.En, x.En) * 0.4 && x.U > o.U + boy * 0.4 && ara < iyi) { iyi = ara; en = b; }
            }
            if (en != null) en.Add(x); else bloklar.Add(new List<Satir_> { x });
        }
        var c = new StringBuilder();
        foreach (var b in bloklar)
        {
            if (c.Length > 0) c.Append("\n\n"); double en = b.Max(x => x.En), araOrta = b.Count > 1 ? b.Skip(1).Select((x, i) => x.U - b[i].U).OrderBy(x => x).ElementAt((b.Count - 1) / 2) : 0; c.Append(b[0].T);
            for (int i = 1; i < b.Count; i++)
            {
                var o = b[i - 1]; var x = b[i]; string ek = "\n";
                if (birlestir)
                {
                    char son = o.T[o.T.Length - 1], bas = x.T[0]; bool madde = System.Text.RegularExpressions.Regex.IsMatch(x.T, @"^([-•*–—▪●○·►]|\(?\d{1,2}[.)]|[a-zA-Z][.)])\s"), cumleSonu = ".!?:…".IndexOf(son) >= 0 || (son == (char)34 || son == (char)0x201D) && o.T.Length > 1 && ".!?".IndexOf(o.T[o.T.Length - 2]) >= 0, bosluk = araOrta > 0 && x.U - o.U > araOrta * 1.45;
                    // Alttaki ilk kelime üst satıra sığmıyorsa satır kendiliğinden kırılmıştır, yani cümle sürüyordur.
                    bool sigmaz = o.En + x.Ilk + o.Boy * 0.35 > en * 0.93;
                    if (son == (char)0x2010 || son == (char)45 && o.T.Length > 2 && char.IsLetter(o.T[o.T.Length - 2]) && char.IsLower(bas)) { c.Length--; ek = ""; }
                    else if (!madde && !bosluk && (char.IsLower(bas) || ",;(&".IndexOf(son) >= 0 || (sigmaz && b.Count > 1 && (o.En > o.Boy * 9 || cumleSonu)))) ek = " ";
                }
                c.Append(ek).Append(x.T);
            }
        }
        return c.ToString().Trim();
    }

    public static Task<string> IkinciDene(string m) { return Dene(m, false); }
    public static async Task<string> CeviriIcin(D.Bitmap b) { return Metin(await Oku(b, "en-US"), true); }

    public static async Task<string> KopyaIcin(D.Bitmap b)
    {
        // Türkçe okuyucu İngilizcede "i" yerine "ı" yazabiliyor; Türkçe harf yoksa İngilizce okuyucuya geç.
        var tr = Metin(await Oku(b, "tr"), false);
        return tr.IndexOfAny("ğşçöüĞŞÇÖÜ".ToCharArray()) >= 0 ? tr : Metin(await Oku(b, "en-US"), false);
    }

    public static async Task<string> Cevir(string metin)
    {
        if (metin.Length > 4500) metin = metin.Substring(0, 4500);
        // İlk adres yanıt vermezse Google'ın ikinci adresi denenir.
        for (int d = 0; ; d++)
        {
            try { return await Dene(metin, d % 2 == 0); } catch (Exception) { if (d >= 3) throw new WebException("Çeviri alınamadı"); }
            await Task.Delay(350 * (d + 1));
        }
    }

    static async Task<string> Dene(string metin, bool ilk)
    {
        using (var w = new WebClient { Encoding = Encoding.UTF8 })
        {
            w.Headers[HttpRequestHeader.UserAgent] = "Mozilla/5.0"; var v = new NameValueCollection { { "client", ilk ? "gtx" : "at" }, { "sl", "auto" }, { "tl", "tr" }, { "q", metin } }; v.Add("dt", "t");
            var is_ = w.UploadValuesTaskAsync(ilk ? "https://translate.googleapis.com/translate_a/single" : "https://translate.google.com/translate_a/single", v); if (await Task.WhenAny(is_, Task.Delay(7000)) != is_) { w.CancelAsync(); throw new WebException("Zaman aşımı"); }
            var j = (object[])new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(Encoding.UTF8.GetString(await is_)); string s;
            s = string.Concat(((object[])j[0]).Select(x => ((object[])x)[0] as string));
            if (string.IsNullOrWhiteSpace(s)) throw new WebException("Boş yanıt"); return s.Trim();
        }
    }
}

// Ekranı dondurup üstünde kare çizdirir ya da renk seçtirir.
class Secim : Window
{
    readonly D.Bitmap kare; readonly D.Rectangle v = F.SystemInformation.VirtualScreen; readonly double s = Win.Olcek;
    readonly bool renk; readonly Canvas c = new Canvas(); readonly System.Windows.Shapes.Path golge; readonly System.Windows.Shapes.Rectangle cerceve;
    readonly Border etiket; readonly TextBlock yazi; readonly Image buyutec; readonly BitmapSource kaynak;
    Point bas; bool cizim;
    public Action<D.Bitmap, D.Rectangle> Alan; public Action<D.Color> Renk;
    public static bool Acik;

    public Secim(bool renk, string ipucu)
    {
        this.renk = renk; Acik = true;
        kare = Win.Yakala(v); kaynak = Win.Kaynak(kare);
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual; Cursor = Cursors.Cross; Background = Brushes.Black; Title = "Kenar Ada seçim";
        Left = v.X / s; Top = v.Y / s; Width = v.Width / s; Height = v.Height / s;
        var g = new Grid();
        g.Children.Add(new Image { Source = kaynak, Stretch = Stretch.Fill });
        golge = new System.Windows.Shapes.Path { Fill = Tema.B(renk ? "#00000000" : "#73000000"), Data = new RectangleGeometry(new Rect(0, 0, Width, Height)) };
        cerceve = new System.Windows.Shapes.Rectangle { Stroke = Tema.Vurgu, StrokeThickness = 2, Visibility = Visibility.Hidden };
        yazi = Tema.Yaz(ipucu, 13, Tema.Yazi);
        buyutec = new Image { Width = 135, Height = 135, Visibility = renk ? Visibility.Visible : Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 6) };
        RenderOptions.SetBitmapScalingMode(buyutec, BitmapScalingMode.NearestNeighbor);
        var y = new StackPanel(); y.Children.Add(buyutec); y.Children.Add(yazi);
        etiket = new Border { Background = Tema.Zemin, CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 6, 10, 6), Child = y };
        c.Children.Add(golge); c.Children.Add(cerceve); c.Children.Add(etiket); g.Children.Add(c); Content = g;
        Loaded += delegate { Activate(); Focus(); Yerlestir(Mouse.GetPosition(c)); };
        KeyDown += (o, e) => { if (e.Key == Key.Escape) Close(); };
        MouseRightButtonDown += delegate { Close(); };
        MouseLeftButtonDown += Basildi; MouseMove += Oynadi; MouseLeftButtonUp += Birakildi;
        Closed += delegate { Acik = false; kare.Dispose(); };
    }

    D.Point Piksel(Point p)
    {
        return new D.Point(Math.Max(0, Math.Min(kare.Width - 1, (int)(p.X * s))), Math.Max(0, Math.Min(kare.Height - 1, (int)(p.Y * s))));
    }

    void Yerlestir(Point p)
    {
        etiket.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double w = etiket.DesiredSize.Width, h = etiket.DesiredSize.Height;
        Canvas.SetLeft(etiket, p.X + 18 + w > Width ? p.X - 18 - w : p.X + 18);
        Canvas.SetTop(etiket, p.Y + 18 + h > Height ? p.Y - 18 - h : p.Y + 18);
        if (!renk) return;
        var q = Piksel(p); const int n = 15;
        int x = Math.Max(0, Math.Min(kare.Width - n, q.X - n / 2)), y = Math.Max(0, Math.Min(kare.Height - n, q.Y - n / 2));
        buyutec.Source = new CroppedBitmap(kaynak, new Int32Rect(x, y, n, n));
        var k = kare.GetPixel(q.X, q.Y);
        yazi.Text = string.Format("#{0:X2}{1:X2}{2:X2}  tıkla, kopyalansın", k.R, k.G, k.B);
    }

    void Basildi(object o, MouseButtonEventArgs e)
    {
        bas = e.GetPosition(c);
        if (renk) { var q = Piksel(bas); var k = kare.GetPixel(q.X, q.Y); Close(); Renk(k); return; }
        cizim = true; CaptureMouse(); cerceve.Visibility = Visibility.Visible;
    }

    void Oynadi(object o, MouseEventArgs e)
    {
        var p = e.GetPosition(c);
        if (cizim)
        {
            var r = new Rect(bas, p);
            Canvas.SetLeft(cerceve, r.X); Canvas.SetTop(cerceve, r.Y); cerceve.Width = r.Width; cerceve.Height = r.Height;
            golge.Data = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(0, 0, Width, Height)), new RectangleGeometry(r));
            yazi.Text = (int)(r.Width * s) + " × " + (int)(r.Height * s);
        }
        Yerlestir(p);
    }

    void Birakildi(object o, MouseButtonEventArgs e)
    {
        if (!cizim) return;
        cizim = false; ReleaseMouseCapture();
        var a = Piksel(bas); var b = Piksel(e.GetPosition(c));
        var r = D.Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X) + 1, Math.Max(a.Y, b.Y) + 1);
        if (r.Width < 6 || r.Height < 6) { cerceve.Visibility = Visibility.Hidden; yazi.Text = "Basılı tutup sürükleyerek kare çiz"; Yerlestir(e.GetPosition(c)); return; }
        var parca = kare.Clone(r, D.Imaging.PixelFormat.Format32bppRgb);
        r.Offset(v.Location); Close(); Alan(parca, r);
    }
}

// Not, zamanlayıcı, ayarlar ve çeviri sonucu için küçük kart.
class Kart : Window
{
    protected readonly StackPanel Ic = new StackPanel(); protected readonly StackPanel Sag = new StackPanel { Orientation = Orientation.Horizontal };
    protected readonly TextBlock Baslik;

    public Kart(string baslik, double en)
    {
        Title = baslik; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false; Topmost = true; SizeToContent = SizeToContent.Height; Width = en; FontFamily = Tema.Metin;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Baslik = Tema.Yaz(baslik, 14, Tema.Yazi); Baslik.FontWeight = FontWeights.SemiBold;
        var ust = new DockPanel { Margin = new Thickness(0, 0, 0, 8), Background = Brushes.Transparent, Cursor = Cursors.SizeAll };
        var kapat = Tema.IkonDugme("\uE711", "Kapat", 11, Close);
        DockPanel.SetDock(kapat, Dock.Right); DockPanel.SetDock(Sag, Dock.Right);
        ust.Children.Add(kapat); ust.Children.Add(Sag); ust.Children.Add(Baslik);
        ust.MouseLeftButtonDown += delegate { DragMove(); };
        var d = new StackPanel(); d.Children.Add(ust); d.Children.Add(Ic);
        Content = new Border { Background = Tema.Zemin, BorderBrush = Tema.Cizgi, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(16, 10, 12, 16), Child = d };
        KeyDown += (o, e) => { if (e.Key == Key.Escape) Close(); };
        SizeChanged += delegate { Sigdir(); };
    }

    protected void Sigdir()
    {
        var a = SystemParameters.WorkArea;
        if (Left + ActualWidth > a.Right - 8) Left = a.Right - 8 - ActualWidth;
        if (Top + ActualHeight > a.Bottom - 8) Top = a.Bottom - 8 - ActualHeight;
        if (Left < a.Left + 8) Left = a.Left + 8;
        if (Top < a.Top + 8) Top = a.Top + 8;
    }
}

class CeviriKarti : Kart
{
    readonly TextBox kutu; readonly Button asil, kopya; string kaynak, ceviri; bool asilGorunur;

    public CeviriKarti(D.Rectangle r) : base("Türkçesi", Math.Max(360, Math.Min(680, r.Width / Win.Olcek)))
    {
        Left = r.X / Win.Olcek; Top = r.Y / Win.Olcek;
        kutu = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, BorderThickness = new Thickness(0), Background = Brushes.Transparent, Padding = new Thickness(0), FontSize = 16, MaxHeight = SystemParameters.WorkArea.Height * 0.6, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Text = "Yazı okunuyor…" };
        Ic.Children.Add(kutu);
        asil = Tema.Dugme("Aslını göster", Degistir);
        kopya = Tema.Dugme("Kopyala", delegate { if (Win.Pano(kutu.Text)) kopya.Content = "Kopyalandı"; });
        asil.Margin = kopya.Margin = new Thickness(0, 0, 6, 0); asil.Visibility = kopya.Visibility = Visibility.Collapsed;
        Sag.Children.Add(asil); Sag.Children.Add(kopya);
    }

    void Degistir()
    {
        asilGorunur = !asilGorunur; kutu.Text = asilGorunur ? kaynak : ceviri;
        Baslik.Text = asilGorunur ? "Aslı" : "Türkçesi"; asil.Content = asilGorunur ? "Çeviriyi göster" : "Aslını göster"; kopya.Content = "Kopyala";
    }

    public async Task Calistir(D.Bitmap b)
    {
        try
        {
            using (b) kaynak = await Yazici.CeviriIcin(b);
            if (kaynak.Length == 0) { kutu.Text = "Bu alanda okunabilir yazı bulamadım. Yazıyı biraz daha geniş bir kareyle seçmeyi dene."; return; }
            kutu.Text = "Çevriliyor…";
            ceviri = await Yazici.Cevir(kaynak);
            kutu.Text = ceviri; asil.Visibility = Visibility.Visible;
        }
        catch (WebException) { kutu.Text = "Çeviri servisine ulaşamadım. İnternetini kontrol edip yeniden dene.\n\nOkunan yazı:\n" + kaynak; }
        catch (Exception e) { kutu.Text = "Çevrilemedi: " + e.Message; return; }
        kopya.Visibility = Visibility.Visible;
    }
}

class NotKarti : Levha
{
    public static readonly string Dosya = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Kenar Ada", "not.txt");
    readonly TextBox kutu; readonly DispatcherTimer bekle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };

    public NotKarti() : base("Hızlı not", 340)
    {
        kutu = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 240, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, BorderThickness = new Thickness(1) };
        if (File.Exists(Dosya)) kutu.Text = File.ReadAllText(Dosya, Encoding.UTF8);
        Ic.Children.Add(kutu);
        bekle.Tick += delegate { Kaydet(); };
        kutu.TextChanged += delegate { bekle.Stop(); bekle.Start(); Baslik.Text = "Hızlı not"; };
        Kapandi += delegate { if (bekle.IsEnabled) Kaydet(); };
        Loaded += delegate { kutu.CaretIndex = kutu.Text.Length; };
    }

    void Kaydet()
    {
        bekle.Stop();
        try { Directory.CreateDirectory(Path.GetDirectoryName(Dosya)); File.WriteAllText(Dosya, kutu.Text, Encoding.UTF8); Baslik.Text = "Hızlı not, kaydedildi"; }
        catch (Exception e) { Baslik.Text = "Not kaydedilemedi: " + e.Message; }
    }
}

// Kopyalananları bellekte tutar, diske yazmaz. Ada kapanınca silinir.
static class PanoGecmisi
{
    public class Oge { public string Metin; public byte[] Resim; public DateTime Saat; }
    public static readonly List<Oge> Ogeler = new List<Oge>();

    public static async void Degisti()
    {
        for (int i = 0; i < 5; i++)
        {
            await Task.Delay(60 + i * 60);
            try { Al(); return; } catch (ExternalException) { }
        }
    }

    static void Al()
    {
        var v = F.Clipboard.GetDataObject(); if (v == null) return;
        // Şifre yöneticileri kopyaladıklarını bu işaretlerle gizli tutar.
        if (v.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing") || v.GetDataPresent("Clipboard Viewer Ignore")) return;
        var izin = v.GetData("CanIncludeInClipboardHistory") as MemoryStream; if (izin != null && izin.ReadByte() == 0) return;
        Oge o = null;
        if (F.Clipboard.ContainsText()) { var m = F.Clipboard.GetText(); if (m.Trim().Length > 0 && m.Length < 500000) o = new Oge { Metin = m }; }
        else if (F.Clipboard.ContainsImage())
            using (var b = F.Clipboard.GetImage()) if (b != null) using (var s = new MemoryStream()) { b.Save(s, D.Imaging.ImageFormat.Png); o = new Oge { Resim = s.ToArray() }; }
        if (o == null) return;
        o.Saat = DateTime.Now;
        Ogeler.RemoveAll(x => o.Metin != null ? x.Metin == o.Metin : x.Resim != null && x.Resim.SequenceEqual(o.Resim));
        Ogeler.Insert(0, o); if (Ogeler.Count > 40) Ogeler.RemoveAt(40);
        foreach (var x in Ogeler.Where(x => x.Resim != null).Skip(10).ToList()) Ogeler.Remove(x);
    }
}

// Ekranda en üstte duran görüntü parçası.
class Sabit : Window
{
    public Sabit(D.Bitmap b, D.Rectangle r)
    {
        double s = Win.Olcek, w = r.Width / s, h = r.Height / s;
        Title = "Sabitlenen görüntü"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual; Left = r.X / s - 2; Top = r.Y / s - 2; Width = w + 4; Height = h + 4; Background = Tema.Vurgu; Cursor = Cursors.SizeAll;
        using (b) Content = new Image { Source = Win.Kaynak(b), Stretch = Stretch.Fill, Margin = new Thickness(2) };
        ToolTip = "Sürükle: taşı. Tekerlek: büyüt, küçült. Çift tık: kapat.";
        MouseLeftButtonDown += (o, e) => { if (e.ClickCount == 2) Close(); else DragMove(); };
        double k = 1;
        MouseWheel += (o, e) => { k = Math.Max(0.25, Math.Min(5, k * (e.Delta > 0 ? 1.1 : 1 / 1.1))); Width = w * k + 4; Height = h * k + 4; };
        KeyDown += (o, e) => { if (e.Key == Key.Escape) Close(); };
    }
}

class Bildirim : Window
{
    static Bildirim son;

    public Bildirim(string yazi, Brush renk, string dugme, Action is_, bool kalici)
    {
        if (son != null) son.Close();
        son = this;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; Topmost = true; ShowActivated = false; Title = "Kenar Ada bildirimi";
        SizeToContent = SizeToContent.WidthAndHeight; MaxWidth = 440; WindowStartupLocation = WindowStartupLocation.Manual; Left = -9999;
        var p = new StackPanel { Orientation = Orientation.Horizontal };
        if (renk != null) p.Children.Add(new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(5), Background = renk, BorderBrush = Tema.Cizgi, BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 10, 0) });
        var y = Tema.Yaz(yazi, 14, Tema.Yazi); y.MaxWidth = 270; p.Children.Add(y);
        if (dugme != null) { var b = Tema.Dugme(dugme, delegate { Close(); is_(); }); b.Margin = new Thickness(14, 0, 0, 0); p.Children.Add(b); }
        Content = new Border { Background = Tema.Zemin, BorderBrush = Tema.Cizgi, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 10, 12, 10), Child = p };
        Loaded += delegate { var a = SystemParameters.WorkArea; Left = a.Right - ActualWidth - 20; Top = a.Bottom - ActualHeight - 20; };
        Closed += delegate { if (son == this) son = null; };
        if (kalici) return;
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.5) };
        t.Tick += delegate { if (IsMouseOver) return; t.Stop(); Close(); };
        t.Start();
    }

    public static void Goster(string yazi) { new Bildirim(yazi, null, null, null, false).Show(); }
}

class Ada : Window
{
    const double Dg = 46, En = 60;
    static readonly string Klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Kenar Ada");
    const string Baslangic = @"Software\Microsoft\Windows\CurrentVersion\Run";

    readonly Border govde, tutamac, etiket; readonly TextBlock etiketYazi, sure; readonly TranslateTransform kay = new TranslateTransform(En + 12, 0);
    readonly StackPanel dugmeler = new StackPanel(); readonly DispatcherTimer izle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) }; readonly List<Yay> sirali = new List<Yay>(); Yay kayY, etY, etO; readonly TranslateTransform etK = new TranslateTransform();
    Button zamanDugme; object zamanIkon; bool acik, oyun; int icerde, disarda, tur; DateTime bitis; Cekmece cek; AletUyg.Pencere alet;

    public Ada()
    {
        Title = "Kenar Ada"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false; ShowActivated = false; Topmost = true; WindowStartupLocation = WindowStartupLocation.Manual; FontFamily = Tema.Metin;

        Ekle("\uF2B7", "Alanı Türkçeye çevir", delegate { Sec("Çevrilecek yazıyı kare içine al", CeviriYap); });
        Ekle("\uE7A8", "Ekran görüntüsü al", delegate { Sec("Görüntüsü alınacak alanı çiz", GoruntuKaydet); });
        Ekle("\uE8C8", "Ekrandaki yazıyı kopyala", delegate { Sec("Kopyalanacak yazıyı kare içine al", YaziKopyala); });
        Ekle("\uEF3C", "Renk seç", RenkSec);
        Ekle("\uE718", "Alanı ekrana sabitle", delegate { Sec("Ekranda kalacak alanı çiz", (b, r) => new Sabit(b, r).Show()); });
        dugmeler.Children.Add(new Border { Height = 1, Background = Tema.Cizgi, Margin = new Thickness(10, 5, 10, 5) });
        Ekle("\uE70B", "Hızlı not", delegate { KartAc("not", () => new NotKarti()); });
        Ekle("\uF0E3", "Pano geçmişi", delegate { KartAc("pano", PanoKarti); });
        Ekle("\uE81C", "Görüntü geçmişi", delegate { KartAc("goruntu", GoruntuKarti); });
        dugmeler.Children.Add(new Border { Height = 1, Background = Tema.Cizgi, Margin = new Thickness(10, 5, 10, 5) });
        Ekle("\uE90F", "Alet Çantası", delegate { UygulamaAc("Alet Çantası"); });
        dugmeler.Children.Add(new Border { Height = 1, Background = Tema.Cizgi, Margin = new Thickness(10, 5, 10, 5) });
        zamanDugme = Ekle("\uE916", "Zamanlayıcı", delegate { KartAc("zaman", ZamanKarti); });
        zamanIkon = zamanDugme.Content; sure = Tema.Yaz("", 12, Tema.Vurgu); sure.FontWeight = FontWeights.SemiBold;
        Ekle("\uE713", "Ayarlar", delegate { KartAc("ayar", AyarKarti); });

        govde = new Border { Width = En, Background = Tema.Zemin, BorderBrush = Tema.Cizgi, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(20), Padding = new Thickness(6, 8, 6, 8), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0), RenderTransform = kay, Child = dugmeler };
        tutamac = new Border { Width = 5, Height = 84, Background = Tema.B("#99D9DCE0"), CornerRadius = new CornerRadius(3, 0, 0, 3), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        etiketYazi = Tema.Yaz("", 13, Tema.Yazi); etiketYazi.TextWrapping = TextWrapping.NoWrap;
        etiket = new Border { Background = Tema.Zemin, BorderBrush = Tema.Cizgi, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(11, 6, 11, 7), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Child = etiketYazi, Visibility = Visibility.Hidden, IsHitTestVisible = false };
        etiket.Margin = new Thickness(0, 0, En + 18, 0); etiket.Opacity = 0; etiket.RenderTransform = etK; UseLayoutRounding = true;
        kayY = new Yay(En + 12, 0.36, 0.82, 0.1, q => { kay.X = q; tutamac.Opacity = Math.Max(0, Math.Min(1, (q - 20) / 45)); }); etY = new Yay(0, 0.2, 0.9, 0.1, q => etK.Y = q); etO = new Yay(0, 0.16, 1, 0.01, q => etiket.Opacity = Math.Max(0, Math.Min(1, q)));
        var g = new Grid(); g.Children.Add(govde); g.Children.Add(tutamac); g.Children.Add(etiket); Content = g;

        var a = SystemParameters.WorkArea;
        Width = 290; Height = 700; Left = a.Right - Width; Top = a.Top + (a.Height - Height) / 2;
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += delegate
        {
            Dispatcher.BeginInvoke(new Action(() => { Win.Ekran = F.Screen.PrimaryScreen.Bounds; var y = SystemParameters.WorkArea; Left = y.Right - Width; Top = y.Top + (y.Height - Height) / 2; }));
        };
        SourceInitialized += delegate
        {
            var h = new WindowInteropHelper(this).Handle;
            Win.SetWindowLong(h, -20, Win.GetWindowLong(h, -20) | 0x08000000 | 0x80); // odak çalmaz, Alt+Tab'da görünmez
            Win.AddClipboardFormatListener(h);
            HwndSource.FromHwnd(h).AddHook(delegate(IntPtr w, int m, IntPtr a1, IntPtr a2, ref bool tamam) { if (m == 0x031D) PanoGecmisi.Degisti(); return IntPtr.Zero; });
        };
        izle.Tick += Izle;
    }

    UstAda ust; AltAda alt;

    public void Basla()
    {
        Show(); izle.Start(); Isin(); UstAyarla(Ayar.Al("ustada", "1") == "1"); AltAyarla(AltAda.Etkin);
        Application.Current.Exit += delegate { AltAyarla(false); UstAyarla(false); if (cek != null) cek.Kapat(); if (alet != null) alet.Birak(); };
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += delegate { Dispatcher.BeginInvoke(new Action(() => { if (alt != null) alt.YenidenYerles(); })); };
    }

    void UstAyarla(bool ac) { if (ac && ust == null) { ust = new UstAda(); ust.Basla(); } else if (!ac && ust != null) { ust.Kapat(); ust = null; } }
    void AltAyarla(bool ac) { if (ac && alt == null) { alt = new AltAda(false); alt.Basla(); } else if (!ac && alt != null) { alt.Kapat(); alt = null; } }

    Button Ekle(string kod, string ad, Action is_)
    {
        var b = Tema.IkonDugme(kod, ad, 20, is_);
        b.Width = b.Height = Dg; b.Padding = new Thickness(0); b.Focusable = false;
        b.MouseEnter += delegate
        {
            etiketYazi.Text = b == zamanDugme && bitis != default(DateTime) ? "Zamanlayıcı çalışıyor" : ad;
            var y = b.TranslatePoint(new Point(0, 0), (UIElement)Content).Y;
            // Etiket ikonlar arasında kayarak gezer.
            etiket.Visibility = Visibility.Visible; if (etO.X < 0.05) etY.Zorla(y + 7); etY.Git(y + 7); etO.Git(1);
        };
        b.MouseLeave += delegate { etO.Git(0, 0.05); };
        var ti = new TranslateTransform(); var tg = new TransformGroup(); var ol = new ScaleTransform(1, 1); tg.Children.Add(ol); tg.Children.Add(ti); b.RenderTransform = tg; b.RenderTransformOrigin = new Point(0.5, 0.5);
        var by = new Yay(1, 0.24, 0.7, 0.002, q => ol.ScaleX = ol.ScaleY = q); b.MouseEnter += delegate { by.Git(1.14); }; b.MouseLeave += delegate { by.Git(1); };
        sirali.Add(new Yay(0, 0.34, 0.8, 0.1, q => { ti.X = q; b.Opacity = Math.Max(0, Math.Min(1, 1 - q / 30)); }));
        dugmeler.Children.Add(b); return b;
    }

    void Izle(object o, EventArgs e)
    {
        if (bitis != default(DateTime)) SureYaz();
        Win.P p; if (!Win.GetCursorPos(out p) || Secim.Acik) return;
        double s = Win.Olcek, yari = govde.ActualHeight / 2 * s, orta = (Top + Height / 2) * s, sag = Win.Ekran.Right;
        if (!acik)
        {
            bool kenar = p.X >= sag - 2 && p.X < sag && Math.Abs(p.Y - orta) < yari;
            // Kaydırma çubuğu sürüklenirken açılmasın.
            icerde = kenar && Win.GetAsyncKeyState(1) >= 0 ? icerde + 1 : 0;
            if (tur++ % 24 == 0 || icerde == 3) oyun = Win.TamEkranVar();
            tutamac.Visibility = oyun ? Visibility.Hidden : Visibility.Visible;
            if (icerde >= 3 && !oyun) Ac(true);
        }
        else
        {
            bool uzak = p.X < sag - (En + 45) * s || Math.Abs(p.Y - orta) > yari + 35 * s;
            disarda = uzak ? disarda + 1 : 0;
            if (cek != null && (cek.Acik || cek.Kipirdiyor)) disarda = 0; if (disarda >= 13) Ac(false);
        }
    }

    public void Ac(bool ac)
    {
        acik = ac; icerde = disarda = 0; etO.Git(0);
        if (ac) { Topmost = false; Topmost = true; for (int i = 0; i < sirali.Count; i++) { if (kayY.X > En) sirali[i].Zorla(30); sirali[i].Git(0, 0.02 + i * 0.018); } }
        kayY.Git(ac ? 0 : En + 12);
    }

    async Task Gizlen()
    {
        // Ada ve açık bildirim yakalanan görüntüye girmesin.
        if (cek != null && cek.IsVisible) { cek.Kapat(); await Task.Delay(420); } Ac(false); Hide(); foreach (Window w in Application.Current.Windows.OfType<Bildirim>().ToList()) w.Close();
        await Task.Delay(130);
    }

    async void Sec(string ipucu, Action<D.Bitmap, D.Rectangle> is_)
    {
        if (Secim.Acik) return;
        try { await Gizlen(); new Secim(false, ipucu) { Alan = is_ }.Show(); }
        catch (Exception e) { Bildirim.Goster("Ekran yakalanamadı: " + e.Message); }
        finally { Show(); }
    }

    async void RenkSec()
    {
        if (Secim.Acik) return;
        try
        {
            await Gizlen();
            new Secim(true, "")
            {
                Renk = k =>
                {
                    var h = string.Format("#{0:X2}{1:X2}{2:X2}", k.R, k.G, k.B);
                    new Bildirim(Win.Pano(h) ? h + " kopyalandı" : h + ", pano meşgul olduğu için kopyalanamadı", Tema.B(h), null, null, false).Show();
                }
            }.Show();
        }
        catch (Exception e) { Bildirim.Goster("Ekran yakalanamadı: " + e.Message); }
        finally { Show(); }
    }

    public async void CeviriYap(D.Bitmap b, D.Rectangle r) { var k = new CeviriKarti(r); k.Show(); await k.Calistir(b); }

    public void GoruntuKaydet(D.Bitmap b, D.Rectangle r)
    {
        using (b)
        {
            bool pano = Win.Pano(new D.Bitmap(b));
            try
            {
                Directory.CreateDirectory(Klasor);
                var ad = Path.Combine(Klasor, "Ekran " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss.fff") + ".png");
                b.Save(ad, D.Imaging.ImageFormat.Png);
                new Bildirim(pano ? "Görüntü kopyalandı ve kaydedildi" : "Görüntü kaydedildi", null, "Göster", delegate { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + ad + "\""); }, false).Show();
            }
            catch (Exception e) { Bildirim.Goster((pano ? "Görüntü kopyalandı ama kaydedilemedi: " : "Görüntü alınamadı: ") + e.Message); }
        }
    }

    public async void YaziKopyala(D.Bitmap b, D.Rectangle r)
    {
        try
        {
            string m; using (b) m = await Yazici.KopyaIcin(b);
            if (m.Length == 0) Bildirim.Goster("Bu alanda okunabilir yazı bulamadım");
            else Bildirim.Goster(Win.Pano(m.Replace("\n", "\r\n")) ? "Kopyalandı: " + (m.Length > 70 ? m.Substring(0, 70) + "…" : m).Replace("\n", " ") : "Pano meşgul, yazı kopyalanamadı");
        }
        catch (Exception e) { Bildirim.Goster("Yazı okunamadı: " + e.Message); }
    }

    Cekmece Cek { get { if (cek == null) { cek = new Cekmece(En + 9, govde.ActualHeight, Top + Height / 2, 1000); cek.IsVisibleChanged += delegate { govde.BorderBrush = cek.IsVisible ? Tema.Zemin : Tema.Cizgi; }; } return cek; } }

    // Kapanınca durur ama silinmez: indirme sürer, açık PDF yerinde kalır.
    void UygulamaAc(string ad)
    {
        if (Cek.Ad == ad) { Cek.Kapat(); return; } if (alet == null) alet = new AletUyg.Pencere(); alet.KapatmaKoy(delegate { Cek.Kapat(); }); Cek.Ac(ad, alet, null);
    }

    void KartAc(string ad, Func<Levha> yap)
    {
        if (Cek.Ad == ad) { Cek.Kapat(); return; }
        var k = yap(); k.Kapatici = delegate { if (Cek.Ad == ad) Cek.Kapat(); }; Cek.Ac(ad, k, k.Bitir);
    }

    // Renk değişince ada kendini yeniden açar ve ayarları geri getirir.
    async void YenidenAc()
    {
        if (alet != null && alet.Soru != null) { Bildirim.Goster("Renk, Kenar Ada yeniden açılınca değişecek. Alet Çantası'nda süren bir iş var."); return; }
        await Task.Delay(180); System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location, "--ayar") { UseShellExecute = false }); Application.Current.Shutdown();
    }

    public async void AyarlariAc() { await Task.Delay(500); Ac(true); KartAc("ayar", AyarKarti); }

    async void Isin() { await Task.Delay(2500); if (alet == null) { alet = new AletUyg.Pencere(); Cek.Isit(alet); } }

    public void Cik()
    {
        var s = alet != null ? alet.Soru : null;
        if (s != null && MessageBox.Show(s, "Kenar Ada", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return; Application.Current.Shutdown();
    }

    class BosKart : Levha { public BosKart(string b, double en) : base(b, en) { } }

    static BitmapImage Kucuk(Stream s, int en)
    {
        var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = en; b.StreamSource = s; b.EndInit(); b.Freeze(); return b;
    }

    static Button Satir(UIElement ic, string ad, Action tikla)
    {
        var b = Tema.Dugme("", tikla); b.Content = ic; b.HorizontalAlignment = HorizontalAlignment.Stretch; b.Margin = new Thickness(0, 0, 8, 6); b.Padding = new Thickness(12, 9, 12, 9);
        System.Windows.Automation.AutomationProperties.SetName(b, ad); return b;
    }

    static ScrollViewer Kaydirma(UIElement e) { return new ScrollViewer { Content = e, MaxHeight = 430, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; }

    public Levha PanoKarti()
    {
        var k = new BosKart("Pano geçmişi", 360); var l = new StackPanel();
        if (PanoGecmisi.Ogeler.Count == 0) { k.Koy(Tema.Yaz("Henüz bir şey yok. Bundan sonra kopyaladıkların burada birikir.", 14, Tema.Soluk)); return k; }
        foreach (var o in PanoGecmisi.Ogeler)
        {
            var q = o; UIElement ic; string ad;
            if (q.Metin != null)
            {
                var m = System.Text.RegularExpressions.Regex.Replace(q.Metin.Length > 300 ? q.Metin.Substring(0, 300) : q.Metin, @"\s+", " ").Trim();
                var y = Tema.Yaz(m, 13.5, Tema.Yazi); y.Width = 285; y.MaxHeight = 38; y.TextTrimming = TextTrimming.CharacterEllipsis; ic = y; ad = m;
            }
            else { using (var s = new MemoryStream(q.Resim)) ic = new Image { Source = Kucuk(s, 420), MaxHeight = 110, Width = 285 }; ad = "Resim " + q.Saat.ToString("HH:mm"); }
            l.Children.Add(Satir(ic, ad, delegate
            {
                object v = q.Metin; if (q.Resim != null) using (var s = new MemoryStream(q.Resim)) using (var g = new D.Bitmap(s)) v = new D.Bitmap(g);
                k.Close(); Bildirim.Goster(Win.Pano(v) ? "Yeniden kopyalandı" : "Pano meşgul, kopyalanamadı");
            }));
        }
        k.Koy(Kaydirma(l));
        var t = Tema.Dugme("Geçmişi temizle", delegate { PanoGecmisi.Ogeler.Clear(); k.Close(); }); t.Margin = new Thickness(0, 6, 8, 0); k.Koy(t); return k;
    }

    public Levha GoruntuKarti()
    {
        var k = new BosKart("Görüntü geçmişi", 360); var l = new StackPanel();
        var d = Directory.Exists(Klasor) ? new DirectoryInfo(Klasor).GetFiles("*.png").OrderByDescending(x => x.LastWriteTime).Take(20).ToList() : new List<FileInfo>();
        if (d.Count == 0) { k.Koy(Tema.Yaz("Henüz görüntü yok. Adadan aldığın ekran görüntüleri burada listelenir.", 14, Tema.Soluk)); return k; }
        foreach (var f in d)
        {
            var y = f.FullName; var p = new StackPanel(); BitmapImage r;
            try { using (var s = File.OpenRead(y)) r = Kucuk(s, 420); } catch (Exception) { continue; }
            p.Children.Add(new Image { Source = r, MaxHeight = 130, Width = 285 });
            var z = Tema.Yaz(f.LastWriteTime.ToString("d MMMM HH:mm", new System.Globalization.CultureInfo("tr-TR")), 12.5, Tema.Soluk); z.Margin = new Thickness(0, 6, 0, 0); z.HorizontalAlignment = HorizontalAlignment.Center; p.Children.Add(z);
            l.Children.Add(Satir(p, "Görüntü " + z.Text, delegate
            {
                k.Close();
                try { using (var g = new D.Bitmap(y)) Bildirim.Goster(Win.Pano(new D.Bitmap(g)) ? "Görüntü yeniden kopyalandı" : "Pano meşgul, kopyalanamadı"); } catch (Exception) { Bildirim.Goster("Görüntü açılamadı, silinmiş olabilir"); }
            }));
        }
        k.Koy(Kaydirma(l));
        var t = Tema.Dugme("Klasörü aç", delegate { System.Diagnostics.Process.Start("explorer.exe", "\"" + Klasor + "\""); }); t.Margin = new Thickness(0, 6, 8, 0); k.Koy(t); return k;
    }

    public Levha ZamanKarti()
    {
        if (bitis != default(DateTime))
        {
            var c = new BosKart("Zamanlayıcı çalışıyor", 300);
            c.Koy(Tema.Yaz("Bitiş saati " + bitis.ToString("HH:mm"), 14, Tema.Soluk));
            var i = Tema.Dugme("Zamanlayıcıyı iptal et", delegate { bitis = default(DateTime); zamanDugme.Content = zamanIkon; c.Close(); }); i.Margin = new Thickness(0, 12, 4, 0);
            c.Koy(i); return c;
        }
        var k = new BosKart("Kaç dakika sonra haber vereyim?", 320);
        var sira = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new Thickness(0, 0, 0, 10) };
        foreach (var d in new[] { 5, 10, 15, 25, 45 }) { int m = d; var b = Tema.Dugme(m.ToString(), delegate { ZamanBasla(m); k.Close(); }); b.Margin = new Thickness(0, 0, 4, 0); b.Padding = new Thickness(0, 9, 0, 9); sira.Children.Add(b); }
        k.Koy(sira);
        var t = new TextBox { Width = 90, BorderThickness = new Thickness(1), ToolTip = "Dakika" };
        System.Windows.Automation.AutomationProperties.SetName(t, "Dakika");
        Action basla = delegate { double v; if (double.TryParse(t.Text, out v) && v > 0 && v <= 1440) { ZamanBasla(v); k.Close(); } else t.BorderBrush = Tema.Hata; };
        t.KeyDown += (o, e) => { if (e.Key == Key.Enter) basla(); };
        var alt = new StackPanel { Orientation = Orientation.Horizontal }; alt.Children.Add(t);
        var dk = Tema.Yaz("dakika", 13, Tema.Soluk); dk.Margin = new Thickness(8, 0, 12, 0); alt.Children.Add(dk); alt.Children.Add(Tema.AnaDugme("Başlat", basla)); k.Koy(alt);
        k.Loaded += delegate { t.Focus(); };
        return k;
    }

    public void ZamanBasla(double dakika) { bitis = DateTime.Now.AddMinutes(dakika); zamanDugme.Content = sure; SureYaz(); }

    void SureYaz()
    {
        var k = bitis - DateTime.Now;
        if (k <= TimeSpan.Zero)
        {
            bitis = default(DateTime); zamanDugme.Content = zamanIkon; System.Media.SystemSounds.Exclamation.Play();
            new Bildirim("Süre doldu", null, "Tamam", delegate { }, true).Show(); return;
        }
        k = k.Add(TimeSpan.FromSeconds(0.99));
        sure.Text = k.TotalHours >= 1 ? string.Format("{0}:{1:00}", (int)k.TotalHours, k.Minutes) + " sa" : string.Format("{0}:{1:00}", k.Minutes, k.Seconds);
    }

    public Levha AyarKarti()
    {
        var k = new BosKart("Kenar Ada ayarları", 392);
        var exe = "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\"";
        var c = new CheckBox { Content = "Bilgisayar açılınca başlat", Margin = new Thickness(0, 2, 0, 14) };
        using (var r = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Baslangic)) c.IsChecked = r != null && (r.GetValue("Kenar Ada") as string) == exe;
        c.Click += delegate
        {
            using (var r = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Baslangic))
                if (c.IsChecked == true) r.SetValue("Kenar Ada", exe); else r.DeleteValue("Kenar Ada", false);
        };
        k.Koy(c);
        var uc = new CheckBox { Content = "Müzik çalınca üst adayı göster", IsChecked = ust != null, Margin = new Thickness(0, 0, 0, 14) }; uc.Click += delegate { Ayar.Koy("ustada", uc.IsChecked == true ? "1" : "0"); UstAyarla(uc.IsChecked == true); }; k.Koy(uc);
        var rc = new CheckBox { Content = "Üst ada renkli ve coşkulu olsun", IsChecked = Ayar.Al("cosku", "1") == "1", Margin = new Thickness(0, 0, 0, 14) }; rc.Click += delegate { Ayar.Koy("cosku", rc.IsChecked == true ? "1" : "0"); if (ust != null) ust.Coskulu = rc.IsChecked == true; }; k.Koy(rc);
        var gs = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var gu in new[] { "Hafif", "Orta", "Güçlü" }) { var q = gu; var rb = new RadioButton { Content = gu, GroupName = "dinlemeguc", IsChecked = Ayar.Al("dinlemeguc", "Orta") == gu }; rb.Checked += delegate { Ayar.Koy("dinlemeguc", q); if (ust != null) ust.DinlemeGucu(); }; gs.Children.Add(rb); }
        k.Koy(Tema.Yaz("Renk", 13.5, Tema.Yazi)); var rs = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var gu in Tema.Temalar) { var q = gu; var rb = new RadioButton { Content = gu, GroupName = "tema", IsChecked = Tema.Secili == gu }; rb.Checked += delegate { if (q != Tema.Secili) { Ayar.Koy("tema", q); YenidenAc(); } }; rs.Children.Add(rb); }
        k.Koy(new Border { Background = Tema.Yuzey, CornerRadius = new CornerRadius(12), Padding = new Thickness(3), Child = rs, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 14) });
        var ts = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var gu in new[] { "Karışık", "Disko", "Fırlayan", "Işın", "Dalga" }) { var q = gu; var rb = new RadioButton { Content = gu, GroupName = "dinletarz", IsChecked = Ayar.Al("dinletarz", "Karışık") == gu, Padding = new Thickness(0) }; rb.Checked += delegate { Ayar.Koy("dinletarz", q); if (ust != null) ust.DinlemeGucu(); }; ts.Children.Add(rb); }
        k.Koy(Tema.Yaz("Dinleme modu tarzı", 13.5, Tema.Yazi)); k.Koy(new Border { Background = Tema.Yuzey, CornerRadius = new CornerRadius(12), Padding = new Thickness(3), Child = ts, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 14) });
        var kc = new CheckBox { Content = "Dinleme modunda DJ kedi çalsın", IsChecked = Ayar.Al("djkedi", "1") == "1", Margin = new Thickness(0, 0, 0, 14) }; kc.Click += delegate { Ayar.Koy("djkedi", kc.IsChecked == true ? "1" : "0"); if (ust != null) ust.DinlemeYenile(); }; k.Koy(kc);
        var gd = new DockPanel { Margin = new Thickness(0, 0, 6, 14) }; var gk = new Border { Background = Tema.Yuzey, CornerRadius = new CornerRadius(12), Padding = new Thickness(3), Child = gs }; DockPanel.SetDock(gk, Dock.Right); gd.Children.Add(gk); gd.Children.Add(Tema.Yaz("Dinleme modu ışığı", 13.5, Tema.Yazi)); k.Koy(gd);
        var ac = new CheckBox { Content = "Görev çubuğu yerine alt adayı kullan", IsChecked = alt != null, Margin = new Thickness(0, 0, 0, 14) }; ac.Click += delegate { Ayar.Koy("altada", ac.IsChecked == true ? "1" : "0"); AltAyarla(ac.IsChecked == true); }; k.Koy(ac);
        var g = Tema.Dugme("Ekran görüntüleri klasörünü aç", delegate { Directory.CreateDirectory(Klasor); System.Diagnostics.Process.Start("explorer.exe", "\"" + Klasor + "\""); }); g.Margin = new Thickness(0, 0, 4, 8); k.Koy(g);
        var x = Tema.Dugme("Kenar Ada'yı kapat", Cik); x.Margin = new Thickness(0, 0, 4, 0); k.Koy(x);
        return k;
    }

    // Geliştirme: farklı düzenlerde yazı çizip okutur.
    public static async Task Oku(string k)
    {
        var s = new StringBuilder(); Func<string[], int, bool, int, bool, Task> dene = async (m, boy, orta, aralik, koyu) =>
        {
            using (var b = new D.Bitmap(900, 40 + m.Length * aralik)) { using (var g = D.Graphics.FromImage(b)) { g.Clear(koyu ? D.Color.FromArgb(24, 26, 30) : D.Color.White); g.TextRenderingHint = D.Text.TextRenderingHint.ClearTypeGridFit; using (var f = new D.Font("Segoe UI", boy, D.GraphicsUnit.Pixel)) for (int i = 0; i < m.Length; i++) { float x = orta ? (900 - g.MeasureString(m[i], f).Width) / 2 : 14; g.DrawString(m[i], f, koyu ? D.Brushes.Gainsboro : D.Brushes.Black, x, 14 + i * aralik); } } var o = await Yazici.CeviriIcin(b); s.AppendLine("[" + o.Replace("\n", " / ") + "]"); if (s.Length < 600) s.AppendLine("   => " + (await Yazici.Cevir(o)).Replace("\n", " / ")); }
        };
        await dene(new[] { "I never thought that we would", "Meet again in a place like this", "after everything that happened." }, 22, true, 30, true);
        await dene(new[] { "The engine was rebuilt from scratch last winter, and", "London was chosen for the first public test because the", "team lives there. It runs well." }, 15, false, 21, false);
        await dene(new[] { "New Game", "Load Game", "Settings", "Quit to Desktop" }, 20, true, 34, true);
        await dene(new[] { "- Collect three keys", "- Open the gate", "- Return to Marcus before the night falls" }, 16, false, 24, false);
        await dene(new[] { "You must be the new recruit. Listen carefully, because", "I will not repeat myself.", "", "Follow the river north until you see the old mill." }, 16, false, 22, true);
        try { s.AppendLine("ikinci adres: " + await Yazici.IkinciDene("Good morning")); } catch (Exception e) { s.AppendLine("ikinci adres olmadi: " + e.Message); } File.WriteAllText(k + ".txt", s.ToString(), Encoding.UTF8); Application.Current.Shutdown();
    }

    // Geliştirme: adaları gerçekten oynatıp saniyedeki kareyi ve en uzun takılmayı ölçer.
    public static async Task Hiz(string k)
    {
        var a = new Ada(); a.Show(); a.UpdateLayout(); a.alet = new AletUyg.Pencere(); a.Cek.Isit(a.alet); await Task.Delay(500); var al = new AltAda(true); al.Basla(); var us = new UstAda(); us.Left = 300; us.Show(); await Task.Delay(900); var s = new StringBuilder();
        Func<string, Action<int>, Task> olc = async (ad, is_) =>
        {
            var z = new List<double>(); var w = System.Diagnostics.Stopwatch.StartNew(); var once = TimeSpan.Zero; EventHandler h = (o, e) => { var r = ((RenderingEventArgs)e).RenderingTime; if (r != once) { once = r; z.Add(w.Elapsed.TotalMilliseconds); } }; CompositionTarget.Rendering += h;
            for (int i = 0; i < 6; i++) { is_(i); await Task.Delay(420); } CompositionTarget.Rendering -= h; var f = z.Skip(1).Select((x, i) => x - z[i]).OrderBy(x => x).ToList();
            s.AppendLine(string.Format("{0}: {1:0} kare/sn, ortanca {2:0.0} ms, %95 {3:0.0} ms, en uzun {4:0.0} ms", ad, f.Count * 1000 / f.Sum(), f[f.Count / 2], f[(int)(f.Count * 0.95)], f[f.Count - 1]));
        };
        await olc("sag", i => a.Ac(i % 2 == 0)); a.Ac(true); await olc("cekmece", i => { if (i % 2 == 0) a.UygulamaAc("Alet Çantası"); else a.KartAc("ayar", a.AyarKarti); }); a.cek.Kapat(); a.Ac(false); await olc("alt", i => al.Oynat(i % 2 == 0)); await olc("ust", i => us.Oynat(i % 2 == 0));
        double zm = 0; var dn = new Dinleme(false); dn.Isik.Renk = Color.FromRgb(0xEB, 0x5A, 0x32); var cb = new float[48]; dn.Isik.Cubuk = cb; dn.Isik.DalgaKaynak = hd => { for (int i = 0; i < hd.Length; i++) hd[i] = (float)(0.6 * Math.Sin(i * 0.09 + zm * 20) + 0.3 * Math.Sin(i * 0.31 - zm * 31) + 0.15 * Math.Sin(i * 0.83)); }; { var kv = new DrawingVisual(); using (var kc_ = kv.RenderOpen()) { kc_.DrawRectangle(new LinearGradientBrush(Color.FromRgb(240, 120, 60), Color.FromRgb(60, 30, 90), 60), null, new Rect(0, 0, 200, 200)); kc_.DrawEllipse(Brushes.Gold, null, new Point(120, 80), 34, 34); } var kr_ = new RenderTargetBitmap(200, 200, 96, 96, PixelFormats.Pbgra32); kr_.Render(kv); kr_.Freeze(); dn.Isik.Kapak = kr_; } var fb = new float[5]; dn.Sahte = dt => { double once = zm; zm += dt; dn.SahteEvre = zm * 2 % 1; double q = zm % 0.5; if ((int)(zm * 2) != (int)(once * 2)) { dn.Isik.Vur(0, 0.95); dn.Kedi.Vur(0, 0.95); } if ((int)(zm + 0.5) != (int)(once + 0.5)) { dn.Isik.Vur(1, 0.9); dn.Kedi.Vur(1, 0.9); } if ((int)(zm * 8) != (int)(once * 8)) dn.Isik.Vur(2, 0.7); fb[0] = (float)Math.Exp(-q * 6); for (int i = 0; i < 48; i++) cb[i] = (float)Math.Max(0.04, (0.95 * Math.Exp(-i / 9.0) * Math.Exp(-q * 4) + 0.35 + 0.3 * Math.Sin(i * 0.7 + zm * 6) * Math.Sin(i * 0.23 - zm * 3)) * (1 - i / 90.0)); fb[1] = 0.5f; fb[2] = 0.45f; fb[3] = 0.4f; fb[4] = (float)(0.8 * Math.Exp(-(zm % 0.25) * 9)); return fb; }; dn.Isik.Tarz = "Disko"; dn.Basla(IntPtr.Zero); await Task.Delay(700); dn.Iskelet.Basla(); await olc("dinleme", i => { }); for (int kr = 0; kr < 4; kr++) { if (kr == 3) { dn.Iskelet.Basla(0); dn.Iskelet.Basla(1); dn.Iskelet.Basla(2); await olc("patlama", i => { }); } while (zm % 0.5 > 0.03) await Task.Delay(4); if (kr == 0) { dn.Isik.Tarz = "Karışık"; dn.Isik.Bolum(0.2, 0, false); await Task.Delay(900); dn.Iskelet.Basla(2); dn.Iskelet.Basla(1); await Task.Delay(600); } if (kr == 1) { dn.Isik.Tarz = "Disko"; dn.Iskelet.Basla(1); dn.Iskelet.Basla(2); dn.Iskelet.Basla(0); await Task.Delay(600); } if (kr == 2) { dn.Isik.Parti = true; dn.Isik.Tarz = "Karışık"; dn.Patlat(); } while (zm % 0.5 > 0.03 && kr < 2) await Task.Delay(4); await Task.Delay(new[] { 110, 170, 190, 1 }[kr]);  var r = new RenderTargetBitmap((int)dn.ActualWidth, (int)dn.ActualHeight, 96, 96, PixelFormats.Pbgra32); var d = new DrawingVisual(); using (var c = d.RenderOpen()) c.DrawRectangle(Tema.B("#22262B"), null, new Rect(0, 0, dn.ActualWidth, dn.ActualHeight)); r.Render(d); r.Render(dn.Isik); r.Render(dn.Dalgic); r.Render(dn.Araba); r.Render(dn.Iskelet); r.Render(dn.Para); if (dn.Kedi != null) r.Render(dn.Kedi); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(k + "-dinleme" + kr + ".png")) e.Save(f); } { dn.Sahte = null; var ks = new Kedi { Width = 700, Height = 1100 }; ks.Measure(new Size(700, 1100)); ks.Arrange(new Rect(0, 0, 700, 1100)); var yv = new DrawingVisual(); using (var yc = yv.RenderOpen()) { yc.DrawRectangle(Tema.B("#22262B"), null, new Rect(0, 0, 2000, 1500)); for (int yi = 0; yi < 12; yi++) { if (yi < 8) ks.Dene(yi); else ks.DeneKol(new[] { -1, -0.4, 0.4, 1 }[yi - 8]); ks.UpdateLayout(); var yb = new RenderTargetBitmap(700, 1100, 96, 96, PixelFormats.Pbgra32); yb.Render(ks); yc.DrawImage(new CroppedBitmap(yb, new Int32Rect(75, 550, 550, 550)), new Rect(yi % 4 * 500, yi / 4 * 500, 500, 500)); } } var yr = new RenderTargetBitmap(2000, 1500, 96, 96, PixelFormats.Pbgra32); yr.Render(yv); var ye = new PngBitmapEncoder(); ye.Frames.Add(BitmapFrame.Create(yr)); using (var f = File.Create(k + "-yuzler.png")) ye.Save(f); }
        // Saydamlık ve tıklama geçirgenliği: ortadaki nokta bu pencereye ait görünmemeli.
        s.AppendLine("ortaya tiklama gecer=" + ((Win.GetWindowLong(new WindowInteropHelper(dn).Handle, -20) & 0x80020) == 0x80020)); using (var p1 = Win.Yakala(new D.Rectangle(Win.Ekran.Width / 2, Win.Ekran.Height / 2, 4, 4))) { dn.Bitir(); await Task.Delay(250); using (var p2 = Win.Yakala(new D.Rectangle(Win.Ekran.Width / 2, Win.Ekran.Height / 2, 4, 4))) s.AppendLine("ekranin ortasi ayni=" + (p1.GetPixel(1, 1) == p2.GetPixel(1, 1))); }
        s.AppendLine("arka plan: " + string.Join(", ", Paneller.ArkaPlan().Select(AltAda.Isim))); s.AppendLine("ses: " + SesYonet.Cihazlar().Count + " cihaz, " + string.Join(", ", SesYonet.Uygulamalar().Select(x => x.Ad + " " + SesYonet.Seviye(x).ToString("0.00"))));
        foreach (var n in new[] { "ses", "arka" }) { var pn = al.PanelYap(n); pn.Left = -9000; pn.Show(); await Task.Delay(1500); pn.UpdateLayout(); var r = new RenderTargetBitmap((int)pn.ActualWidth, (int)pn.ActualHeight, 96, 96, PixelFormats.Pbgra32); ((UIElement)pn.Content).Opacity = 1; r.Render((Visual)pn.Content); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(k + "-" + n + ".png")) e.Save(f); pn.Close(); }
        s.AppendLine("onizleme " + al.OnDene()); s.AppendLine("cizim katmani " + (RenderCapability.Tier >> 16)); File.WriteAllText(k + ".txt", s.ToString()); Application.Current.Shutdown();
    }

    // Geliştirme: arayüzü gerçek ekrana göstermeden resme çizer.
    public static async Task Gercek(string k)
    {
        var dn = new Dinleme(true); dn.Basla(IntPtr.Zero); var x = new List<double>(); var y = new List<double>(); var w = System.Diagnostics.Stopwatch.StartNew(); int kilit = 0;
        EventHandler h = delegate { if (w.Elapsed.TotalSeconds < 6 || dn.Isik.Cubuk == null) return; double v = 0; for (int i = 0; i < 6; i++) v += dn.Isik.Cubuk[i] / 6; x.Add(v); y.Add(dn.Kedi.Olcum); if (dn.R.Tutuyor) kilit++; }; CompositionTarget.Rendering += h;
        for (int n = 0; n < 3; n++) { await Task.Delay(n == 0 ? 9000 : 4000); var r = new RenderTargetBitmap((int)dn.ActualWidth, (int)dn.ActualHeight, 96, 96, PixelFormats.Pbgra32); var d = new DrawingVisual(); using (var c = d.RenderOpen()) c.DrawRectangle(Tema.B("#22262B"), null, new Rect(0, 0, dn.ActualWidth, dn.ActualHeight)); r.Render(d); foreach (var v in new UIElement[] { dn.Isik, dn.Dalgic, dn.Araba, dn.Iskelet, dn.Para, dn.Kedi }) r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(k + n + ".png")) e.Save(f); }
        CompositionTarget.Rendering -= h; var s = new StringBuilder(); int fark = 0; for (int i = 1; i < y.Count; i++) if (Math.Abs(y[i] - y[i - 1]) > 0.05) fark++;
        s.AppendLine("kare=" + x.Count + " sn=" + (w.Elapsed.TotalSeconds - 6).ToString("0.0") + " konumun degistigi kare=" + fark + " tempo tutan kare=" + kilit + " patlama=" + dn.R.Patlama);
        for (int g = -2; g < 12; g++) { int m = x.Count - 14; double ox = 0, oy = 0, a = 0, b = 0, q = 0; for (int i = 2; i < m; i++) { ox += x[i]; oy += y[i + g]; } ox /= m - 2; oy /= m - 2; for (int i = 2; i < m; i++) { double p = x[i] - ox, z = y[i + g] - oy; a += p * z; b += p * p; q += z * z; } s.AppendLine("gecikme " + g + " kare: benzerlik " + (a / Math.Sqrt(b * q + 1e-9)).ToString("0.00")); }
        File.WriteAllText(k + ".txt", s.ToString()); dn.Bitir(); Application.Current.Shutdown();
    }

    public static async Task Kapan() { var a = new Ada(); a.Show(); a.Ac(true); await Task.Delay(500); for (int i = 0; i < 26; i++) { if (!a.Cek.Acik) { await Task.Delay(1000); a.UygulamaAc("Alet Çantası"); } await Task.Delay(1000); } Application.Current.Shutdown(); }

    public static async Task Onizle(string klasor)
    {
        var a = new Ada(); a.Ac(true); a.ZamanBasla(12.5); a.Left = -9000; a.Show();
        a.etiketYazi.Text = "Alanı Türkçeye çevir"; a.etY.Zorla(50); a.etO.Zorla(1); a.etiket.Visibility = Visibility.Visible;
        var y = new CeviriKarti(new D.Rectangle(0, 0, 700, 200)) { Left = -9000 };
        using (var b = new D.Bitmap(900, 220))
        {
            using (var g = D.Graphics.FromImage(b)) { g.Clear(D.Color.White); g.DrawString("The old lighthouse keeper walked down to the harbour every morning\nto see whether the boats had returned safely from the storm.\n\nNew Game\nSettings", new D.Font("Segoe UI", 17), D.Brushes.Black, 8, 5); }
            y.Show(); await y.Calistir((D.Bitmap)b.Clone());
        }
        int n = 0; Action<Window, double, double> ciz = (w, en, boy) =>
        {
            var r = new RenderTargetBitmap((int)(en * 1.25), (int)(boy * 1.25), 120, 120, PixelFormats.Pbgra32); var d = new DrawingVisual(); using (var c = d.RenderOpen()) { var q = new Rect(0, 0, w.ActualWidth, w.ActualHeight); c.DrawRectangle(Tema.B("#6E8596"), null, new Rect(0, 0, en, boy)); if (w is Cekmece) { c.DrawRectangle(new VisualBrush((Visual)w.Content) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = q, ViewportUnits = BrushMappingMode.Absolute, Viewport = q }, null, q); var g = (FrameworkElement)a.govde; c.DrawRectangle(new VisualBrush(g), null, new Rect(1026, w.ActualHeight / 2 - g.ActualHeight / 2 + (a.Top + a.Height / 2 - w.Top - w.ActualHeight / 2), g.ActualWidth, g.ActualHeight)); } else c.DrawRectangle(new VisualBrush((Visual)w.Content) { Stretch = Stretch.None }, null, q); }
            r.Render(d); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(Path.Combine(klasor, "yeni" + n++ + ".png"))) e.Save(f);
        };
        a.bitis = default(DateTime); PanoGecmisi.Ogeler.Add(new PanoGecmisi.Oge { Metin = "Kısa bir not" }); PanoGecmisi.Ogeler.Add(new PanoGecmisi.Oge { Metin = string.Concat(Enumerable.Repeat("Uzun bir metin kopyalandı ve iki satıra taşıyor. ", 6)) }); double top = a.Cek.Top;
        Func<Task> bekle = async () => { a.cek.Left = -9000; await Task.Delay(900); ciz(a.cek, 1100, a.cek.ActualHeight); };
        a.KartAc("ayar", a.AyarKarti); await bekle(); a.KartAc("zaman", a.ZamanKarti); await bekle(); a.KartAc("pano", a.PanoKarti); await bekle(); a.UygulamaAc("Alet Çantası"); await bekle(); a.alet.Goster("Video → GIF"); await bekle();
        /*sivi_kare*/ foreach (var z in new[] { 2.04, 2.1, 2.18, 2.3, 2.42 }) { var q = new UstAda(); q.Ornek(false, z); await Task.Delay(60); ciz(q, 600, 130); } foreach (var z in new[] { 2.1, 2.3 }) { var q = new UstAda(); q.Ornek(true, z); await Task.Delay(400); ciz(q, 600, 200); } var ax = new AltAda(true); ax.Basla(); await Task.Delay(700); ciz(ax, ax.ActualWidth, ax.ActualHeight);
        foreach (var z in new[] { new[] { 0.12, 0.02 }, new[] { 0.4, 0.2 }, new[] { 0.72, 0.5 }, new[] { 0.9, 0.72 }, new[] { 0.97, 0.86 }, new[] { 1.0, 0.93 } }) { a.cek.Kare(z[0], z[1]); a.cek.UpdateLayout(); ciz(a.cek, 1100, a.cek.ActualHeight); }
        a.cek.Kapat(); await Task.Delay(130); await Task.Delay(700); File.WriteAllText(Path.Combine(klasor, "durum.txt"), "kapaninca gorunur=" + a.cek.IsVisible); Application.Current.Shutdown();
    }
}

static class Program
{
    [STAThread]
    static void Main(string[] a)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        bool gelistirme = a.Length == 2 && a[0] == "--onizle", ilk;
        using (var kilit = new Mutex(true, "KenarAda.Tek" + (gelistirme ? ".Onizle" : ""), out ilk))
        {
            // Renk değişiminde eski kopyanın kapanmasını bekler.
            if (!ilk && a.Length == 1 && a[0] == "--ayar") try { ilk = kilit.WaitOne(6000); } catch (AbandonedMutexException) { ilk = true; }
            // Aç/kapat: açıkken yeniden çift tıklanırsa çalışan kopyaya kapan der, kendisi çıkar.
            var kapan = new EventWaitHandle(false, EventResetMode.AutoReset, "KenarAda.Kapan" + (gelistirme ? ".Onizle" : "")); if (!ilk) { kapan.Set(); return; } kapan.Reset();
            var u = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; Tema.Uygula(u);
            u.DispatcherUnhandledException += (o, e) => { e.Handled = true; if (gelistirme) { File.WriteAllText(Path.Combine(a[1], "hata.txt"), e.Exception.ToString()); u.Shutdown(); } else Bildirim.Goster("Bir şey ters gitti: " + e.Exception.Message); };
            if (gelistirme && a[1].EndsWith("canli")) { u.Startup += async delegate { var d = new Dinleyici(); d.Ac(true); var w = System.Diagnostics.Stopwatch.StartNew(); int v = 0; var s = new StringBuilder(); while (w.Elapsed.TotalSeconds < 24) { await Task.Delay(4); var r = d.Ritim; if (r.T != null && r.T.Vurus != v) { v = r.T.Vurus; s.AppendLine(w.Elapsed.TotalSeconds.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " " + r.T.Bpm.ToString("0") + " " + r.T.Guven.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)); } } d.Ac(false); File.WriteAllText(a[1] + ".txt", s.ToString()); u.Shutdown(); }; u.Run(); return; }
            // Panel açılır, kapatılırsa 1,5 saniye sonra yeniden açılır; kapanma dışarıdan gerçek tıklamayla denenir.
            if (gelistirme && a[1].EndsWith("kapan")) { u.Startup += async delegate { await Ada.Kapan(); }; u.Run(); return; }
            // Gerçekten çalan sesle tüm sahne: Pati'nin hareketi bas barlarını kaç kare geriden, ne kadar benzer izliyor.
            if (gelistirme && a[1].EndsWith("gercek")) { u.Startup += async delegate { await Ada.Gercek(a[1]); }; u.Run(); return; }
            // Dinleme modunu 65 saniye açık tutar, her 5 saniyede .NET'in elindeki belleği yazar; 10. saniyede bir patlama tetikler.
            if (gelistirme && a[1].EndsWith("bellek")) { u.Startup += async delegate { var dn = new Dinleme(true); dn.Basla(IntPtr.Zero); var s = new StringBuilder(); for (int i = 1; i <= 13; i++) { await Task.Delay(5000); if (i == 2) dn.Patlat(); s.AppendLine(i * 5 + " " + GC.GetTotalMemory(i == 13) / 1048576); File.WriteAllText(a[1] + ".txt", s.ToString()); } dn.Bitir(); u.Shutdown(); }; u.Run(); return; }
            // Ses panelini ritim dinleyicisi çalışırken yüzlerce kez kurar; yakalanıp gizlenenler dahil her hatayı yazar.
            if (gelistirme && a[1].EndsWith("ses"))
            {
                var hl = new Dictionary<string, int>(); AppDomain.CurrentDomain.FirstChanceException += (o, e) => { var q = e.Exception.GetType().Name + " 0x" + e.Exception.HResult.ToString("X8") + " " + e.Exception.Message + "\n" + e.Exception.StackTrace; lock (hl) { int n; hl.TryGetValue(q, out n); hl[q] = n + 1; } };
                u.Startup += async delegate
                {
                    var al = new AltAda(true); al.Basla(); var d = new Dinleyici(); int tam = 0, eksik = 0; var w = System.Diagnostics.Stopwatch.StartNew(); long enUzun = 0;
                    for (int i = 0; i < 400; i++)
                    {
                        if (i % 10 == 0) d.Ac(i % 20 == 0); if (i % 25 == 0) { GC.Collect(); GC.WaitForPendingFinalizers(); }
                        long b = w.ElapsedMilliseconds; double v; bool m; bool iyi = false; try { iyi = SesYonet.Oku(out v, out m) && SesYonet.Cihazlar().Count > 0; var p = al.PanelYap("ses"); p.Left = -9000; p.Show(); await Task.Delay(20); p.Close(); } catch (Exception) { iyi = false; } if (iyi) tam++; else eksik++; enUzun = Math.Max(enUzun, w.ElapsedMilliseconds - b);
                    }
                    d.Ac(false); var s = new StringBuilder("tam=" + tam + " eksik=" + eksik + " en uzun acilis ms=" + enUzun + "\n"); lock (hl) foreach (var q in hl) s.AppendLine("x" + q.Value + " " + q.Key); File.WriteAllText(a[1] + ".txt", s.ToString()); u.Shutdown();
                };
                u.Run(); return;
            }
            if (gelistirme && a[1].EndsWith("oku")) { u.Startup += async delegate { await Ada.Oku(a[1]); }; u.Run(); return; }
            if (gelistirme && a[1].EndsWith("hiz")) { u.Startup += async delegate { await Ada.Hiz(a[1]); }; u.Run(); return; }
            u.Startup += async delegate { if (gelistirme) await Ada.Onizle(a[1]); else { var ada = new Ada(); ada.Basla(); ThreadPool.RegisterWaitForSingleObject(kapan, (q, z) => ada.Dispatcher.BeginInvoke(new Action(ada.Cik)), null, -1, false); if (a.Length == 1 && a[0] == "--ayar") ada.AyarlariAc(); } };
            u.Run();
        }
    }
}
