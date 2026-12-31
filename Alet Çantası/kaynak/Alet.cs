// Alet Çantası: PDF, resim ve video işleri için arayüz. Dosyalar bilgisayardan çıkmaz.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

#if !ADA
[assembly: AssemblyTitle("Alet Çantası")]
[assembly: AssemblyProduct("Alet Çantası")]
[assembly: AssemblyVersion("1.0.0.0")]
#endif

namespace AletUyg
{
class Hata : Exception { public Hata(string m) : base(m) { } }

// alet.py'yi çalıştırır, satır satır gelen sonucu iletir.
class Isci
{
    static string betik; Process p; bool iptal;
    public Action<string, string> Satir;

    static string Python()
    {
        var kok = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Python");
        if (Directory.Exists(kok))
            foreach (var k in Directory.GetDirectories(kok, "Python3*").OrderByDescending(x => x)) { var y = Path.Combine(k, "python.exe"); if (File.Exists(y)) return y; }
        throw new Hata("Python bu bilgisayarda bulunamadı. Alet Çantası onsuz çalışmıyor.");
    }

    public async Task Calistir(string is_, IEnumerable<string> dosyalar, object secenek)
    {
        if (betik == null)
        {
            var k = Path.Combine(Path.GetTempPath(), "AletCantasi-" + Process.GetCurrentProcess().Id); Directory.CreateDirectory(k);
            var y = Path.Combine(k, "alet.py");
            using (var a = Assembly.GetExecutingAssembly().GetManifestResourceStream("alet.py")) using (var b = File.Create(y)) a.CopyTo(b);
            betik = y;
        }
        string hata = null; var ui = Application.Current.Dispatcher;
        var s = new ProcessStartInfo(Python(), "-X utf8 -I \"" + betik + "\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        using (p = new Process { StartInfo = s })
        {
            p.OutputDataReceived += (o, e) =>
            {
                if (e.Data == null) return; int i = e.Data.IndexOf('|'); if (i < 0) return;
                string t = e.Data.Substring(0, i), d = e.Data.Substring(i + 1);
                if (t == "HATA") hata = d; else ui.BeginInvoke(new Action(() => { if (Satir != null) Satir(t, d); }));
            };
            var son = ""; p.ErrorDataReceived += (o, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) son = e.Data; };
            p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
            // Şifreler komut satırında görünmesin diye iş stdin'den gidiyor.
            var j = Encoding.UTF8.GetBytes(new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(new { @is = is_, dosyalar = dosyalar.ToArray(), secenek }));
            p.StandardInput.BaseStream.Write(j, 0, j.Length); p.StandardInput.Close();
            await Task.Run(() => p.WaitForExit());
            await ui.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Background);
            if (iptal) throw new OperationCanceledException();
            if (hata != null) throw new Hata(hata);
            if (p.ExitCode != 0) throw new Hata("İşlem yarıda kaldı: " + son);
        }
        p = null;
    }

    public void Durdur()
    {
        iptal = true; var q = p; if (q == null) return;
        try { Process.Start(new ProcessStartInfo("taskkill", "/T /F /PID " + q.Id) { CreateNoWindow = true, UseShellExecute = false }); } catch (InvalidOperationException) { }
    }

    public static void Temizle() { try { if (betik != null) Directory.Delete(Path.GetDirectoryName(betik), true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
}

// Word, Excel ve PowerPoint'e görünmeden iş yaptırır.
static class Ofis
{
    static Task Sta(Action a)
    {
        var t = new TaskCompletionSource<bool>();
        var i = new Thread(() => { try { a(); t.SetResult(true); } catch (Exception e) { t.SetException(e); } });
        i.SetApartmentState(ApartmentState.STA); i.IsBackground = true; i.Start(); return t.Task;
    }

    static dynamic Ac(string ad)
    {
        var t = Type.GetTypeFromProgID(ad + ".Application"); if (t == null) throw new Hata(ad + " bu bilgisayarda kurulu değil.");
        return Activator.CreateInstance(t);
    }

    static Hata Cevir(string d, COMException e) { return new Hata(Path.GetFileName(d) + " açılamadı. Dosya bozuk, şifreli ya da başka yerde açık olabilir."); }

    public static Task Pdf(string d, string hedef)
    {
        return Sta(() =>
        {
            var u = Path.GetExtension(d).ToLowerInvariant(); dynamic a = null;
            try
            {
                if (u.StartsWith(".xls"))
                {
                    a = Ac("Excel"); a.DisplayAlerts = false; a.AutomationSecurity = 3;
                    dynamic k = a.Workbooks.Open(d, 0, true, Type.Missing, "-"); try { k.ExportAsFixedFormat(0, hedef); } finally { k.Close(false); }
                }
                else if (u.StartsWith(".ppt"))
                {
                    a = Ac("PowerPoint"); a.AutomationSecurity = 3;
                    dynamic k = a.Presentations.Open(d, -1, 0, 0); try { k.SaveAs(hedef, 32); } finally { k.Close(); }
                }
                else
                {
                    a = Ac("Word"); a.DisplayAlerts = 0; a.AutomationSecurity = 3;
                    dynamic k = a.Documents.Open(d, false, true, false, "-"); try { k.ExportAsFixedFormat(hedef, 17); } finally { k.Close(0); }
                }
            }
            catch (COMException e) { throw Cevir(d, e); }
            finally { Kapat(a, u.StartsWith(".ppt")); }
        });
    }

    public static Task Word(string d, string hedef)
    {
        return Sta(() =>
        {
            dynamic a = null;
            try { a = Ac("Word"); a.DisplayAlerts = 0; a.AutomationSecurity = 3; dynamic k = a.Documents.Open(d, false, true, false); try { k.SaveAs2(hedef, 16); } finally { k.Close(0); } }
            catch (COMException e) { throw Cevir(d, e); }
            finally { Kapat(a, false); }
        });
    }

    static void Kapat(dynamic a, bool sunum)
    {
        if (a == null) return;
        // PowerPoint tek kopya çalışır: kullanıcının açık sunumu varsa kapatma.
        // Quit sırasında program kapandığı için bağlantı kopabiliyor, dosya o an çoktan hazır.
        try { if (!sunum || a.Presentations.Count == 0) a.Quit(); } catch (Exception) { }
        try { Marshal.FinalReleaseComObject(a); } catch (Exception) { }
    }
}

class Ek { public string Tur, Metin, Renk, Yol; public double X, Y, W, H, Boy; }

class Sayfa
{
    public string Dosya, Resim; public int No, Don; public double En, Boy; public List<Ek> Ekler = new List<Ek>();
}

abstract class Bolum : DockPanel
{
    protected Isci isci; protected readonly ProgressBar cubuk; protected readonly TextBlock durum; protected readonly Button git, dur; protected readonly StackPanel sonuc = new StackPanel();
    protected readonly DockPanel alt = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
    public bool Mesgul { get { return isci != null; } }
    public void Kes() { if (isci != null) isci.Durdur(); }

    protected Bolum(string ad, string aciklama, string dugme)
    {
        Margin = new Thickness(36, 20, 36, 28);
        var b = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };
        var t = Tema.Yaz(ad, 26, Tema.Yazi); t.FontWeight = FontWeights.SemiBold; b.Children.Add(t);
        var a = Tema.Yaz(aciklama, 13.5, Tema.Soluk); a.Margin = new Thickness(0, 4, 0, 0); b.Children.Add(a); SetDock(b, Dock.Top); Children.Add(b);
        var son = new StackPanel(); SetDock(son, Dock.Bottom);
        cubuk = new ProgressBar { Maximum = 1, Height = 4, Background = Tema.Cizgi, Foreground = Tema.Vurgu, BorderThickness = new Thickness(0), Visibility = Visibility.Hidden };
        git = Tema.AnaDugme(dugme, Baslat); dur = Tema.Dugme("Durdur", delegate { if (isci != null) isci.Durdur(); }); dur.Padding = new Thickness(18, 9, 18, 9); dur.Visibility = Visibility.Collapsed;
        var sag = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0) }; sag.Children.Add(git); sag.Children.Add(dur); SetDock(sag, Dock.Right); alt.Children.Add(sag);
        durum = Tema.Yaz("", 13.5, Tema.Soluk); AutomationProperties.SetLiveSetting(durum, AutomationLiveSetting.Polite); alt.Children.Add(durum);
        son.Children.Add(cubuk); son.Children.Add(alt); son.Children.Add(sonuc); Children.Add(son);
    }

