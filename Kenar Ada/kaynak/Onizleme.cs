// Alt adadaki uygulamanın üstünde bekleyince çıkan canlı pencere önizlemeleri. Görüntüyü Windows'un kendisi çizer.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

class Onizleme : Window
{
    [StructLayout(LayoutKind.Sequential)] struct Ozellik { public int Bayrak; public Win.R Hedef, Kaynak; public byte Opak; public int Gorunur, Icerik; }
    [StructLayout(LayoutKind.Sequential)] struct Boyut { public int X, Y; }
    [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr h, IntPtr k, out IntPtr t);
    [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr t);
    [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr t, out Boyut b);
    [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr t, ref Ozellik o);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    const double En = 224, Boy = 132; readonly List<IntPtr> kucukler = new List<IntPtr>(); readonly StackPanel sira = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(5) }; readonly Yay yer; double alt; public object Kimin { get; private set; }

    public Onizleme()
    {
        // Saydam (katmanlı) pencerede canlı küçük resim çizilmediği için köşeleri Windows yuvarlar.
        Title = "Alt ada önizlemesi"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true; Background = Tema.Zemin; FontFamily = Tema.Metin; SizeToContent = SizeToContent.WidthAndHeight; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = -9000; Content = sira;
        yer = new Yay(0, 0.26, 0.85, 0.2, x => Top = alt - ActualHeight + x);
        SourceInitialized += delegate { var h = new WindowInteropHelper(this).Handle; Win.SetWindowLong(h, -20, Win.GetWindowLong(h, -20) | 0x08000000 | 0x80); int k = 2, r = Tema.Bgr("#484C51"); DwmSetWindowAttribute(h, 33, ref k, 4); DwmSetWindowAttribute(h, 34, ref r, 4); };
    }

    void Birak() { foreach (var t in kucukler) DwmUnregisterThumbnail(t); kucukler.Clear(); }
    public void Gizle() { if (Kimin == null) return; Kimin = null; Birak(); Hide(); }
    public bool Icinde(double x, double y) { return IsVisible && x > Left - 8 && x < Left + ActualWidth + 8 && y > Top - 8 && y < alt + 14; }

    // p boşsa yalnızca uygulamanın adını gösterir.
    public void Goster(object kimin, string ad, List<Kabuk.Pencere> p, double orta, double alt)
    {
        bool yeni = Kimin == null; Kimin = kimin; this.alt = alt; Birak(); sira.Children.Clear(); var kutular = new List<KeyValuePair<Border, IntPtr>>(); int sigan = Math.Max(1, (int)((SystemParameters.PrimaryScreenWidth - 40) / (En + 22)));
        if (p.Count == 0) { var t = Tema.Yaz(ad, 13, Tema.Yazi); t.Margin = new Thickness(9, 4, 9, 5); t.TextWrapping = TextWrapping.NoWrap; sira.Children.Add(t); }
        foreach (var x in p.Take(sigan))
        {
            var w = x; var ust = new DockPanel { Margin = new Thickness(4, 0, 0, 5), Height = 26 }; var kapat = Tema.IkonDugme("\uE711", w.Ad + " penceresini kapat", 9, delegate { Kabuk.PostMessage(w.H, 0x10, IntPtr.Zero, IntPtr.Zero); Gizle(); }); kapat.Focusable = false; kapat.Width = kapat.Height = 26; kapat.Padding = new Thickness(0); DockPanel.SetDock(kapat, Dock.Right); ust.Children.Add(kapat);
            var t = Tema.Yaz(w.Ad, 12.5, Tema.Yazi); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; ust.Children.Add(t);
            var kutu = new Border { Width = En, Height = Boy, Background = Tema.B("#232528"), CornerRadius = new CornerRadius(6) }; var d = new StackPanel { Width = En }; d.Children.Add(ust); d.Children.Add(kutu);
            var k = new Border { Child = d, Padding = new Thickness(8), CornerRadius = new CornerRadius(10), Background = Brushes.Transparent, Cursor = Cursors.Hand }; k.MouseEnter += delegate { k.Background = Tema.B("#42464B"); }; k.MouseLeave += delegate { k.Background = Brushes.Transparent; };
            k.MouseLeftButtonUp += (o, e) => { if (kapat.IsMouseOver) return; Gizle(); Kabuk.OneAl(w.H); }; k.MouseUp += (o, e) => { if (e.ChangedButton == MouseButton.Middle) { Kabuk.PostMessage(w.H, 0x10, IntPtr.Zero, IntPtr.Zero); Gizle(); } }; sira.Children.Add(k); kutular.Add(new KeyValuePair<Border, IntPtr>(kutu, w.H));
        }
        if (!IsVisible) Show(); UpdateLayout(); Left = Math.Max(8, Math.Min(SystemParameters.PrimaryScreenWidth - ActualWidth - 8, orta - ActualWidth / 2)); if (yeni) yer.Zorla(12); yer.Git(0); yer.Zorla(yeni ? 12 : 0); yer.Git(0);
        var h = new WindowInteropHelper(this).Handle; double s = Win.Olcek;
        foreach (var k in kutular)
        {
            IntPtr t; if (DwmRegisterThumbnail(h, k.Value, out t) != 0) continue; kucukler.Add(t); Boyut b; DwmQueryThumbnailSourceSize(t, out b); if (b.X < 1 || b.Y < 1) continue;
            var o = k.Key.TranslatePoint(new Point(0, 0), this); double kat = Math.Min(En / b.X, Boy / b.Y), g = b.X * kat, y = b.Y * kat, x0 = (o.X + (En - g) / 2) * s, y0 = (o.Y + (Boy - y) / 2) * s;
            var z = new Ozellik { Bayrak = 1 | 4 | 8 | 16, Hedef = new Win.R { L = (int)x0, T = (int)y0, Rt = (int)(x0 + g * s), B = (int)(y0 + y * s) }, Opak = 255, Gorunur = 1, Icerik = 0 }; DwmUpdateThumbnailProperties(t, ref z);
        }
    }
    public int Sayi { get { return kucukler.Count; } }
}
