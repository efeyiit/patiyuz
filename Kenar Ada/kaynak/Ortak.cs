// Kenar Ada ve MP3 İndirici'nin ortak görünümü.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

static class Tema
{
    // Kod hep gri tonlarla yazılır; seçilen tema bu grileri kendi rengine çevirir. Açıklık sırası korunduğu için okunurluk değişmez.
    public static readonly string[] Temalar = { "Gece", "Mürdüm", "Orman", "Kahve", "Gri" };
    public static readonly string Secili = SeciliOku(); static readonly double Ton = Secili == "Gece" ? 231 : Secili == "Mürdüm" ? 290 : Secili == "Orman" ? 168 : Secili == "Kahve" ? 24 : -1;
    static readonly string[] vurgular = { "D9DCE0", "F2F3F5", "BFC3C8" }, griler = { "292B2E", "35383C", "484C51", "42464B", "44484D", "50555B", "585D63", "232528", "B4B8BD", "F0F1F3", "666B71", "3E4246", "54585D", "202225" };

    static string SeciliOku()
    {
        try { var f = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Kenar Ada", "ayar.txt"); if (System.IO.File.Exists(f)) foreach (var s in System.IO.File.ReadAllLines(f)) if (s.StartsWith("tema=") && Array.IndexOf(new[] { "Gece", "Mürdüm", "Orman", "Kahve", "Gri" }, s.Substring(5)) >= 0) return s.Substring(5); } catch (System.IO.IOException) { }
        return "Gece";
    }

    static string Hsl(double h, double s, double l)
    {
        double c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = l - c / 2, r = 0, g = 0, b = 0; if (h < 60) { r = c; g = x; } else if (h < 120) { r = x; g = c; } else if (h < 180) { g = c; b = x; } else if (h < 240) { g = x; b = c; } else if (h < 300) { r = x; b = c; } else { r = c; b = x; }
        return string.Format("{0:X2}{1:X2}{2:X2}", (int)Math.Round((r + m) * 255), (int)Math.Round((g + m) * 255), (int)Math.Round((b + m) * 255));
    }

    static string Donustur(string gri)
    {
        if (Ton < 0) return gri; double l = (Convert.ToInt32(gri.Substring(0, 2), 16) + Convert.ToInt32(gri.Substring(2, 2), 16) + Convert.ToInt32(gri.Substring(4, 2), 16)) / 765.0;
        if (Array.IndexOf(vurgular, gri) >= 0) return Hsl(Ton, 0.85, gri == "F2F3F5" ? 0.9 : gri == "BFC3C8" ? 0.73 : 0.82);
        return l < 0.45 ? Hsl(Ton, 0.2, l * 0.9) : l < 0.85 ? Hsl(Ton, 0.16, l) : Hsl(Ton, 0.4, 0.96);
    }

    static string Boya(string s) { if (Ton < 0) return s; return System.Text.RegularExpressions.Regex.Replace(s, "#([0-9A-F]{2})?([0-9A-F]{6})(?![0-9A-Fa-f])", m => { var g = m.Groups[2].Value; return Array.IndexOf(griler, g) >= 0 || Array.IndexOf(vurgular, g) >= 0 ? "#" + m.Groups[1].Value + Donustur(g) : m.Value; }); }
    public static Color R(string s) { return (Color)ColorConverter.ConvertFromString(Boya(s)); }
    public static int Bgr(string s) { var c = R(s); return c.B << 16 | c.G << 8 | c.R; }

    public static readonly Brush Zemin = B("#292B2E"), Yuzey = B("#35383C"), Cizgi = B("#484C51"),
        Yazi = B("#F0F1F3"), Soluk = B("#B4B8BD"), Vurgu = B("#D9DCE0"), Hata = B("#FF8A7A"), Tamam = B("#7FD6A4");
    public static readonly FontFamily Simge = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
    public static readonly FontFamily Metin = new FontFamily("Segoe UI Variable Text, Segoe UI");

    public static Brush B(string s)
    {
        var b = new SolidColorBrush(R(s)); b.Freeze(); return b;
    }

    const string Xaml = @"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
<Style x:Key='Odak'><Setter Property='Control.Template'><Setter.Value><ControlTemplate><Rectangle RadiusX='13' RadiusY='13' Stroke='#D9DCE0' StrokeThickness='2' Margin='-2'/></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='Button'>
 <Setter Property='Foreground' Value='#F0F1F3'/><Setter Property='Background' Value='#35383C'/><Setter Property='Padding' Value='12,7'/>
 <Setter Property='FontSize' Value='13'/><Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{StaticResource Odak}'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
  <Grid x:Name='z'><Border Background='{TemplateBinding Background}' CornerRadius='11'/><Border x:Name='u' Background='#44484D' CornerRadius='11' Opacity='0'/><Border Background='Transparent' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border></Grid>
  <ControlTemplate.Triggers>
   <Trigger Property='IsMouseOver' Value='True'><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='u' Storyboard.TargetProperty='Opacity' To='1' Duration='0:0:0.11'/></Storyboard></BeginStoryboard></Trigger.EnterActions><Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='u' Storyboard.TargetProperty='Opacity' To='0' Duration='0:0:0.22'/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger>
   <Trigger Property='IsPressed' Value='True'><Setter TargetName='u' Property='Background' Value='#585D63'/></Trigger>
   <Trigger Property='IsEnabled' Value='False'><Setter TargetName='z' Property='Opacity' Value='0.45'/></Trigger>
  </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
</Style>
<Style x:Key='Ana' TargetType='Button'>
 <Setter Property='Foreground' Value='#292B2E'/><Setter Property='FontWeight' Value='SemiBold'/><Setter Property='Padding' Value='18,9'/>
 <Setter Property='FontSize' Value='14'/><Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{StaticResource Odak}'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
  <Border x:Name='z' Background='#D9DCE0' CornerRadius='11' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
  <ControlTemplate.Triggers>
   <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='z' Property='Background' Value='#F2F3F5'/></Trigger>
   <Trigger Property='IsPressed' Value='True'><Setter TargetName='z' Property='Background' Value='#BFC3C8'/></Trigger>
   <Trigger Property='IsEnabled' Value='False'><Setter TargetName='z' Property='Opacity' Value='0.45'/></Trigger>
  </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
</Style>
<Style TargetType='TextBox'>
 <Setter Property='Foreground' Value='#F0F1F3'/><Setter Property='CaretBrush' Value='#D9DCE0'/><Setter Property='SelectionBrush' Value='#D9DCE0'/>
 <Setter Property='Background' Value='#35383C'/><Setter Property='FontSize' Value='14'/><Setter Property='Padding' Value='8,3'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>
  <Border x:Name='z' Background='{TemplateBinding Background}' BorderBrush='#484C51' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='11'><ScrollViewer x:Name='PART_ContentHost' Margin='{TemplateBinding Padding}'/></Border>
  <ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='z' Property='BorderBrush' Value='#D9DCE0'/></Trigger></ControlTemplate.Triggers>
 </ControlTemplate></Setter.Value></Setter>
</Style>
<Style TargetType='RadioButton'><Setter Property='Foreground' Value='#B4B8BD'/><Setter Property='FontSize' Value='13'/><Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{StaticResource Odak}'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RadioButton'><Border x:Name='z' Background='Transparent' CornerRadius='9' Padding='11,7'><ContentPresenter VerticalAlignment='Center' HorizontalAlignment='Center'/></Border>
 <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter Property='Foreground' Value='#F0F1F3'/></Trigger><Trigger Property='IsChecked' Value='True'><Setter TargetName='z' Property='Background' Value='#50555B'/><Setter Property='Foreground' Value='#F0F1F3'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='CheckBox'><Setter Property='Foreground' Value='#F0F1F3'/><Setter Property='FontSize' Value='13.5'/><Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{StaticResource Odak}'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'><StackPanel Orientation='Horizontal' Background='Transparent'>
  <Grid Width='38' Height='22' Margin='0,0,11,0'><Border Background='#484C51' CornerRadius='11'/><Border x:Name='a' Background='#D9DCE0' CornerRadius='11' Opacity='0'/><Ellipse x:Name='t' Width='16' Height='16' Fill='#F0F1F3' HorizontalAlignment='Left' Margin='3,0,0,0'><Ellipse.RenderTransform><TranslateTransform x:Name='k'/></Ellipse.RenderTransform></Ellipse></Grid><ContentPresenter VerticalAlignment='Center'/></StackPanel>
  <ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='t' Property='Fill' Value='#292B2E'/><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='a' Storyboard.TargetProperty='Opacity' To='1' Duration='0:0:0.16'/><DoubleAnimation Storyboard.TargetName='k' Storyboard.TargetProperty='X' To='16' Duration='0:0:0.18'><DoubleAnimation.EasingFunction><CubicEase/></DoubleAnimation.EasingFunction></DoubleAnimation></Storyboard></BeginStoryboard></Trigger.EnterActions><Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='a' Storyboard.TargetProperty='Opacity' To='0' Duration='0:0:0.16'/><DoubleAnimation Storyboard.TargetName='k' Storyboard.TargetProperty='X' To='0' Duration='0:0:0.18'><DoubleAnimation.EasingFunction><CubicEase/></DoubleAnimation.EasingFunction></DoubleAnimation></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style x:Key='SurguTutamac' TargetType='Thumb'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Thumb'><Ellipse Width='16' Height='16' Fill='#F0F1F3'/></ControlTemplate></Setter.Value></Setter></Style>
<Style x:Key='SurguDolu' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent' Height='24'><Border Height='6' CornerRadius='3' Background='#D9DCE0' Margin='0,0,-8,0'/></Border></ControlTemplate></Setter.Value></Setter></Style>
<Style x:Key='SurguBos' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent' Height='24'><Border Height='6' CornerRadius='3' Background='#484C51' Margin='-8,0,0,0'/></Border></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='Slider'><Setter Property='Cursor' Value='Hand'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'><Track x:Name='PART_Track' Height='24'><Track.DecreaseRepeatButton><RepeatButton Style='{StaticResource SurguDolu}' Command='Slider.DecreaseLarge'/></Track.DecreaseRepeatButton><Track.IncreaseRepeatButton><RepeatButton Style='{StaticResource SurguBos}' Command='Slider.IncreaseLarge'/></Track.IncreaseRepeatButton><Track.Thumb><Thumb Style='{StaticResource SurguTutamac}'/></Track.Thumb></Track></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ToolTip'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ToolTip'><Border Background='#292B2E' BorderBrush='#484C51' BorderThickness='1' CornerRadius='9' Padding='11,6'><ContentPresenter TextElement.Foreground='#F0F1F3' TextElement.FontSize='12.5' TextElement.FontFamily='Segoe UI Variable Text, Segoe UI'/></Border></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ListBoxItem'><Setter Property='FocusVisualStyle' Value='{StaticResource Odak}'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ListBoxItem'><Border x:Name='z' Background='Transparent' CornerRadius='12' Padding='{TemplateBinding Padding}'><ContentPresenter/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='z' Property='Background' Value='#3E4246'/></Trigger><Trigger Property='IsSelected' Value='True'><Setter TargetName='z' Property='Background' Value='#50555B'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ProgressBar'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ProgressBar'><Grid><Border x:Name='PART_Track' Background='#484C51' CornerRadius='2'/><Border x:Name='PART_Indicator' Background='#D9DCE0' CornerRadius='2' HorizontalAlignment='Left'/></Grid></ControlTemplate></Setter.Value></Setter></Style>
<Style x:Key='Tutamac' TargetType='Thumb'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Thumb'><Border Background='#666B71' CornerRadius='3' Margin='2,0'/></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ScrollBar'><Setter Property='Width' Value='10'/><Setter Property='MinWidth' Value='10'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Track x:Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb Style='{StaticResource Tutamac}'/></Track.Thumb></Track></ControlTemplate></Setter.Value></Setter></Style>
</ResourceDictionary>";

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int k);