    protected abstract Task Is(Isci i);

    protected async void Baslat() { await Yurut(Is, "Bitti"); }

    protected async Task<bool> Yurut(Func<Isci, Task> is_, string bitti)
    {
        if (isci != null) return false;
        isci = new Isci(); var notlar = new List<string>(); sonuc.Children.Clear();
        isci.Satir = (t, d) =>
        {
            if (t == "ILER") cubuk.Value = double.Parse(d, CultureInfo.InvariantCulture);
            else if (t == "NOT") notlar.Add(d);
            else if (t == "CIKTI") Cikti(d);
            else Ozel(t, d);
        };
        git.Visibility = Visibility.Collapsed; dur.Visibility = Visibility.Visible; cubuk.Value = 0; cubuk.Visibility = Visibility.Visible; durum.Foreground = Tema.Soluk; durum.Text = "Çalışıyor…";
        try { await is_(isci); durum.Foreground = Tema.Tamam; durum.Text = notlar.Count > 0 ? string.Join("\n", notlar) : bitti; return true; }
        catch (OperationCanceledException) { durum.Text = "Durduruldu"; }
        catch (Exception e) { durum.Foreground = Tema.Hata; durum.Text = e is Hata ? e.Message : "Olmadı: " + e.Message; }
        finally { isci = null; git.Visibility = Visibility.Visible; dur.Visibility = Visibility.Collapsed; cubuk.Visibility = Visibility.Hidden; }
        return false;
    }

    protected virtual void Ozel(string tur, string deger) { }

    protected void Cikti(string yol)
    {
        if (sonuc.Children.Count >= 4) return;
        var s = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        var g = Tema.Dugme("Klasörde göster", delegate { Process.Start("explorer.exe", "/select,\"" + yol + "\""); }); g.Margin = new Thickness(6, 0, 0, 0);
        var a = Tema.Dugme("Aç", delegate { try { Process.Start(yol); } catch (Exception e) { durum.Text = "Açılamadı: " + e.Message; } }); a.Margin = new Thickness(10, 0, 0, 0);
        SetDock(g, Dock.Right); SetDock(a, Dock.Right); s.Children.Add(g); s.Children.Add(a);
        var t = Tema.Yaz(Path.GetFileName(yol), 13.5, Tema.Yazi); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; t.ToolTip = yol; s.Children.Add(t); sonuc.Children.Add(s);
    }

    public static string Bos(string yol)
    {
        var a = yol; for (int n = 2; File.Exists(a) || Directory.Exists(a); n++) a = Path.Combine(Path.GetDirectoryName(yol), Path.GetFileNameWithoutExtension(yol) + " (" + n + ")" + Path.GetExtension(yol)); return a;
    }

    public virtual void Birak(string[] d) { }

    protected static StackPanel Birakma(TextBlock yazi)
    {
        var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }; var i = Tema.Ikon("\uE898", 26); i.Foreground = Tema.Soluk;
        p.Children.Add(new Border { Width = 64, Height = 64, CornerRadius = new CornerRadius(32), Background = Tema.B("#42464B"), Child = i, Margin = new Thickness(0, 0, 0, 14), HorizontalAlignment = HorizontalAlignment.Center }); p.Children.Add(yazi); return p;
    }
}

// Dosya bırak, seçenekleri seç, başlat: basit araçların hepsi bu.
class Arac : Bolum
{
    readonly string is_; readonly string[] uzanti; readonly Dictionary<string, Func<object>> secenek = new Dictionary<string, Func<object>>();
    readonly StackPanel ayar = new StackPanel(), liste = new StackPanel(); readonly List<string> dosyalar = new List<string>(); readonly TextBlock bos; readonly StackPanel bosluk;
    public Func<Isci, List<string>, Dictionary<string, object>, Task> OzelIs;

