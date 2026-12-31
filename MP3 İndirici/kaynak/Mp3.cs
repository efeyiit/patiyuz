// MP3 İndirici: mp3indir.py'nin arayüzlü hâli. İndirmeyi bilgisayardaki yt-dlp ve ffmpeg yapar.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using F = System.Windows.Forms;

#if !ADA && !ALET
[assembly: System.Reflection.AssemblyTitle("MP3 İndirici")]
[assembly: System.Reflection.AssemblyProduct("MP3 İndirici")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
#endif

namespace Mp3Uyg
{
class Satir : Border
{
    public readonly string Link; public bool Bitti, Video; public string Dosya;
    readonly TextBlock ad, durum; readonly ScaleTransform dolu = new ScaleTransform(0, 1);

    public Satir(string link)
    {
        Link = link; Background = Tema.Yuzey; CornerRadius = new CornerRadius(16); Padding = new Thickness(18, 13, 18, 15); Margin = new Thickness(0, 0, 6, 8);
        ad = Tema.Yaz(link, 14, Tema.Yazi); ad.TextWrapping = TextWrapping.NoWrap; ad.TextTrimming = TextTrimming.CharacterEllipsis;
        durum = Tema.Yaz("Sırada", 12.5, Tema.Soluk); durum.Margin = new Thickness(0, 3, 0, 8);
        var ray = new Grid { Height = 4 };
        ray.Children.Add(new Border { Background = Tema.Cizgi, CornerRadius = new CornerRadius(2) });
        ray.Children.Add(new Border { Background = Tema.Vurgu, CornerRadius = new CornerRadius(2), RenderTransform = dolu });
        var p = new StackPanel(); p.Children.Add(ad); p.Children.Add(durum); p.Children.Add(ray); Child = p;
    }

    public void Ad(string s) { ad.Text = s; ad.ToolTip = s; }
    public void Durum(string s, Brush b) { durum.Text = s; durum.Foreground = b; }
    public void Oran(double o) { dolu.ScaleX = Math.Max(0, Math.Min(1, o)); }
}

class Pencere : UserControl
{
    readonly TextBox kutu; readonly TextBlock klasorYazi, ozet; readonly StackPanel liste = new StackPanel(); readonly Button indir, dur;
    readonly StackPanel kalite = new StackPanel { Orientation = Orientation.Horizontal }; readonly TextBlock bos; string kbps = "192"; bool mp4; readonly Border turKutu; TextBlock birim;
    string klasorMp3 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "YouTube MP3"), klasorMp4 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "İndirilen videolar");
    string klasor { get { return mp4 ? klasorMp4 : klasorMp3; } set { if (mp4) klasorMp4 = value; else klasorMp3 = value; } }
    Process surec; bool durduruldu;

    public Pencere()
    {
        Width = 640; Height = 610; Background = Brushes.Transparent; FontFamily = Tema.Metin; AllowDrop = true;
        var g = new Grid { Margin = new Thickness(32, 14, 26, 24) };
        foreach (var h in new[] { GridLength.Auto, GridLength.Auto, GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto }) g.RowDefinitions.Add(new RowDefinition { Height = h });

        var ust = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
        var bas = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        var yapistir = Tema.Dugme("Panodan yapıştır", Yapistir); DockPanel.SetDock(yapistir, Dock.Right); bas.Children.Add(yapistir);
        var t = Tema.Yaz("Video ve müzik indir", 26, Tema.Yazi); t.FontWeight = FontWeights.SemiBold; bas.Children.Add(t); ust.Children.Add(bas);
        kutu = new TextBox { AcceptsReturn = true, Height = 104, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, BorderThickness = new Thickness(1), TextWrapping = TextWrapping.NoWrap };
        System.Windows.Automation.AutomationProperties.SetName(kutu, "Video linkleri");
        ust.Children.Add(kutu);
        var ip = Tema.Yaz("YouTube, Instagram, TikTok, X ve daha birçok site. Birden fazla link ya da link dolu bir .txt dosyası da olur.", 12.5, Tema.Soluk); ip.Margin = new Thickness(0, 6, 0, 0); ust.Children.Add(ip);
        g.Children.Add(ust);

        var orta = new DockPanel { Margin = new Thickness(0, 14, 6, 14) }; Grid.SetRow(orta, 1);
        var sag = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0) }; DockPanel.SetDock(sag, Dock.Right);
        var tur = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var x in new[] { "MP3", "MP4" }) { bool m = x == "MP4"; var rb = new RadioButton { Content = x, IsChecked = !m, GroupName = "tur" }; System.Windows.Automation.AutomationProperties.SetName(rb, m ? "Video olarak, MP4" : "Müzik olarak, MP3"); rb.Checked += delegate { mp4 = m; KaliteKur(); KlasorYaz(); }; tur.Children.Add(rb); }
        turKutu = new Border { Background = Tema.Yuzey, CornerRadius = new CornerRadius(12), Padding = new Thickness(3), Margin = new Thickness(0, 0, 8, 0), Child = tur }; KaliteKur();
        var kutucuk = new Border { Background = Tema.Yuzey, CornerRadius = new CornerRadius(12), Padding = new Thickness(3), Margin = new Thickness(0, 0, 8, 0), Child = kalite };
        birim = Tema.Yaz("kbps", 12.5, Tema.Soluk); birim.Margin = new Thickness(0, 0, 8, 0);
        indir = Tema.AnaDugme("İndir", Baslat); indir.IsDefault = false;
        dur = Tema.Dugme("Durdur", Durdur); dur.Visibility = Visibility.Collapsed; dur.Padding = new Thickness(18, 9, 18, 9);
        sag.Children.Add(turKutu); sag.Children.Add(kutucuk); birim.Margin = new Thickness(0, 0, 10, 0); sag.Children.Add(birim); sag.Children.Add(indir); sag.Children.Add(dur); orta.Children.Add(sag);
        var kd = Tema.Dugme("Değiştir", KlasorSec); kd.Margin = new Thickness(0, 0, 10, 0); DockPanel.SetDock(kd, Dock.Left); orta.Children.Add(kd);
        klasorYazi = Tema.Yaz("", 13, Tema.Soluk); klasorYazi.TextWrapping = TextWrapping.NoWrap; klasorYazi.TextTrimming = TextTrimming.CharacterEllipsis; orta.Children.Add(klasorYazi);
        g.Children.Add(orta);

        var cizgi = new Border { Height = 1, Background = Tema.Cizgi, Margin = new Thickness(0, 0, 6, 14) }; Grid.SetRow(cizgi, 2); g.Children.Add(cizgi);
        var kay = new ScrollViewer { Content = liste, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; Grid.SetRow(kay, 3); g.Children.Add(kay);
        bos = Tema.Yaz("İndirdiklerin burada görünecek.", 14, Tema.Soluk); bos.HorizontalAlignment = HorizontalAlignment.Center; Grid.SetRow(bos, 3); g.Children.Add(bos);

        var alt = new DockPanel { Margin = new Thickness(0, 12, 6, 0) }; Grid.SetRow(alt, 4);
        var ac = Tema.Dugme("Klasörü aç", delegate { Directory.CreateDirectory(klasor); Process.Start("explorer.exe", "\"" + klasor + "\""); }); DockPanel.SetDock(ac, Dock.Right); alt.Children.Add(ac);
        ozet = Tema.Yaz("", 13, Tema.Soluk); alt.Children.Add(ozet); g.Children.Add(alt);
        Content = g; KlasorYaz();

        PreviewDragOver += (o, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) { e.Effects = DragDropEffects.Copy; e.Handled = true; } };
        PreviewDrop += (o, e) =>
        {
            var d = e.Data.GetData(DataFormats.FileDrop) as string[]; if (d == null) return;
            e.Handled = true;
            foreach (var f in d.Where(x => Regex.IsMatch(x, @"\.(txt|md)$", RegexOptions.IgnoreCase)))
                try { Ekle(File.ReadAllText(f)); } catch (Exception h) { ozet.Text = "Dosya okunamadı: " + h.Message; }
        };
    }

    public bool Mesgul { get { return surec != null; } }
    public void Birak() { Durdur(); }

    void KaliteKur()
    {
        kalite.Children.Clear(); kbps = mp4 ? "1080" : "192"; if (birim != null) birim.Text = mp4 ? "p" : "kbps";
        foreach (var x in mp4 ? new[] { "720", "1080", "1440", "2160" } : new[] { "128", "192", "320" }) { var q = x; var rb = new RadioButton { Content = x, IsChecked = x == kbps, GroupName = "kalite" }; System.Windows.Automation.AutomationProperties.SetName(rb, x + (mp4 ? "p" : " kbps")); rb.Checked += delegate { kbps = q; }; kalite.Children.Add(rb); }
    }

    void KlasorYaz() { klasorYazi.Text = klasor; klasorYazi.ToolTip = klasor; }

    static List<string> Linkler(string s)
    {
        return Regex.Matches(s, @"https?://[^\s|)>\]`""]+").Cast<Match>().Select(m => m.Value).Distinct().ToList();
    }

    void Ekle(string metin)
    {
        var yeni = Linkler(metin).Except(Linkler(kutu.Text)).ToList();
        if (yeni.Count == 0) { ozet.Text = "Yeni bir link bulamadım."; return; }
        kutu.Text = (kutu.Text.TrimEnd() + "\r\n" + string.Join("\r\n", yeni)).TrimStart(); kutu.CaretIndex = kutu.Text.Length; ozet.Text = yeni.Count + " link eklendi.";
    }

    void Yapistir()
    {
        try { Ekle(Clipboard.ContainsText() ? Clipboard.GetText() : ""); } catch (Exception) { ozet.Text = "Pano şu an meşgul, yeniden dene."; }
    }

    void KlasorSec()
    {
        using (var d = new F.FolderBrowserDialog { SelectedPath = klasor, Description = "İndirilenler nereye kaydedilsin?" })
            if (d.ShowDialog() == F.DialogResult.OK) { klasor = d.SelectedPath; KlasorYaz(); }
    }

    static string Bul(string exe)
    {
        var yollar = new List<string> { AppDomain.CurrentDomain.BaseDirectory };
        foreach (var h in new[] { EnvironmentVariableTarget.Process, EnvironmentVariableTarget.User, EnvironmentVariableTarget.Machine })
            yollar.AddRange((Environment.GetEnvironmentVariable("PATH", h) ?? "").Split(';'));
        var yerel = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var py = Path.Combine(yerel, "Programs", "Python");
        if (Directory.Exists(py)) yollar.AddRange(Directory.GetDirectories(py).Select(x => Path.Combine(x, "Scripts")));
        yollar.Add(Path.Combine(yerel, "Microsoft", "WinGet", "Links"));
        foreach (var y in yollar)
            try { var p = Path.Combine(Environment.ExpandEnvironmentVariables(y.Trim().Trim('"')), exe); if (y.Trim() != "" && File.Exists(p)) return p; } catch (ArgumentException) { }
        return null;
    }

    async void Baslat()
    {
        var l = Linkler(kutu.Text);
        if (l.Count == 0) { ozet.Text = "Önce kutuya en az bir link yapıştır."; kutu.Focus(); return; }
        string yt = Bul("yt-dlp.exe"), ff = Bul("ffmpeg.exe");
        if (yt == null || ff == null) { ozet.Text = (yt == null ? "yt-dlp" : "ffmpeg") + " bu bilgisayarda bulunamadı, indirme başlatılamıyor."; return; }
        try { Directory.CreateDirectory(klasor); } catch (Exception e) { ozet.Text = "Klasör açılamadı: " + e.Message; return; }
        durduruldu = false; indir.Visibility = Visibility.Collapsed; dur.Visibility = Visibility.Visible; bos.Visibility = Visibility.Collapsed; kalite.IsEnabled = turKutu.IsEnabled = false; bool video = mp4;
        liste.Children.Clear();
        var s = l.Select(x => new Satir(x)).ToList(); s.ForEach(x => { liste.Children.Add(x); if (liste.Children.Count < 12) Tema.Belir(x, 0, 10 + liste.Children.Count * 5); });
        var kalan = kbps; int tamam = 0; var hedef = klasor;
        for (int i = 0; i < s.Count && !durduruldu; i++)
        {
            ozet.Text = (i + 1) + " / " + s.Count + " indiriliyor"; s[i].BringIntoView();
            string hata = null;
            // YouTube ara sıra 403 veriyor, tekrar denemek çoğu zaman çözüyor.
            for (int d = 1; d <= 3 && !durduruldu; d++)
            {
                s[i].Oran(0); s[i].Durum(d == 1 ? "Hazırlanıyor" : "Olmadı, yeniden deneniyor (" + (d - 1) + "/2)", Tema.Soluk);
                try { hata = await Indir(s[i], yt, ff, kalan, hedef, video); } catch (Exception e) { hata = e.Message; }
                if (hata == null) break;
                if (d < 3 && !durduruldu) await Task.Delay(3000 * d);
            }
            if (hata == null && s[i].Bitti) { tamam++; s[i].Oran(1); s[i].Durum("İndirildi", Tema.Tamam); }
            else if (!durduruldu) { s[i].Oran(0); s[i].Durum(hata, Tema.Hata); }
        }
        foreach (var x in s.Where(x => !x.Bitti && durduruldu)) { x.Oran(0); x.Durum("Durduruldu", Tema.Soluk); }
        ozet.Text = tamam + " / " + s.Count + " indirildi" + (durduruldu ? ", kalanı durduruldu" : "");
        if (tamam == s.Count) kutu.Clear();
        else kutu.Text = string.Join("\r\n", s.Where(x => !x.Bitti).Select(x => x.Link));
        dur.Visibility = Visibility.Collapsed; indir.Visibility = Visibility.Visible; kalite.IsEnabled = turKutu.IsEnabled = true;
    }

    async Task<string> Indir(Satir s, string yt, string ff, string kbps, string hedef, bool video)
    {
        s.Video = video; var tur = video ? new[] { "-f", "bv*+ba/b", "-S", "res:" + kbps + ",vcodec:h264,acodec:m4a", "--merge-output-format", "mp4" } : new[] { "-f", "bestaudio/best", "-x", "--audio-format", "mp3", "--audio-quality", kbps + "K" };
        var a = tur.Concat(new[] { "--ignore-config", "--no-playlist", "--no-warnings", "--progress", "--newline", "--encoding", "utf-8", "--js-runtimes", "node", "--ffmpeg-location", ff, "--progress-template", "download:ILER|%(progress._percent_str)s", "--print", "before_dl:BASLIK|%(title)s", "--print", "after_move:SON|%(filepath)s",
            "-o", Path.Combine(hedef.Replace("%", "%%"), "%(title)s.%(ext)s"), "--", s.Link });
        var b = new ProcessStartInfo(yt, string.Join(" ", a.Select(x => "\"" + x + "\""))) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        b.EnvironmentVariables["PYTHONUTF8"] = "1"; b.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
        string hata = null; s.Dosya = null;
        using (var p = new Process { StartInfo = b, EnableRaisingEvents = true })
        {
            p.OutputDataReceived += (o, e) => { if (e.Data != null) Dispatcher.BeginInvoke(new Action(() => Isle(s, e.Data))); };
            p.ErrorDataReceived += (o, e) => { if (e.Data != null && e.Data.StartsWith("ERROR:")) hata = e.Data; };
            p.Start(); surec = p; p.BeginOutputReadLine(); p.BeginErrorReadLine();
            await Task.Run(() => p.WaitForExit());
            surec = null;
            await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Background);
            if (p.ExitCode == 0 && s.Dosya != null) { s.Bitti = true; return null; }
        }
        return Anlasilir(hata);
    }

    static void Isle(Satir s, string x)
    {
        if (x.StartsWith("BASLIK|")) s.Ad(x.Substring(7));
        else if (x.StartsWith("SON|")) s.Dosya = x.Substring(4);
        else if (x.StartsWith("ILER|"))
        {
            double y; if (!double.TryParse(x.Substring(5).Trim().TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out y)) return;
            s.Oran(y / 100 * 0.95); s.Durum(y >= 100 ? (s.Video ? "Birleştiriliyor" : "MP3'e çevriliyor") : "İndiriliyor, %" + (int)y, Tema.Soluk);
        }
    }

    static string Anlasilir(string h)
    {
        if (h == null) return "İndirilemedi. Linki kontrol edip yeniden dene.";
        if (h.Contains("login") || h.Contains("cookies") && !h.Contains("not a bot")) return "Site bu video için giriş istiyor, indirilemedi.";
        if (h.Contains("not a bot")) return "YouTube bot kontrolü istedi. Biraz bekleyip yeniden dene.";
        if (h.Contains("Private video")) return "Bu video gizli.";
        if (h.Contains("unavailable") || h.Contains("not available")) return "Bu video kaldırılmış ya da ülkende açık değil.";
        if (h.Contains("Unsupported URL") || h.Contains("is not a valid URL")) return "Bu link tanınmadı.";
        if (h.Contains("getaddrinfo") || h.Contains("Failed to resolve")) return "İnternete bağlanılamadı.";
        return "İndirilemedi: " + Regex.Replace(h.Substring(6), @"\s+", " ").Trim();
    }

    void Durdur()
    {
        durduruldu = true; var p = surec; if (p == null) return;
        // yt-dlp kendi altında python ve ffmpeg çalıştırıyor, hepsi birlikte kapanmalı.
        try { Process.Start(new ProcessStartInfo("taskkill", "/T /F /PID " + p.Id) { CreateNoWindow = true, UseShellExecute = false }); } catch (InvalidOperationException) { }
    }

    // Geliştirme: verilen linki gerçekten indirir ve pencereyi resme çizer.
    public async Task Dene(string link, string cikti)
    {
        if (cikti.EndsWith("mp4")) { mp4 = true; KaliteKur(); kbps = "720"; }
        klasor = cikti; KlasorYaz(); kutu.Text = link; var w = Tema.Kabin(this, "MP3"); w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = -9000; w.Show(); Baslat();
        while (dur.Visibility == Visibility.Visible) await Task.Delay(200);
        kutu.Text = link; await Task.Delay(300);
        var c = (FrameworkElement)Content; var r = new RenderTargetBitmap((int)ActualWidth, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32); r.Render(this);
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(Path.Combine(cikti, "mp3.png"))) e.Save(f);
        File.WriteAllLines(Path.Combine(cikti, "sonuc.txt"), new[] { ozet.Text }.Concat(liste.Children.Cast<Satir>().Select(x => x.Bitti + " | " + x.Dosya)));
        Application.Current.Shutdown();
    }
}

}

#if !ADA && !ALET
static class Program
{
    [STAThread]
    static void Main(string[] a)
    {
        var u = new Application(); Tema.Uygula(u); bool dene = a.Length == 3 && a[0] == "--dene"; if (!dene && Tema.Acikse()) return;
        u.Startup += async delegate
        {
            var p = new Mp3Uyg.Pencere(); if (dene) { await p.Dene(a[1], a[2]); return; }
            var w = Tema.Kabin(p, "MP3 İndirici"); Tema.Pencere(w, false);
            w.Closing += (o, e) => { if (p.Mesgul) { if (MessageBox.Show(w, "İndirme sürüyor. Durdurup kapatayım mı?", w.Title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes) p.Birak(); else e.Cancel = true; } }; w.Show();
        };
        u.Run();
    }
}
#endif