    // Uygulama zaten açıksa yenisini açmaz, olanı öne getirir.
    public static bool Acikse()
    {
        var b = System.Diagnostics.Process.GetCurrentProcess();
        foreach (var p in System.Diagnostics.Process.GetProcessesByName(b.ProcessName)) if (p.Id != b.Id && p.MainWindowHandle != IntPtr.Zero) { ShowWindow(p.MainWindowHandle, 9); SetForegroundWindow(p.MainWindowHandle); return true; }
        return false;
    }

    // Başlık çubuğunu pencereyle aynı renge boyar, açılışı yumuşatır. Adadan açılınca adanın yanında durur.
    public static void Pencere(Window w, bool sagda)
    {
        w.SourceInitialized += delegate
        {
            var h = new System.Windows.Interop.WindowInteropHelper(w).Handle; int bir = 1, zemin = Bgr("#292B2E"), yazi = Bgr("#B4B8BD"); DwmSetWindowAttribute(h, 20, ref bir, 4); DwmSetWindowAttribute(h, 35, ref zemin, 4); DwmSetWindowAttribute(h, 34, ref zemin, 4); DwmSetWindowAttribute(h, 36, ref yazi, 4);
        };
        if (sagda) { var a = SystemParameters.WorkArea; w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = Math.Max(a.Left + 8, a.Right - w.Width - 96); w.Top = a.Top + Math.Max(8, (a.Height - w.Height) / 2); }
        w.Loaded += delegate { Belir((UIElement)w.Content, sagda ? 28 : 0, sagda ? 0 : 12); w.Activate(); };
    }