    public Arac(string ad, string aciklama, string dugme, string is_, string uzantilar) : base(ad, aciklama, dugme)
    {
        this.is_ = is_; uzanti = uzantilar == null ? null : uzantilar.Split(' ').Select(x => "." + x).ToArray();
        ayar.Margin = new Thickness(0, uzanti == null ? 0 : 16, 0, 0);
        if (uzanti == null) { ayar.VerticalAlignment = VerticalAlignment.Top; Children.Add(ayar); return; }
        SetDock(ayar, Dock.Bottom); Children.Add(ayar);
        bos = Tema.Yaz("Dosyaları buraya sürükle ya da tıklayıp seç", 15, Tema.Soluk); bos.HorizontalAlignment = HorizontalAlignment.Center; bosluk = Birakma(bos);
        var g = new Grid(); g.Children.Add(new ScrollViewer { Content = liste, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }); g.Children.Add(bosluk);
        var k = new Border { Background = Tema.Yuzey, CornerRadius = new CornerRadius(20), Padding = new Thickness(18, 16, 14, 16), Child = g, Cursor = Cursors.Hand, MinHeight = 90, Focusable = true };
        AutomationProperties.SetName(k, "Dosya seç"); k.MouseLeftButtonUp += delegate { Sec(); }; k.KeyDown += (o, e) => { if (e.Key == Key.Enter || e.Key == Key.Space) { e.Handled = true; Sec(); } };
        Children.Add(k);
    }

    void Satir(string ad, UIElement e)
    {
        var s = new DockPanel { Margin = new Thickness(0, 0, 0, 10) }; var t = Tema.Yaz(ad, 13.5, Tema.Soluk); t.Width = 150; SetDock(t, Dock.Left); s.Children.Add(t); s.Children.Add(e); ayar.Children.Add(s);
    }

    public Arac Secim(string anahtar, string ad, string ilk, params string[] d)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal }; var grup = ad + is_ + anahtar; string deger = ilk;
        foreach (var x in d) { var q = x; var r = new RadioButton { Content = x, GroupName = grup, IsChecked = x == ilk }; AutomationProperties.SetName(r, ad + ": " + x); r.Checked += delegate { deger = q; }; p.Children.Add(r); }
        Satir(ad, new Border { Background = Tema.Yuzey, CornerRadius = new CornerRadius(12), Padding = new Thickness(3), Child = p, HorizontalAlignment = HorizontalAlignment.Left }); secenek[anahtar] = () => deger; return this;
    }

    public Arac Metin(string anahtar, string ad, double en, bool cok)
    {
        var t = new TextBox { BorderThickness = new Thickness(1), AcceptsReturn = cok, TextWrapping = cok ? TextWrapping.Wrap : TextWrapping.NoWrap, HorizontalAlignment = en > 0 ? HorizontalAlignment.Left : HorizontalAlignment.Stretch }; if (en > 0) t.Width = en; if (cok) t.Height = 110;
        AutomationProperties.SetName(t, ad); Satir(ad, t); secenek[anahtar] = () => t.Text; return this;
    }

    public Arac Sabit(string anahtar, string deger) { secenek[anahtar] = () => deger; return this; }

    public Arac Isaret(string anahtar, string ad)
    {
        var c = new CheckBox { Content = ad, Margin = new Thickness(0, 2, 0, 10) }; ayar.Children.Add(c); secenek[anahtar] = () => c.IsChecked == true; return this;
    }

    void Sec()
    {
        if (Mesgul) return;
        var d = new OpenFileDialog { Multiselect = true, Filter = "Uygun dosyalar|" + string.Join(";", uzanti.Select(x => "*" + x)) }; if (d.ShowDialog() == true) Birak(d.FileNames);
    }

    public override void Birak(string[] d)
    {
        if (uzanti == null || Mesgul) return;
        var y = d.Where(x => File.Exists(x) && uzanti.Contains(Path.GetExtension(x).ToLowerInvariant())).ToList();
        foreach (var x in y.Except(dosyalar).ToList()) Ekle(x);
        durum.Foreground = Tema.Soluk; durum.Text = y.Count < d.Length ? "Bu araca uymayan " + (d.Length - y.Count) + " dosya eklenmedi." : "";
        bosluk.Visibility = dosyalar.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    void Ekle(string yol)
    {
        dosyalar.Add(yol); var s = new DockPanel(); var x = Tema.IkonDugme("\uE711", Path.GetFileName(yol) + " dosyasını çıkar", 10, null_); SetDock(x, Dock.Right); s.Children.Add(x);
        x.Click += delegate { if (Mesgul) return; dosyalar.Remove(yol); liste.Children.Remove(s); bosluk.Visibility = dosyalar.Count > 0 ? Visibility.Collapsed : Visibility.Visible; };
        var t = Tema.Yaz(Path.GetFileName(yol), 14, Tema.Yazi); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; t.ToolTip = yol; s.Children.Add(t); liste.Children.Add(s);
    }

    static void null_() { }

    protected override async Task Is(Isci i)
    {
        if (uzanti != null && dosyalar.Count == 0) throw new Hata("Önce bir dosya ekle.");
        var o = secenek.ToDictionary(x => x.Key, x => x.Value());
        if (OzelIs != null) await OzelIs(i, dosyalar.ToList(), o); else await i.Calistir(is_, dosyalar, o);
    }

    public Task Dene(string[] d) { Birak(d); return Yurut(Is, "Bitti"); }
}

// PDF sayfalarını sırala, döndür, sil, birleştir; sayfanın üstüne yaz.
class Duzenle : Bolum
{
    readonly ListBox kutu; readonly TextBlock bos; readonly StackPanel bosluk; readonly Grid govde = new Grid(); readonly StackPanel arac = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
    readonly List<Sayfa> sayfalar = new List<Sayfa>(); readonly string gecici = Path.Combine(Path.GetTempPath(), "AletCantasi-sayfalar-" + Process.GetCurrentProcess().Id);
    string ilk, yuklenen; int no; Point bas; bool degisti;
    public bool Kaydedilmedi { get { return degisti; } }

    public Duzenle() : base("PDF düzenle", "Sayfaları sürükleyip sırala, döndür ya da sil. Üstüne yazmak için sayfaya çift tıkla.", "PDF olarak kaydet")
    {
        Action<string, string, Action> d = (k, ad, a) => { var b = Tema.Dugme("", a); var p = new StackPanel { Orientation = Orientation.Horizontal }; p.Children.Add(Tema.Ikon(k, 14)); var t = Tema.Yaz(ad, 13, Tema.Yazi); t.Margin = new Thickness(7, 0, 0, 0); p.Children.Add(t); b.Content = p; b.Margin = new Thickness(0, 0, 6, 0); AutomationProperties.SetName(b, ad); arac.Children.Add(b); };
        d("\uE710", "PDF ekle", Sec); d("\uE70F", "Üstüne yaz", delegate { if (kutu.SelectedIndex >= 0) SayfaAc(kutu.SelectedIndex); else Uyar(); }); d("\uE7AD", "Döndür", Dondur); d("\uE76B", "Öne al", delegate { Kaydir(-1); }); d("\uE76C", "Arkaya al", delegate { Kaydir(1); }); d("\uE74D", "Sil", Sil);
        var c = new DockPanel(); SetDock(arac, Dock.Top); c.Children.Add(arac);
        kutu = new ListBox { Background = Brushes.Transparent, Margin = new Thickness(6), BorderThickness = new Thickness(0), SelectionMode = SelectionMode.Extended, Padding = new Thickness(8), AllowDrop = true };
        AutomationProperties.SetName(kutu, "Sayfalar"); ScrollViewer.SetHorizontalScrollBarVisibility(kutu, ScrollBarVisibility.Disabled);
        kutu.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(WrapPanel)));
        bos = Tema.Yaz("PDF'i buraya sürükle ya da tıklayıp seç", 15, Tema.Soluk); bos.HorizontalAlignment = HorizontalAlignment.Center; bos.Cursor = Cursors.Hand; bosluk = Birakma(bos); bosluk.Cursor = Cursors.Hand; bosluk.Background = Brushes.Transparent; bosluk.MouseLeftButtonUp += delegate { Sec(); };
        var g = new Grid(); g.Children.Add(new Border { Background = Tema.Yuzey, CornerRadius = new CornerRadius(20) }); g.Children.Add(kutu); g.Children.Add(bosluk); c.Children.Add(g); govde.Children.Add(c); Children.Add(govde);
        kutu.KeyDown += (o, e) => { if (e.Key == Key.Delete) Sil(); if (e.Key == Key.Enter && kutu.SelectedIndex >= 0) SayfaAc(kutu.SelectedIndex); };
        kutu.PreviewMouseLeftButtonDown += (o, e) => bas = e.GetPosition(null);
        kutu.PreviewMouseMove += (o, e) =>
        {
            if (e.LeftButton != MouseButtonState.Pressed || Mesgul || kutu.SelectedItems.Count == 0 || Altindaki(e.GetPosition(kutu)) < 0) return;
            var p = e.GetPosition(null) - bas; if (Math.Abs(p.X) + Math.Abs(p.Y) < 12) return;
            DragDrop.DoDragDrop(kutu, new DataObject("AletSayfa", true), DragDropEffects.Move);
        };
        kutu.Drop += (o, e) => { if (!e.Data.GetDataPresent("AletSayfa")) return; e.Handled = true; int h = Altindaki(e.GetPosition(kutu)); Tasi(h < 0 ? sayfalar.Count : h); };
    }

    void Uyar() { durum.Foreground = Tema.Soluk; durum.Text = "Önce bir sayfa seç."; }

    int Altindaki(Point p)
    {
        var e = kutu.InputHitTest(p) as DependencyObject; while (e != null && !(e is ListBoxItem)) e = e is Visual ? VisualTreeHelper.GetParent(e) : null; return e == null ? -1 : kutu.Items.IndexOf(e);
    }

    void Sec() { if (Mesgul) return; var d = new OpenFileDialog { Multiselect = true, Filter = "PDF|*.pdf" }; if (d.ShowDialog() == true) Birak(d.FileNames); }

    public override async void Birak(string[] d) { await Yukle(d); }

    public async Task Yukle(string[] d)
    {
        var y = d.Where(x => File.Exists(x) && x.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)).ToArray(); if (y.Length == 0 || Mesgul) return;
        foreach (var f in y)
        {
            yuklenen = f; if (ilk == null) ilk = f; else degisti = true;
            var k = Path.Combine(gecici, (no++).ToString()); Directory.CreateDirectory(k);
            if (!await Yurut(i => i.Calistir("onizle", new[] { f }, new { klasor = k }), "")) break;
        }
        if (sayfalar.Count == 0) ilk = null;
        bosluk.Visibility = sayfalar.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    protected override void Ozel(string t, string d)
    {
        if (t != "SAYFA") return; var p = d.Split('|'); var c = CultureInfo.InvariantCulture;
        var s = new Sayfa { Dosya = yuklenen, No = int.Parse(p[0]), Resim = p[1], En = double.Parse(p[2], c), Boy = double.Parse(p[3], c) };
        sayfalar.Add(s); kutu.Items.Add(new ListBoxItem { Content = Kucuk(s), Margin = new Thickness(4), Padding = new Thickness(8), Foreground = Tema.Yazi, Cursor = Cursors.Hand }); Numarala(); bosluk.Visibility = Visibility.Collapsed;
        var i = (ListBoxItem)kutu.Items[kutu.Items.Count - 1]; i.MouseDoubleClick += delegate { SayfaAc(kutu.Items.IndexOf(i)); };
    }

    static BitmapImage Oku(string yol) { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(yol); b.EndInit(); b.Freeze(); return b; }

    static StackPanel Kucuk(Sayfa s)
    {
        var p = new StackPanel { Width = 150 }; p.Children.Add(new Grid { Height = 170, Children = { new Image { Source = Oku(s.Resim), Stretch = Stretch.Uniform, LayoutTransform = new RotateTransform(s.Don) } } });
        var t = Tema.Yaz("", 12.5, Tema.Soluk); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 6, 0, 0); p.Children.Add(t); return p;
    }

    void Numarala()
    {
        for (int i = 0; i < sayfalar.Count; i++)
        {
            var o = (ListBoxItem)kutu.Items[i]; ((TextBlock)((StackPanel)o.Content).Children[1]).Text = (i + 1) + (sayfalar[i].Ekler.Count > 0 ? ", düzenlendi" : ""); AutomationProperties.SetName(o, "Sayfa " + (i + 1));
        }
    }

    List<int> Secili() { return kutu.SelectedItems.Cast<object>().Select(x => kutu.Items.IndexOf(x)).OrderBy(x => x).ToList(); }

    void Dondur()
    {
        if (Mesgul) return; var l = Secili(); if (l.Count == 0) { Uyar(); return; }
        foreach (var i in l) { sayfalar[i].Don = (sayfalar[i].Don + 90) % 360; ((ListBoxItem)kutu.Items[i]).Content = Kucuk(sayfalar[i]); }
        degisti = true; Numarala();
    }

    void Sil()
    {
        if (Mesgul) return; var l = Secili(); if (l.Count == 0) { Uyar(); return; }
        for (int k = l.Count - 1; k >= 0; k--) { sayfalar.RemoveAt(l[k]); kutu.Items.RemoveAt(l[k]); }
        degisti = sayfalar.Count > 0; if (sayfalar.Count == 0) { ilk = null; bosluk.Visibility = Visibility.Visible; } Numarala();
    }

    void Kaydir(int y)
    {
        var l = Secili(); if (l.Count == 0) { Uyar(); return; }
        if (y < 0 ? l[0] > 0 : l[l.Count - 1] < sayfalar.Count - 1) Tasi(y < 0 ? l[0] - 1 : l[l.Count - 1] + 2);
    }

    // Seçili sayfaları, şu an "hedef" sırasında duran sayfanın önüne koyar.
    void Tasi(int hedef)
    {
        if (Mesgul) return; var l = Secili(); if (l.Count == 0) return;
        var s = l.Select(i => sayfalar[i]).ToList(); var o = l.Select(i => kutu.Items[i]).ToList(); int k = hedef - l.Count(i => i < hedef);
        for (int i = l.Count - 1; i >= 0; i--) { sayfalar.RemoveAt(l[i]); kutu.Items.RemoveAt(l[i]); }
        for (int i = 0; i < s.Count; i++) { sayfalar.Insert(k + i, s[i]); kutu.Items.Insert(k + i, o[i]); }
        kutu.SelectedItems.Clear(); foreach (var x in o) kutu.SelectedItems.Add(x); degisti = true; Numarala();
    }

    async void SayfaAc(int i)
    {
        if (Mesgul) return; var s = sayfalar[i]; var y = Path.Combine(gecici, "buyuk" + no++ + ".png");
        if (!await Yurut(x => x.Calistir("sayfa", new[] { s.Dosya }, new { no = s.No, hedef = y }), "")) return;
        sonuc.Children.Clear(); alt.Visibility = Visibility.Collapsed;
        var c = new Cizim(s, Oku(y)); govde.Children[0].Visibility = Visibility.Collapsed; govde.Children.Add(c);
        c.Bitti += e => { if (e) degisti = true; govde.Children.Remove(c); govde.Children[0].Visibility = Visibility.Visible; alt.Visibility = Visibility.Visible; Numarala(); };
    }

    protected override async Task Is(Isci i)
    {
        if (sayfalar.Count == 0) throw new Hata("Önce bir PDF ekle.");
        var d = new SaveFileDialog { Filter = "PDF|*.pdf", InitialDirectory = Path.GetDirectoryName(ilk), FileName = Path.GetFileName(Bos(Path.Combine(Path.GetDirectoryName(ilk), Path.GetFileNameWithoutExtension(ilk) + " (düzenlenmiş).pdf"))) };
        if (d.ShowDialog() != true) throw new OperationCanceledException();
        await Yaz(i, d.FileName);
    }

    async Task Yaz(Isci i, string hedef)
    {
        await i.Calistir("birlestir", new string[0], new { hedef, sayfalar = sayfalar.Select(s => new { dosya = s.Dosya, no = s.No, don = s.Don, ekler = s.Ekler.Select(e => new { tur = e.Tur, x = e.X, y = e.Y, w = e.W, h = e.H, metin = e.Metin, boy = e.Boy, renk = e.Renk, yol = e.Yol }) }) });
        degisti = false;
    }

    public async Task Dene(string f, string hedef)
    {
        await Yukle(new[] { f }); kutu.SelectedIndex = 0; Kaydir(1); Dondur();
        sayfalar[0].Ekler.Add(new Ek { Tur = "yazi", X = 60, Y = 60, Metin = "Türkçe yazı: ğüşıöç İ", Boy = 20, Renk = "#C62828" }); sayfalar[0].Ekler.Add(new Ek { Tur = "vurgu", X = 60, Y = 60, W = 220, H = 28 }); Numarala();
        await Yurut(i => Yaz(i, hedef), "Kaydedildi");
    }

    public void Temizle() { try { if (Directory.Exists(gecici)) Directory.Delete(gecici, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
}

// Tek sayfanın üstüne yazı, vurgu, silme ve resim koyar.
class Cizim : DockPanel
{
    readonly Sayfa s; readonly Canvas c; readonly double k; string mod = "yazi", renk = "#111111", resim; double boy = 14; Point bas; System.Windows.Shapes.Rectangle cer; TextBox yazan; readonly TextBlock ip; readonly List<Ek> once;
    public event Action<bool> Bitti;

    public Cizim(Sayfa s, BitmapImage r)
    {
        this.s = s; once = s.Ekler.ToList(); double en = 820; k = en / s.En;
        var u = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) }; SetDock(u, Dock.Top);
        ip = Tema.Yaz("", 13, Tema.Soluk); ip.Margin = new Thickness(0, 0, 0, 10); SetDock(ip, Dock.Top);
        var m = Grup(); Mod(m, "Yazı", "yazi", "Yazının başlayacağı yere tıkla."); Mod(m, "Vurgula", "vurgu", "Vurgulanacak yeri sürükleyerek seç."); Mod(m, "Kapat", "kapat", "Silinecek yeri sürükleyerek seç. Altındaki yazı da dosyadan silinir."); Mod(m, "Resim ya da imza", "resim", "Resmin geleceği yeri sürükleyerek seç."); u.Children.Add(Kutu(m));
        var b = Grup(); foreach (var x in new[] { 10, 14, 20, 32 }) { int q = x; Radyo(b, x.ToString(), "boy", x == 14, "Yazı boyu " + x, delegate { boy = q; if (yazan != null) yazan.FontSize = boy * k; }); } u.Children.Add(Kutu(b));
        var n = Grup(); foreach (var x in new[] { "Siyah|#111111", "Mavi|#1746A2", "Kırmızı|#C62828" }) { var p = x.Split('|'); Radyo(n, p[0], "renk", p[1] == renk, "Yazı rengi " + p[0], delegate { renk = p[1]; if (yazan != null) yazan.Foreground = Tema.B(renk); }); } u.Children.Add(Kutu(n));
        var g = Tema.Dugme("Geri al", delegate { YaziBitir(); if (s.Ekler.Count > 0) { s.Ekler.RemoveAt(s.Ekler.Count - 1); Ciz(); } }); g.Margin = new Thickness(0, 0, 6, 6); u.Children.Add(g);
        var v = Tema.Dugme("Vazgeç", delegate { s.Ekler = once; Bitti(false); }); v.Margin = new Thickness(0, 0, 6, 6); u.Children.Add(v);
        var t = Tema.AnaDugme("Sayfayı bitir", delegate { YaziBitir(); Bitti(true); }); t.Padding = new Thickness(14, 6, 14, 6); t.Margin = new Thickness(0, 0, 0, 6); u.Children.Add(t);
        Children.Add(u); Children.Add(ip);
        c = new Canvas { Width = en, Height = s.Boy * k, Background = new ImageBrush(r), Cursor = Cursors.Cross, ClipToBounds = true };
        Children.Add(new ScrollViewer { Content = c, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, Background = Tema.Yuzey });
        ip.Text = "Yazının başlayacağı yere tıkla."; c.MouseLeftButtonDown += Bas; c.MouseMove += Oyna; c.MouseLeftButtonUp += Birak; Ciz();
    }

    static StackPanel Grup() { return new StackPanel { Orientation = Orientation.Horizontal }; }
    static Border Kutu(UIElement e) { return new Border { Background = Tema.Yuzey, CornerRadius = new CornerRadius(12), Padding = new Thickness(3), Margin = new Thickness(0, 0, 8, 6), Child = e }; }
    void Radyo(Panel p, string ad, string grup, bool sec, string okunan, Action a) { var r = new RadioButton { Content = ad, GroupName = "ciz" + grup, IsChecked = sec }; AutomationProperties.SetName(r, okunan); r.Click += delegate { a(); }; p.Children.Add(r); }

    void Mod(Panel p, string ad, string m, string ipucu)
    {
        Radyo(p, ad, "mod", m == mod, ad, delegate
        {
            YaziBitir(); mod = m; ip.Text = ipucu;
            if (m != "resim") return;
            var d = new OpenFileDialog { Filter = "Resim|*.png;*.jpg;*.jpeg" }; resim = d.ShowDialog() == true ? d.FileName : null; if (resim == null) ip.Text = "Resim seçilmedi. Seçmek için yeniden Resim ya da imza'ya bas.";
        });
    }

    void Bas(object o, MouseButtonEventArgs e)
    {
        if (yazan != null) { YaziBitir(); return; }
        bas = e.GetPosition(c);
        if (mod == "yazi")
        {
            yazan = new TextBox { AcceptsReturn = true, MinWidth = 120, FontSize = boy * k, Foreground = Tema.B(renk), Background = Tema.B("#66FFFFFF"), BorderThickness = new Thickness(1), Padding = new Thickness(0), CaretBrush = Brushes.Black, FontFamily = new FontFamily("Segoe UI") };
            Canvas.SetLeft(yazan, bas.X); Canvas.SetTop(yazan, bas.Y); c.Children.Add(yazan); e.Handled = true; Dispatcher.BeginInvoke(new Action(() => { if (yazan != null) yazan.Focus(); })); return;
        }
        if (mod == "resim" && resim == null) return;
        cer = new System.Windows.Shapes.Rectangle { Stroke = Tema.Vurgu, StrokeThickness = 2 }; c.Children.Add(cer); c.CaptureMouse();
    }

    void Oyna(object o, MouseEventArgs e) { if (cer == null) return; var r = new Rect(bas, e.GetPosition(c)); Canvas.SetLeft(cer, r.X); Canvas.SetTop(cer, r.Y); cer.Width = r.Width; cer.Height = r.Height; }

    void Birak(object o, MouseButtonEventArgs e)
    {
        if (cer == null) return; c.ReleaseMouseCapture(); c.Children.Remove(cer); cer = null;
        var r = Rect.Intersect(new Rect(bas, e.GetPosition(c)), new Rect(0, 0, c.Width, c.Height)); if (r.IsEmpty || r.Width < 5 || r.Height < 5) return;
        s.Ekler.Add(new Ek { Tur = mod, X = r.X / k, Y = r.Y / k, W = r.Width / k, H = r.Height / k, Yol = resim }); Ciz();
    }

    void YaziBitir()
    {
        if (yazan == null) return; var t = yazan; yazan = null;
        if (t.Text.Trim().Length > 0) s.Ekler.Add(new Ek { Tur = "yazi", X = Canvas.GetLeft(t) / k, Y = Canvas.GetTop(t) / k, Metin = t.Text.Replace("\r\n", "\n").TrimEnd(), Boy = boy, Renk = renk }); Ciz();
    }

    void Ciz()
    {
        c.Children.Clear();
        foreach (var e in s.Ekler)
        {
            FrameworkElement f;
            if (e.Tur == "yazi") f = new TextBlock { Text = e.Metin, FontSize = e.Boy * k, Foreground = Tema.B(e.Renk), FontFamily = new FontFamily("Segoe UI") };
            else if (e.Tur == "resim") f = new Image { Source = Oku(e.Yol), Stretch = Stretch.Uniform, Width = e.W * k, Height = e.H * k };
            else f = new Border { Background = e.Tur == "vurgu" ? Tema.B("#66FFD933") : Brushes.White, Width = e.W * k, Height = e.H * k };
            f.IsHitTestVisible = false; Canvas.SetLeft(f, e.X * k); Canvas.SetTop(f, e.Y * k); c.Children.Add(f);
        }
    }

    static BitmapImage Oku(string y) { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(y); b.EndInit(); return b; }
}