    public static void Belir(UIElement e, double x, double y)
    {
        if (!SystemParameters.ClientAreaAnimation) return; var k = new TranslateTransform(); e.RenderTransform = k; var t = TimeSpan.FromMilliseconds(300); var y_ = new System.Windows.Media.Animation.QuinticEase();
        k.BeginAnimation(TranslateTransform.XProperty, new System.Windows.Media.Animation.DoubleAnimation(x, 0, t) { EasingFunction = y_ }); k.BeginAnimation(TranslateTransform.YProperty, new System.Windows.Media.Animation.DoubleAnimation(y, 0, t) { EasingFunction = y_ });
        e.BeginAnimation(UIElement.OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200)));
    }

    // Tek başına çalışırken içeriği taşıyan pencere.
    public static Window Kabin(System.Windows.Controls.UserControl u, string ad)
    {
        double en = u.Width, boy = u.Height; u.Width = u.Height = double.NaN; return new Window { Title = ad, Content = u, Width = en + 16, Height = boy + 39, MinWidth = 700, MinHeight = 560, Background = Zemin, FontFamily = Metin, WindowStartupLocation = WindowStartupLocation.CenterScreen };
    }

    public static void Uygula(Application a)
    {
        a.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(Boya(Xaml)));
    }

    public static TextBlock Yaz(string s, double boy, Brush renk)
    {
        return new TextBlock { Text = s, FontSize = boy, Foreground = renk, FontFamily = Metin, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    }

    public static TextBlock Ikon(string kod, double boy)
    {
        return new TextBlock { Text = kod, FontFamily = Simge, FontSize = boy, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }

    public static Button Dugme(string yazi, Action tikla)
    {
        var b = new Button { Content = yazi, FontFamily = Metin };
        b.Click += delegate { tikla(); };
        return b;
    }

    public static Button AnaDugme(string yazi, Action tikla)
    {
        var b = Dugme(yazi, tikla);
        b.Style = (Style)Application.Current.FindResource("Ana");
        return b;
    }

    public static Button IkonDugme(string kod, string ad, double boy, Action tikla)
    {
        var b = new Button { Content = Ikon(kod, boy), Padding = new Thickness(8), Background = Brushes.Transparent };
        System.Windows.Automation.AutomationProperties.SetName(b, ad);
        b.Click += delegate { tikla(); };
        return b;
    }
}