class Pencere : UserControl
{
    const string Ofisler = "doc docx rtf odt txt xls xlsx ppt pptx", Resimler = "jpg jpeg png webp avif bmp gif tif tiff", Videolar = "mp4 mkv mov avi webm m4v wmv";
    readonly Border alan = new Border(); readonly List<Bolum> bolumler = new List<Bolum>(); public readonly Duzenle Duz = new Duzenle(); readonly Mp3Uyg.Pencere ind = new Mp3Uyg.Pencere(); readonly StackPanel menu = new StackPanel { Margin = new Thickness(12, 14, 12, 12) }; public readonly Dictionary<string, Arac> Araclar = new Dictionary<string, Arac>();

    public Pencere()
    {
        Width = 1000; Height = 720; Background = Brushes.Transparent; FontFamily = Tema.Metin; AllowDrop = true;
        const string kesit = "Başlangıç (1:30)", bitis = "Bitiş (boşsa sona dek)";
        Baslik("İndir"); ind.Width = ind.Height = double.NaN; ind.Margin = new Thickness(4, 6, 10, 4); Ekle("\uE896", "Video ve müzik indir", ind);
        Baslik("Video ve ses");
        A("\uE714", "Video küçült", new Arac("Video küçült", "Videoyu Discord, WhatsApp veya e-posta sınırına sığdırır.", "Küçült", "video_kucult", Videolar).Secim("mb", "En fazla (MB)", "10", "10", "16", "25", "50", "100"));
        A("\uE8C6", "Video kes", new Arac("Video kes", "Videonun istediğin bölümünü ayrı bir video yapar.", "Kes", "video_kes", Videolar).Metin("bas", kesit, 120, false).Metin("son", bitis, 120, false).Sabit("tur", "MP4"));
        A("\uF4A9", "Video → GIF", new Arac("Video → GIF", "Videonun bir bölümünü GIF yapar, en fazla 60 saniye.", "GIF yap", "video_kes", Videolar).Metin("bas", kesit, 120, false).Metin("son", bitis, 120, false).Sabit("tur", "GIF"));
        A("\uE8D6", "Video → MP3", new Arac("Video → MP3", "Videonun ya da ses dosyasının sesini MP3 yapar. İstersen yalnızca bir bölümünü alır.", "MP3 yap", "video_kes", Videolar + " m4a wav ogg opus flac aac").Metin("bas", kesit, 120, false).Metin("son", bitis, 120, false).Sabit("tur", "MP3"));
        Baslik("Resim");
        A("\uE91B", "Resim çevir ve küçült", new Arac("Resim çevir ve küçült", "WebP, AVIF gibi resimleri JPG veya PNG yapar, istersen boyutunu küçültür.", "Çevir", "resim", Resimler).Secim("tur", "Yeni tür", "JPG", "JPG", "PNG", "WEBP", "ICO").Secim("boyut", "En uzun kenar", "Aynı", "Aynı", "2560", "1920", "1280", "800"));
        A("\uE7C5", "Arka planı kaldır", new Arac("Arka planı kaldır", "Kişiyi ya da nesneyi bırakır, arkasını siler. Fotoğrafların bilgisayarından çıkmaz.", "Kaldır", "arkaplan", "jpg jpeg png webp avif bmp").Secim("zemin", "Yeni arka plan", "Saydam", "Saydam", "Beyaz", "Siyah").Isaret("kirp", "Boş kenarları kırp"));
        Baslik("PDF"); Ekle("\uE70F", "PDF düzenle", Duz);
        A("\uEA90", "PDF'e çevir", new Arac("PDF'e çevir", "Word, Excel, PowerPoint ve resimleri PDF yapar. PDF dosyanın yanına kaydedilir.", "PDF yap", "pdfyap", Ofisler + " " + Resimler + " pdf") { OzelIs = PdfYap }.Isaret("tek", "Hepsini sırayla tek PDF'te birleştir"));
        A("\uE8A5", "PDF → Word", new Arac("PDF → Word", "PDF'i düzenlenebilir Word dosyasına çevirir. Karışık sayfa düzenleri biraz kayabilir.", "Word yap", "pdfword", "pdf") { OzelIs = WordYap });
        A("\uE8B9", "PDF → resim", new Arac("PDF → resim", "Her sayfayı ayrı bir resim olarak kaydeder.", "Resim yap", "pdf_resim", "pdf").Secim("tur", "Tür", "JPG", "JPG", "PNG"));
        A("\uE73F", "PDF küçült", new Arac("PDF küçült", "İçindeki resimleri küçülterek dosya boyutunu düşürür.", "Küçült", "pdf_kucult", "pdf").Secim("seviye", "Ne kadar", "Orta", "Az", "Orta", "Çok"));
        A("\uE72E", "PDF şifresi", new Arac("PDF şifresi", "PDF'e şifre koyar ya da şifresini bildiğin PDF'in şifresini kaldırır.", "Uygula", "pdf_sifre", "pdf").Secim("is", "İşlem", "Koy", "Koy", "Kaldır").Metin("sifre", "Şifre", 260, false));
        Baslik("Diğer");
        A("\uED14", "QR kod yap", new Arac("QR kod yap", "Link ya da yazıyı QR koda çevirir. Süresi dolmaz, araya reklam girmez.", "QR kod yap", "qr", null).Metin("metin", "Link ya da yazı", 0, true));
        var g = new DockPanel(); var sol = new Border { Width = 224, Background = Tema.B("#232528"), CornerRadius = new CornerRadius(20), Margin = new Thickness(14), Child = new ScrollViewer { Content = menu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } }; DockPanel.SetDock(sol, Dock.Left); g.Children.Add(sol); g.Children.Add(alan); dis.Children.Add(g); Content = dis; alan.Child = ind;
        PreviewDragOver += (o, e) => { if (alan.Child is Bolum && e.Data.GetDataPresent(DataFormats.FileDrop)) { e.Effects = DragDropEffects.Copy; e.Handled = true; } };
        PreviewDrop += (o, e) => { var d = e.Data.GetData(DataFormats.FileDrop) as string[]; var bl = alan.Child as Bolum; if (d == null || bl == null) return; e.Handled = true; bl.Birak(d); };
    }

    readonly Grid dis = new Grid(); Button kapat;
    // Çekmecede pencere çubuğu olmadığı için köşeye çarpı konur. Süren iş kapanınca durmaz.
    public void KapatmaKoy(Action a)
    {
        if (kapat != null) return; kapat = Tema.IkonDugme("\uE711", "Kapat", 12, a); kapat.HorizontalAlignment = HorizontalAlignment.Right; kapat.VerticalAlignment = VerticalAlignment.Top; kapat.Margin = new Thickness(0, 8, 5, 0); dis.Children.Add(kapat);
    }

    public string Soru { get { return ind.Mesgul || bolumler.Any(x => x.Mesgul) ? "Alet Çantası'nda bir işlem sürüyor. Yine de kapatayım mı?" : Duz.Kaydedilmedi ? "PDF'teki değişiklikler kaydedilmedi. Yine de kapatayım mı?" : null; } }
    public void Birak() { ind.Birak(); foreach (var b in bolumler) b.Kes(); Duz.Temizle(); Isci.Temizle(); }

    void Baslik(string s) { var t = Tema.Yaz(s, 12.5, Tema.Soluk); t.Margin = new Thickness(10, menu.Children.Count == 0 ? 0 : 12, 0, 4); menu.Children.Add(t); }
    void A(string kod, string ad, Arac a) { Araclar[ad] = a; Ekle(kod, ad, a); }

    void Ekle(string kod, string ad, FrameworkElement b)
    {
        if (b is Bolum) bolumler.Add((Bolum)b); var p = new StackPanel { Orientation = Orientation.Horizontal, Width = 168 }; var i = Tema.Ikon(kod, 15); i.Width = 24; p.Children.Add(i); var t = new TextBlock { Text = ad, FontSize = 14, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; p.Children.Add(t);
        var r = new RadioButton { Content = p, GroupName = "menu", IsChecked = menu.Children.Count == 1, Margin = new Thickness(0, 0, 0, 2) }; AutomationProperties.SetName(r, ad); r.Checked += delegate { alan.Child = b; Tema.Belir(b, 0, 14); }; menu.Children.Add(r);
    }

    public void Goster(string ad) { foreach (var r in menu.Children.OfType<RadioButton>()) if (AutomationProperties.GetName(r) == ad) r.IsChecked = true; }

    static async Task PdfYap(Isci i, List<string> d, Dictionary<string, object> o)
    {
        bool tek = (bool)o["tek"]; var ofis = Ofisler.Split(' ').Select(x => "." + x).ToArray(); var gec = Path.Combine(Path.GetTempPath(), "AletCantasi-pdf-" + Guid.NewGuid().ToString("N"));
        if (!tek && d.All(x => x.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))) throw new Hata("Bunlar zaten PDF. Birleştirmek istiyorsan kutucuğu işaretle.");
        try
        {
            Directory.CreateDirectory(gec); var parca = new List<string>(); var sorun = new List<string>(); int n = 0;
            foreach (var f in d)
            {
                if (!ofis.Contains(Path.GetExtension(f).ToLowerInvariant())) { if (tek || !f.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) parca.Add(f); continue; }
                var h = tek ? Path.Combine(gec, n++ + ".pdf") : Bolum.Bos(Path.ChangeExtension(f, ".pdf"));
                // Biri bozuksa diğerleri yarım kalmasın. Tek PDF istenince eksik sayfa olmasın diye durur.
                try { await Ofis.Pdf(f, h); } catch (Hata e) { if (tek || d.Count == 1) throw; sorun.Add(e.Message); continue; }
                if (tek) parca.Add(h); else i.Satir("CIKTI", h);
            }
            if (parca.Count > 0) await i.Calistir("resimden_pdf", parca, new { tek, hedef = Path.Combine(Path.GetDirectoryName(d[0]), Path.GetFileNameWithoutExtension(d[0]) + (d.Count > 1 ? " (birleşik).pdf" : ".pdf")) });
            if (sorun.Count > 0) throw new Hata(string.Join("\n", sorun) + (sorun.Count < d.Count ? "\nDiğerleri hazır." : ""));
        }
        finally { try { Directory.Delete(gec, true); } catch (IOException) { } }
    }

    static async Task WordYap(Isci i, List<string> d, Dictionary<string, object> o)
    {
        foreach (var f in d) { var h = Bolum.Bos(Path.ChangeExtension(f, ".docx")); await Ofis.Word(f, h); i.Satir("CIKTI", h); }
    }

    void Resmet(string yol) { UpdateLayout(); var r = new RenderTargetBitmap((int)ActualWidth, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32); r.Render(this); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(yol)) e.Save(f); }

    // Geliştirme: klasördeki örnek dosyalarla arayüzün gerçek yolunu çalıştırıp resmini çeker.
    public async Task Dene(string k)
    {
        var w = Tema.Kabin(this, "Alet"); w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = -9000; w.Show();
        await Task.Delay(300); Resmet(Path.Combine(k, "ekran-indir.png")); Goster("PDF düzenle"); await Duz.Dene(Path.Combine(k, "ornek.pdf"), Path.Combine(k, "duzenlenmis.pdf")); await Task.Delay(300); Resmet(Path.Combine(k, "ekran-duzenle.png"));
        Goster("PDF'e çevir"); await Araclar["PDF'e çevir"].Dene(Directory.GetFiles(k, "ofis.*")); await Task.Delay(300); Resmet(Path.Combine(k, "ekran-pdf.png"));
        Goster("PDF → Word"); await Araclar["PDF → Word"].Dene(new[] { Path.Combine(k, "ornek.pdf") }); await Task.Delay(300); Resmet(Path.Combine(k, "ekran-word.png"));
        Goster("Video → GIF"); await Araclar["Video → GIF"].Dene(new[] { Path.Combine(k, "v.mp4") }); Goster("Video → MP3"); await Araclar["Video → MP3"].Dene(new[] { Path.Combine(k, "v.mp4") }); await Task.Delay(300); Resmet(Path.Combine(k, "ekran-kes.png")); Application.Current.Shutdown();
    }
}

}

#if !ADA
static class Program
{
    [STAThread]
    static void Main(string[] a)
    {
        var u = new Application(); Tema.Uygula(u); bool dene = a.Length == 2 && a[0] == "--dene"; if (!dene && Tema.Acikse()) return;
        u.Startup += async delegate
        {
            var p = new AletUyg.Pencere(); if (dene) { try { await p.Dene(a[1]); } catch (Exception e) { File.WriteAllText(Path.Combine(a[1], "hata.txt"), e.ToString()); u.Shutdown(); } return; }
            var w = Tema.Kabin(p, "Alet Çantası"); Tema.Pencere(w, false);
            w.Closing += (o, e) => { var s = p.Soru; if (s != null && MessageBox.Show(w, s, w.Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) e.Cancel = true; }; w.Closed += delegate { p.Birak(); }; w.Show();
        };
        u.Run();
    }
}
#endif
