// Şarkı dinleme modu: her vuruşta monitörün köşelerinden ekrana ışık fırlar, vuruş yoksa ekran sakindir.
// Sahne ışığı gibi davranır: sakin yerde azla yetinir, yükselişte köşelerde ışık toplar, patlamada hepsini bırakır.
// Bas davul dört köşeden ağır ve uzun, trampet iki yandan, zil üst köşelerden ince ve hızlı atar.
// Tıklamalar içinden geçer, ekran görüntülerine girmez.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

class Isik : FrameworkElement
{
    // Hız başta çok yüksektir ve hemen kesilir; fırlama hissini bu verir.
    class Ok { public double X, Y, YX, YY, V, Fren, O, Omur, R, Kuyruk, Beyaz, Kivir; } class Parla { public Point P; public double O, G; }
    readonly List<Ok> oklar = new List<Ok>(); readonly List<Parla> isiklar = new List<Parla>(); readonly Random z = new Random(5); bool ciziliydi; double zaman, sonParlak = -1, enerji, uzun;
    Color renk = Color.FromRgb(0xDD, 0xE3, 0xEA), acik, koyu; public double Guc = 1; public int Sayi { get { return oklar.Count; } }
    public Color Renk { set { renk = value; acik = Karis(value, Colors.White, 0.62); koyu = Karis(value, Color.FromRgb(20, 22, 40), 0.3); } }
    public Isik() { Renk = renk; }
    static Color Karis(Color a, Color b, double k) { return Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k)); }
    double A(double a, double b) { return a + (b - a) * z.NextDouble(); }

    // hedefe doğru yelpaze gibi açılan bir atış
    void At(double x, double y, double hx, double hy, double acilim, int n, double yol, double r, double fren, double omur, double kuyruk, double beyaz)
    {
        double ana = Math.Atan2(hy - y, hx - x);
        for (int i = 0; i < n && oklar.Count < 260; i++)
        {
            double s = z.NextDouble(), a = ana + (z.NextDouble() + z.NextDouble() - 1) * acilim, g = yol * (0.35 + 0.65 * s) * (1 - 0.35 * Math.Abs(a - ana) / acilim), f = fren * A(0.85, 1.2);
            // Gidilen yol = hız / fren olduğundan hız buradan bulunur.
            oklar.Add(new Ok { X = x, Y = y, YX = Math.Cos(a), YY = Math.Sin(a), V = g * f, Fren = f, O = 1, Omur = omur * A(0.75, 1.25), R = r * A(0.45, 1) * (0.6 + 0.6 * s), Kuyruk = kuyruk, Beyaz = beyaz, Kivir = A(-0.5, 0.5) });
        }
    }

    class Dalga { public Point P; public double T, G; } readonly List<Dalga> dalgalar = new List<Dalga>(); class Huzme { public double A, H, V, O; } readonly Huzme[] huzme = { new Huzme(), new Huzme(), new Huzme(), new Huzme() };
    public string Tarz = "Karışık"; double yog = 1, yuk, toplanma; int sayac; bool okVar { get { return Tarz == "Fırlayan" || (Tarz == "Karışık" || Tarz == "Disko") && (yog > 0.55 || patlak > 0 || disko > 0.5); } } bool isinVar { get { return Tarz == "Işın" || Tarz == "Karışık" && !Parti; } } bool dalgaVar { get { return Tarz == "Dalga" || Tarz == "Karışık" && !Parti && yog > 0.72; } } double patlak;
    public float[] Cubuk; public double Tempo; readonly double[] tepe = new double[48], tepeV = new double[48]; double los, sok; const int CK = 6;

    // Kenarlar hafifçe kararır; yükselişte koyulaşıp gerilim kurar, patlamada bir anda açılır.
    void Karart(DrawingContext c)
    {
        if (los < 0.01) return; double w = ActualWidth, h = ActualHeight, a = los * (0.66 + 0.2 * yuk + 0.08 * disko) * (1 - 0.65 * sok); var f = new RadialGradientBrush { Center = new Point(0.5, 0.48), GradientOrigin = new Point(0.5, 0.48), RadiusX = 0.68, RadiusY = 0.7 };
        foreach (var d in new[] { new[] { 0.42 - 0.12 * yuk, 0.0 }, new[] { 0.66, 0.3 }, new[] { 0.86, 0.74 }, new[] { 1, 1.0 } }) f.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(255 * Math.Min(0.9, a * d[1])), 6, 6, 14), d[0])); f.Freeze(); c.DrawRectangle(f, null, new Rect(0, 0, w, h));
    }

    // Ses çubukları: bas Pati'nin iki yanından başlar, frekans arttıkça dışa ve kenarlardan yukarı tırmanır.
    void CubukCiz(DrawingContext c)
    {
        if (Cubuk == null) return; double w = ActualWidth, h = ActualHeight, ic = h * 0.4 / 640 * 385, alt = w / 2 - ic - 14, ad = alt / 30, yad = h * 0.62 / 18, g = Math.Min(1.35, 0.7 + 0.3 * Guc), k = 1 + 0.22 * vurusC + 0.5 * sok; Color a = disko > 0.3 ? cift[0] : renk, b = disko > 0.3 ? cift[1] : Karis(renk, Colors.White, 0.35);
        var sg = new StreamGeometry[CK * 3]; var sc = new StreamGeometryContext[CK * 3]; for (int i = 0; i < sg.Length; i++) { sg[i] = new StreamGeometry { FillRule = FillRule.Nonzero }; sc[i] = sg[i].Open(); }
        for (int i = 0; i < 48; i++)
        {
            double v = Math.Min(1.15, Cubuk[i] * k); int r = i * CK / 48;
            for (int y = -1; y <= 1; y += 2)
            {
                if (i < 30) { double x = w / 2 + y * (ic + (i + 0.5) * ad), bo = 5 + v * h * 0.2 * g, t = 5 + tepe[i] * h * 0.2 * g; Cap(sc[r], x, h + 6, x, h - bo, ad * 0.33); Cap(sc[2 * CK + r], x, h + 6, x, h - bo, ad * 0.49); Cap(sc[CK + r], x, h - t - 9, x, h - t - 10, ad * 0.2); }
                else { double yy = h - 26 - (i - 30 + 0.5) * yad, x0 = y < 0 ? -6 : w + 6, bo = 5 + v * w * 0.068 * g, t = 5 + tepe[i] * w * 0.068 * g, x1 = y < 0 ? bo : w - bo, xt = y < 0 ? t + 9 : w - t - 9; Cap(sc[r], x0, yy, x1, yy, yad * 0.24); Cap(sc[2 * CK + r], x0, yy, x1, yy, yad * 0.36); Cap(sc[CK + r], xt, yy, xt + 1, yy, yad * 0.14); }
            }
        }
        for (int i = 0; i < CK; i++)
        {
            var q = Karis(a, b, i / (CK - 1.0)); var f = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(0, h), EndPoint = new Point(0, h * 0.78) }; f.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(235 * los), q.R, q.G, q.B), 0)); var u = Karis(q, Sicak, 0.55); f.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(250 * los), u.R, u.G, u.B), 1)); f.Freeze(); var hl = new SolidColorBrush(Color.FromArgb((byte)(58 * los), q.R, q.G, q.B)); hl.Freeze(); sc[2 * CK + i].Close(); sg[2 * CK + i].Freeze(); c.DrawGeometry(hl, null, sg[2 * CK + i]);
            sc[i].Close(); sg[i].Freeze(); c.DrawGeometry(f, null, sg[i]); sc[CK + i].Close(); sg[CK + i].Freeze(); var tf = new SolidColorBrush(Color.FromArgb((byte)(230 * los), u.R, u.G, u.B)); tf.Freeze(); c.DrawGeometry(tf, null, sg[CK + i]);
        }
    }

    // Dairesel spektrum şarkının kapağını çevreler. Parti başlayınca küçülüp kaybolur; disko topu tek başına ışık saçar. Bas vurunca bütün halka yaylanarak büyür.
    // Üç katman aynı sesi giderek daha geç bırakır; vuruştan sonra renkler dışarıda asılı kalır.
    public ImageSource Kapak; public Action<float[]> DalgaKaynak; const int HN = 96; readonly double[][] hk = { new double[HN], new double[HN], new double[HN] }; double boy = 1, boyV, donus; readonly float[] dalga = new float[200]; readonly double[] dalgaY = new double[200];

    void HalkaIlerle(double dt)
    {
        boyV += ((1 - boy) * 210 - boyV * 13) * dt; boy += boyV * dt; donus += dt * 0.07; if (Cubuk == null) return; double[] in_ = { 11, 5, 2.6 };
        for (int i = 0; i < HN; i++)
        {
            int j = i < HN / 2 ? i : HN - 1 - i; double v = (Cubuk[Math.Max(0, j - 1)] + 2 * Cubuk[j] + Cubuk[Math.Min(47, j + 1)]) / 4; v = Math.Pow(Math.Min(1.1, v), 1.25) * (0.72 + 0.5 * j / 47.0);
            for (int q = 0; q < 3; q++) { var a = hk[q]; a[i] += (v * (1 + q * 0.16) - a[i]) * Math.Min(1, dt * (v > a[i] ? 34 - q * 7 : in_[q])); }
        }
        if (DalgaKaynak != null) { DalgaKaynak(dalga); double y = Math.Min(1, dt * 38); for (int i = 0; i < dalga.Length; i++) dalgaY[i] += (dalga[i] - dalgaY[i]) * y; }
    }

    void HalkaCiz(DrawingContext c)
    {
        if (Cubuk == null || los < 0.01) return; double w = ActualWidth, h = ActualHeight, top_ = Math.Max(0, Math.Min(1, topY)), kalan = Math.Max(0, 1 - top_ * 2.2), gec = top_ * top_ * (3 - 2 * top_), R = h * 0.112 * boy * (0.6 + 0.4 * los) * (0.4 + 0.6 * kalan); var m = new Point(w / 2, h * 0.25); double dy_ = m.Y + (h * 0.66 - m.Y) * gec;
        Color a = disko > 0.3 ? cift[0] : renk, b = disko > 0.3 ? cift[1] : Karis(renk, Color.FromRgb(120, 130, 255), 0.45); Color[] rk = { Karis(a, Sicak, 0.72), a, b };

        // Ses dalgası halkanın iki yanından ekranın kenarlarına akar.
        for (int y = -1; y <= 1; y += 2)
        {
            const int DN = 130; double x0 = w / 2 + y * (R * 1.3 * (1 - gec) + h * 0.2 * gec), x1 = y < 0 ? 0 : w; var p = new Point[DN]; for (int i = 0; i < DN; i++) { double q = i / (DN - 1.0), zarf = Math.Min(1, q * 7) * (1 - 0.55 * q); p[i] = new Point(x0 + (x1 - x0) * q, dy_ + dalgaY[i * 199 / (DN - 1)] * zarf * h * 0.08 * (0.75 + 0.55 * vurusC) * Math.Min(1.4, 0.7 + 0.3 * Guc)); }
            for (int z_ = 0; z_ < 2; z_++)
            {
                double kal = z_ == 0 ? 5.5 : 1.6, sa = z_ == 0 ? 0.24 : 0.95; var s = new StreamGeometry { FillRule = FillRule.Nonzero }; using (var g = s.Open()) { for (int yon = 1; yon >= -1; yon -= 2) for (int i0 = 0; i0 < DN; i0++) { int i = yon > 0 ? i0 : DN - 1 - i0; var o = p[Math.Max(0, i - 1)]; var n = p[Math.Min(DN - 1, i + 1)]; double ex = n.X - o.X, ey = n.Y - o.Y, el = Math.Sqrt(ex * ex + ey * ey), kl_ = kal * yon * (1 + 0.8 * vurusC); var v = new Point(p[i].X - ey / el * kl_, p[i].Y + ex / el * kl_); if (yon > 0 && i0 == 0) g.BeginFigure(v, true, true); else g.LineTo(v, false, false); } } s.Freeze();
                var f = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(x0, 0), EndPoint = new Point(x1, 0) }; var q0 = z_ == 1 ? rk[0] : a; var q1 = z_ == 1 ? Karis(b, Sicak, 0.4) : b; f.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(255 * sa * los), q0.R, q0.G, q0.B), 0)); f.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(210 * sa * los), q1.R, q1.G, q1.B), 0.72)); f.GradientStops.Add(new GradientStop(Color.FromArgb(0, q1.R, q1.G, q1.B), 1)); f.Freeze(); c.DrawGeometry(f, null, s);
            }
        }

        if (kalan < 0.01) return; double eski = los; los *= kalan;
        c.DrawEllipse(Yumusak(a, los * (0.2 + 0.4 * vurusC)), null, m, R * 2.5, R * 2.5);
        double boyut = h * 0.125 * (0.8 + 0.35 * vurusC + 0.4 * sok), sal = Math.Sin(donus * 3) * 0.12;
        for (int q = 2; q >= 1; q--)
        {
            var p = new Point[HN]; for (int i = 0; i < HN; i++) { double ac = Math.PI / 2 + Math.PI * 2 * (i + 0.5) / HN + sal, r = R * 1.04 + hk[q][i] * boyut; p[i] = new Point(m.X + Math.Cos(ac) * r, m.Y + Math.Sin(ac) * r); }
            var s = new StreamGeometry(); using (var g = s.Open()) { g.BeginFigure(p[0], true, true); for (int i = 1; i < HN; i++) g.LineTo(p[i], false, true); } s.Freeze(); var f = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, Center = m, GradientOrigin = m, RadiusX = R + boyut, RadiusY = R + boyut }; var k0 = rk[q]; double ic0 = R / (R + boyut); f.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(190 * los), k0.R, k0.G, k0.B), ic0)); f.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(70 * los), k0.R, k0.G, k0.B), 1)); f.Freeze(); c.DrawGeometry(f, null, s);
        }
        var cu = new StreamGeometry(); using (var g = cu.Open()) for (int i = 0; i < HN; i++) { double ac = Math.PI / 2 + Math.PI * 2 * (i + 0.5) / HN + sal, r0 = R * 1.07, r1 = r0 + 3 + hk[0][i] * boyut; Cap(g, m.X + Math.Cos(ac) * r0, m.Y + Math.Sin(ac) * r0, m.X + Math.Cos(ac) * r1, m.Y + Math.Sin(ac) * r1, R * 0.0165); } cu.Freeze(); var cf = new SolidColorBrush(Color.FromArgb((byte)(250 * los), rk[0].R, rk[0].G, rk[0].B)); cf.Freeze(); c.DrawGeometry(cf, null, cu);
        var ic = new SolidColorBrush(Color.FromArgb((byte)(255 * los), 14, 14, 24)); ic.Freeze(); var cr = new Pen(cf, 2.5 + 3 * vurusC); cr.Freeze(); c.DrawEllipse(ic, cr, m, R, R); double kr = 1; if (kr > 0.01 && Kapak != null) { double o = Kapak.Width / Math.Max(1, Kapak.Height); var f = new ImageBrush(Kapak) { Stretch = Stretch.UniformToFill, Opacity = kr * los }; f.Freeze(); c.DrawEllipse(f, null, m, R * 0.95, R * 0.95); } los = eski;
    }

    static Point Orta(Point a, Point b) { return new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2); }

    // Ucu yuvarlak çubuk.
    static void Cap(StreamGeometryContext s, double x0, double y0, double x1, double y1, double r)
    {
        double dx = x1 - x0, dy = y1 - y0, L = Math.Sqrt(dx * dx + dy * dy); if (L < 0.01) return; dx /= L; dy /= L; double nx = -dy * r, ny = dx * r, a = 0.5, ux = dx * r, uy = dy * r;
        // Yuvarlak uç eğri yerine üç kısa kenarla çizilir; bu boyda fark görünmez, çok daha hızlıdır.
        s.BeginFigure(new Point(x0 + nx, y0 + ny), true, true); s.LineTo(new Point(x1 + nx, y1 + ny), false, false); s.LineTo(new Point(x1 + nx * a + ux * 0.85, y1 + ny * a + uy * 0.85), false, false); s.LineTo(new Point(x1 - nx * a + ux * 0.85, y1 - ny * a + uy * 0.85), false, false); s.LineTo(new Point(x1 - nx, y1 - ny), false, false); s.LineTo(new Point(x0 - nx, y0 - ny), false, false); s.LineTo(new Point(x0 - nx * a - ux * 0.85, y0 - ny * a - uy * 0.85), false, false); s.LineTo(new Point(x0 + nx * a - ux * 0.85, y0 + ny * a - uy * 0.85), false, false);
    }

    // Disko: tavandan ipiyle aynalı top iner. Işınlar ve duvardaki benekler topun dönüşünden çıkar, iki sahne ışığı topu aydınlatır.
    public bool Parti; double disko, kure, vurus, vurusC, renkAn, topY = -2, topV, parilti; int say; readonly double[] enlem = new double[84], boylam = new double[84]; readonly Color[] cift = new Color[2], hedefRenk = new Color[2]; bool hazir;
    // Birlikte güzel duran, sahne filtresi gibi yumuşak ikililer.
    static readonly string[] ikili = { "#FFB765,#F0567F", "#5AD1C8,#8B74F2", "#FF8E6B,#8CCBFF", "#FFD58A,#C65BB4", "#F4738F,#6E8BFF", "#FFC27A,#4FB8C9" };
    static readonly Color Sicak = Color.FromRgb(0xFF, 0xF3, 0xDC);

    double AnaTon(Color q) { double r = q.R, g = q.G, b = q.B, m = Math.Max(r, Math.Max(g, b)), n = Math.Min(r, Math.Min(g, b)); if (m - n < 30) return -1; double h = m == r ? (g - b) / (m - n) : m == g ? 2 + (b - r) / (m - n) : 4 + (r - g) / (m - n); return (h * 60 + 360) % 360; }

    // Kapağın rengine en yakın ikiliyle başlar, sekiz vuruşta bir sonrakine geçer.
    void RenkSec()
    {
        int ilk = 0; double a = AnaTon(renk), en = 999; if (a >= 0) for (int i = 0; i < ikili.Length; i++) { double b = AnaTon(Tema.R(ikili[i].Split(new[] { (char)44 })[0])), f = Math.Abs(a - b); f = Math.Min(f, 360 - f); if (f < en) { en = f; ilk = i; } }
        var s = ikili[(ilk + say / 8) % ikili.Length].Split(new[] { (char)44 }); bool ters = say % 2 == 1; hedefRenk[ters ? 1 : 0] = Tema.R(s[0]); hedefRenk[ters ? 0 : 1] = Tema.R(s[1]);
    }

    void DiskoVur(int tur, double s)
    {
        if (tur == 2) { parilti = Math.Max(parilti, 0.5 * s); return; } if (tur == 0) { say++; if (say % 4 == 0) RenkSec(); }
        // Parlaklık sıçraması saniyede üçü geçmez; arada kalan vuruşlar yalnızca topu döndürür.
        if (zaman - renkAn > 0.34) { renkAn = zaman; vurus = Math.Max(vurus, 0.5 + 0.5 * s); } parilti = 1; kure += 0.05 + 0.08 * s;
        if (tur == 0 && topY > 0.4) { var p = Top(); double R = TopR; for (int i = 0; i < (int)(12 * s * Guc) && oklar.Count < 240; i++) { double a = A(0, Math.PI * 2), h = ActualHeight * A(0.25, 0.75); oklar.Add(new Ok { X = p.X + Math.Cos(a) * R, Y = p.Y + Math.Sin(a) * R, YX = Math.Cos(a), YY = Math.Sin(a), V = h * 4, Fren = 4, O = 1, Omur = A(0.6, 1.2), R = A(1.4, 3.2), Kuyruk = 0.035, Beyaz = 1, Kivir = A(-0.6, 0.6) }); } }
    }

    double TopR { get { return ActualHeight * 0.1; } }
    Point Top() { double y = ActualHeight * 0.25; return new Point(ActualWidth / 2 + Math.Sin(zaman * 0.9) * 7 * Math.Max(0, topY), -TopR * 1.6 + (y + TopR * 1.6) * topY); }

    void DiskoIlerle(double dt)
    {
        double h = Tarz == "Disko" || Tarz == "Karışık" && Parti ? 1 : 0; if (!hazir) { hazir = true; topY = 0; for (int i = 0; i < enlem.Length; i++) { enlem[i] = Math.Asin(-0.42 + 1.4 * (i + 0.5) / enlem.Length); boylam[i] = i * 2.39996; } RenkSec(); cift[0] = hedefRenk[0]; cift[1] = hedefRenk[1]; }
        // Top yaylanarak iner, parti bitince önce ışık söner sonra top yukarı çekilir.
        double hy = h > 0 ? 1 : disko > 0.25 ? 1 : 0; topV += ((hy - topY) * 22 - topV * (hy > 0 ? 5.2 : 9)) * dt; topY += topV * dt; disko += ((h > 0 ? Math.Max(0, Math.Min(1, (topY - 0.35) * 2)) : 0) - disko) * Math.Min(1, dt * (h > 0 ? 6 : 1.5));
        vurus *= Math.Exp(-3.6 * dt); parilti *= Math.Exp(-6 * dt); kure += dt * (Tempo > 0 ? 0.3 * Tempo / 120 : 0.1); if (disko < 0.004) disko = 0; double g = Math.Min(1, dt * 5); for (int i = 0; i < 2; i++) cift[i] = Karis(cift[i], hedefRenk[i], g);
    }

    public bool DiskoAcik { get { return Tarz == "Disko" || Parti; } }
    bool TopVar { get { return hazir && topY > 0.01; } }

    static Brush Yumusak(Color q, double a)
    {
        var f = new RadialGradientBrush(); foreach (var d in new[] { new[] { 0, 1.0 }, new[] { 0.3, 0.72 }, new[] { 0.6, 0.27 }, new[] { 0.82, 0.07 }, new[] { 1, 0.0 } }) f.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(255 * Math.Max(0, Math.Min(1, a * d[1]))), q.R, q.G, q.B), d[0])); f.Freeze(); return f;
    }

    // Kenarları sönen ışın: iç içe daralan kamalar.
    void Isin(DrawingContext c, Point p, double aci, double yari, double bas, double L, Color q, double al)
    {
        for (int j = 0; j < 3; j++)
        {
            double en = yari * (1 - j * 0.32), ba = bas * (1 - j * 0.32), a = al * (0.32 + 0.14 * j); var rk = Karis(q, Sicak, j * 0.28); double cx = Math.Cos(aci), sy = Math.Sin(aci); var f = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, Center = p, GradientOrigin = p, RadiusX = L, RadiusY = L };
            f.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(255 * a), rk.R, rk.G, rk.B), 0)); f.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(120 * a), rk.R, rk.G, rk.B), 0.35)); f.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(35 * a), rk.R, rk.G, rk.B), 0.7)); f.GradientStops.Add(new GradientStop(Color.FromArgb(0, rk.R, rk.G, rk.B), 1)); f.Freeze();
            var m = new StreamGeometry(); using (var s = m.Open()) { s.BeginFigure(new Point(p.X - sy * ba, p.Y + cx * ba), true, true); s.LineTo(new Point(p.X + Math.Cos(aci + en) * L, p.Y + Math.Sin(aci + en) * L), false, false); s.LineTo(new Point(p.X + Math.Cos(aci - en) * L, p.Y + Math.Sin(aci - en) * L), false, false); s.LineTo(new Point(p.X + sy * ba, p.Y - cx * ba), false, false); } m.Freeze(); c.DrawGeometry(f, null, m);
        }
    }

    static void Yildiz(DrawingContext c, Point p, double r, Brush f)
    {
        var g = new StreamGeometry(); double k = r * 0.07; using (var s = g.Open()) { s.BeginFigure(new Point(p.X, p.Y - r), true, true); s.QuadraticBezierTo(new Point(p.X + k, p.Y - k), new Point(p.X + r, p.Y), false, true); s.QuadraticBezierTo(new Point(p.X + k, p.Y + k), new Point(p.X, p.Y + r), false, true); s.QuadraticBezierTo(new Point(p.X - k, p.Y + k), new Point(p.X - r, p.Y), false, true); s.QuadraticBezierTo(new Point(p.X - k, p.Y - k), new Point(p.X, p.Y - r), false, true); } g.Freeze(); c.DrawGeometry(f, null, g);
    }

    void DiskoCiz(DrawingContext c)
    {
        double w = ActualWidth, h = ActualHeight, g = Math.Min(1.3, 0.6 + 0.4 * Guc), v = vurus, R = TopR; var p = Top();
        if (disko > 0)
        {
            // Odanın loşluğu: alttan ve yanlardan çok hafif renk.
            c.DrawEllipse(Yumusak(cift[1], disko * g * (0.16 + 0.16 * v)), null, new Point(w * 0.16, h * 1.06), w * 0.46, h * 0.5); c.DrawEllipse(Yumusak(cift[0], disko * g * (0.16 + 0.16 * v)), null, new Point(w * 0.84, h * 1.06), w * 0.46, h * 0.5);
            // Topu aydınlatan iki sahne ışığı.
            for (int i = 0; i < 2; i++) { var q = new Point(i == 0 ? w * 0.04 : w * 0.96, -10); double a = Math.Atan2(p.Y - q.Y, p.X - q.X), L = Math.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Y - q.Y) * (p.Y - q.Y)) * 1.25; Isin(c, q, a, 0.055, 4, L, cift[i], disko * g * (0.5 + 0.3 * v)); }
            // Toptan yansıyan ışınlar topla birlikte döner; bize bakanlar parlar.
            for (int i = 0; i < 18; i++) { double b = i * 2.39996 + kure, z_ = Math.Cos(b), sy = -0.3 + 1.9 * ((i * 7 % 18) + 0.5) / 18; if (z_ < -0.1) continue; double a = Math.Atan2(sy * 0.9, Math.Sin(b)); double al = disko * g * (0.3 + 0.55 * v) * Math.Min(1, z_ + 0.35); Isin(c, new Point(p.X + Math.Cos(a) * R * 0.8, p.Y + Math.Sin(a) * R * 0.8), a, 0.02 + 0.012 * (i % 3), 5, w * 0.62, i % 3 == 2 ? Sicak : cift[i % 2], al); }
            // Duvarda gezen benekler.
            var bf = new Brush[9]; for (int i = 0; i < 9; i++) bf[i] = Yumusak(i / 3 == 2 ? Sicak : cift[i / 3], disko * g * (0.32 + 0.26 * (i % 3)) * (0.75 + 0.5 * v));
            for (int i = 0; i < enlem.Length; i++) { double b = boylam[i] + kure, d = Math.Cos(b); if (d <= 0.04) continue; double sx = Math.Sin(b), sy = Math.Sin(enlem[i]), r = (13 + 7 * (i % 4)) * (0.95 + 0.15 * v); int n = i % 3 * 3 + (d > 0.7 ? 2 : d > 0.32 ? 1 : 0); c.PushTransform(new RotateTransform(Math.Atan2(sy * h * 0.75, sx * w * 0.6) * 57.3, p.X + sx * w * 0.6, p.Y + sy * h * 0.78)); c.DrawEllipse(bf[n], null, new Point(p.X + sx * w * 0.6, p.Y + sy * h * 0.78), r * (1 + 0.9 * Math.Sqrt(sx * sx + sy * sy)), r); c.Pop(); }
        }
        TopCiz(c, p, R, v);
    }

    static readonly Brush[] ayna = new Brush[4 * 12]; readonly Color[] aynaRenk = new Color[2];

    void TopCiz(DrawingContext c, Point p, double R, double v)
    {
        if (p.Y < -R * 1.2) return; if (disko > 0) c.DrawEllipse(Yumusak(Karis(cift[0], Sicak, 0.5), disko * (0.34 + 0.4 * v)), null, p, R * 2.7, R * 2.7); 
        var ip = new Pen(new SolidColorBrush(Color.FromArgb(200, 150, 152, 165)), 1.6); ip.Freeze(); c.DrawLine(ip, new Point(ActualWidth / 2, 0), new Point(p.X, p.Y - R * 1.04)); var ka = new SolidColorBrush(Color.FromRgb(96, 98, 112)); ka.Freeze(); c.DrawRoundedRectangle(ka, null, new Rect(p.X - R * 0.14, p.Y - R * 1.1, R * 0.28, R * 0.16), 3, 3);
        var zm = new RadialGradientBrush(Color.FromRgb(58, 60, 76), Color.FromRgb(13, 14, 22)) { GradientOrigin = new Point(0.36, 0.3) }; zm.Freeze(); c.DrawEllipse(zm, null, p, R, R);
        var sk = new StreamGeometry[4 * 12]; var kl = new StreamGeometryContext[4 * 12]; const int S = 15; Point en = p; double enP = 0, en2P = 0; Point en2 = p;
        for (int s = 0; s < S; s++)
        {
            double e0 = Math.PI * ((s + 0.07) / S - 0.5), e1 = Math.PI * ((s + 0.93) / S - 0.5), em = (e0 + e1) / 2; int n = Math.Max(5, (int)Math.Round(2 * S * Math.Cos(em))); double ad = 2 * Math.PI / n, c0 = Math.Cos(e0), c1 = Math.Cos(e1), y0 = Math.Sin(e0), y1 = Math.Sin(e1);
            for (int k = 0; k < n; k++)
            {
                double b = k * ad + kure * 1.0, z_ = Math.Cos(b) * Math.Cos(em); if (z_ < 0.03) continue; double nx = Math.Sin(b) * Math.Cos(em), ny = Math.Sin(em);
                // Her ayna biraz farklı açıda durur, bu yüzden sırayla parlar.
                int kod = (k * 73 + s * 151) % 97; double jx = nx + (kod % 11 - 5) * 0.022, jy = ny + (kod % 7 - 3) * 0.026, l0 = Math.Max(0, -jx * 0.62 - jy * 0.5 + z_ * 0.6), l1 = Math.Max(0, jx * 0.62 - jy * 0.5 + z_ * 0.6), oda = 0.5 + 0.5 * Math.Sin(jx * 9 + jy * 7 + kod);
                double p0 = Math.Pow(l0, 14), p1 = Math.Pow(l1, 14), kiv = kod % 13 == (int)(kure * 9) % 13 ? 0.55 * parilti + 0.2 : 0, isik = 0.12 + 0.2 * z_ + 0.17 * oda * z_ + (disko * (0.75 + 0.35 * v) + 0.12) * (p0 + p1) * 0.95 + kiv * disko;
                int rk = isik > 0.92 ? 3 : p0 > p1 && p0 > 0.12 || p1 <= 0.12 && oda > 0.72 ? 0 : p1 > 0.12 || oda < 0.22 ? 1 : 2, sv = Math.Max(0, Math.Min(11, (int)(isik * 11))), q = rk * 12 + sv; if (kl[q] == null) { sk[q] = new StreamGeometry(); kl[q] = sk[q].Open(); }
                double b0 = b - ad * 0.45, b1 = b + ad * 0.45; kl[q].BeginFigure(new Point(p.X + Math.Sin(b0) * c0 * R, p.Y + y0 * R), true, true); kl[q].LineTo(new Point(p.X + Math.Sin(b1) * c0 * R, p.Y + y0 * R), false, false); kl[q].LineTo(new Point(p.X + Math.Sin(b1) * c1 * R, p.Y + y1 * R), false, false); kl[q].LineTo(new Point(p.X + Math.Sin(b0) * c1 * R, p.Y + y1 * R), false, false);
                if (isik > enP) { en2 = en; en2P = enP; enP = isik; en = new Point(p.X + nx * R, p.Y + ny * R); }
            }
        }
        if (ayna[0] == null || aynaRenk[0] != cift[0] || aynaRenk[1] != cift[1]) { aynaRenk[0] = cift[0]; aynaRenk[1] = cift[1]; for (int i = 0; i < ayna.Length; i++) { double l = (i % 12 + 1) / 12.0; int r = i / 12; var q = r == 3 ? Sicak : r == 2 ? Color.FromRgb(206, 210, 226) : Karis(cift[r], Color.FromRgb(214, 218, 232), 0.35); q = l < 0.75 ? Karis(Color.FromRgb(16, 17, 28), q, l / 0.75) : Karis(q, Colors.White, (l - 0.75) * 2.4); var f = new SolidColorBrush(q); f.Freeze(); ayna[i] = f; } }
        for (int i = 0; i < kl.Length; i++) if (kl[i] != null) { kl[i].Close(); sk[i].Freeze(); c.DrawGeometry(ayna[i], null, sk[i]); }
        if (disko > 0.1) { double a = disko * (0.7 + 0.3 * parilti); var f = Yumusak(Colors.White, a); Yildiz(c, en, R * (0.45 + 0.75 * v), f); if (en2P > 0.6) Yildiz(c, en2, R * (0.25 + 0.4 * v), f); }
    }

    Point Kose(int i) { return new Point(i % 2 == 0 ? 0 : ActualWidth, i < 2 ? ActualHeight : 0); }

    public void Bolum(double yogunluk, double yukselis, bool parti) { yog += (yogunluk - yog) * 0.08; yuk = yukselis; Parti = parti; }

    public void Patla()
    {
        double w = ActualWidth, h = ActualHeight; if (w == 0) return; patlak = 4; yog = 1; vurus = 1; vurusC = 1; sok = 1; for (int i = 0; i < 48; i++) { tepe[i] = Math.Min(1.15, tepe[i] * 1.5 + 0.12); tepeV[i] = 0; } boyV += 4.5; parilti = 1; say = (say / 8 + 1) * 8; RenkSec(); double kg = Math.Sqrt(w * w + h * h) / 2;
        for (int i = 0; i < 4; i++) { var p = Kose(i); if (Tarz == "Karışık" || Tarz == "Fırlayan") At(p.X, p.Y, w / 2, h / 2, 0.7, (int)(12 * (0.6 + 0.4 * Guc)), kg * 0.95, 13, 4.2, 1.25, 0.15, 0); if (Tarz == "Dalga") { dalgalar.Add(new Dalga { P = p, G = 1.5 }); dalgalar.Add(new Dalga { P = p, G = 1.1, T = -0.12 }); } Yonelt(i, 1); }
        if (zaman - sonParlak > 0.33) { sonParlak = zaman; for (int i = 0; i < 4; i++) isiklar.Add(new Parla { P = Kose(i), O = 1, G = 1.5 }); }
    }

    // Işın köşeden ekranın içine bakan yeni bir açıya sıçrar.
    void Yonelt(int i, double o) { var p = Kose(i); double ana = Math.Atan2(ActualHeight / 2 - p.Y, ActualWidth / 2 - p.X); huzme[i].H = ana + A(-0.5, 0.5); if (huzme[i].O <= 0.02) huzme[i].A = huzme[i].H + A(-0.3, 0.3); huzme[i].O = Math.Max(huzme[i].O, o); }

    public void Vur(int tur, double s)
    {
        // Yükselişte ışıklar geri çekilir ki patlama fark edilsin; sakin bölümde ziller sayılmaz.
        if (yuk > 0.25 && tur != 2) s *= 0.5; if (tur == 2 && (yog < 0.35 && Tarz == "Karışık" || yuk > 0.25)) return; sayac++; if (tur == 0) { vurusC = Math.Max(vurusC, s); boyV += 2.6 * s; } if (disko > 0.2) DiskoVur(tur, s); if (disko < 0.2 && Tarz == "Karışık" && yog < 0.4) s *= 0.55; bool dort = yog > 0.7 || patlak > 0;
        if (tur < 2 && isinVar) for (int i = 0; i < 4; i++) if (dort || i % 2 == sayac % 2) Yonelt(i, (tur == 0 ? 0.45 : 0.3) + 0.5 * s);
        if (tur < 2 && dalgaVar && (tur == 0 || Tarz == "Dalga")) for (int i = 0; i < 4; i++) if (tur == 0 ? (i < 2 || dort) : i >= 2) dalgalar.Add(new Dalga { P = Kose(i), G = (tur == 0 ? 1 : 0.6) * Math.Pow(s, 1.2) });
        if (tur == 0 && !okVar && zaman - sonParlak > 0.33) { sonParlak = zaman; for (int i = 0; i < 2; i++) isiklar.Add(new Parla { P = Kose(i), O = 1, G = 0.6 * s }); }
        if (!okVar) return;
        double w = ActualWidth, h = ActualHeight; if (w == 0) return; double kg = Math.Sqrt(w * w + h * h) / 2, b = Math.Pow(s, 1.3);
        // Şarkının o anki hâline göre: sakin bölümden patlamaya geçince atış büyür.
        double sicrama = Math.Max(1, Math.Min(1.7, 0.75 + enerji / Math.Max(0.08, uzun) * 0.35)); b *= sicrama;
        if (tur == 0)
        {
            if (disko > 0.5) b *= 0.6; int n = (int)Math.Round((4 + 9 * b) * (0.6 + 0.4 * Guc)); double yol = kg * (0.22 + 0.5 * b) * Math.Min(1.35, 0.55 + 0.45 * Guc), r = (4 + 7 * b) * (0.7 + 0.3 * Guc);
            At(0, h, w * 0.5, h * 0.42, 0.55, n, yol, r, 5.2, 0.85, 0.13, 0); At(w, h, w * 0.5, h * 0.42, 0.55, n, yol, r, 5.2, 0.85, 0.13, 0); At(0, 0, w * 0.5, h * 0.55, 0.5, n * 2 / 3, yol * 0.8, r * 0.85, 5.2, 0.8, 0.13, 0); At(w, 0, w * 0.5, h * 0.55, 0.5, n * 2 / 3, yol * 0.8, r * 0.85, 5.2, 0.8, 0.13, 0);
            if (zaman - sonParlak > 0.33) { sonParlak = zaman; foreach (var p in new[] { new Point(0, h), new Point(w, h), new Point(0, 0), new Point(w, 0) }) isiklar.Add(new Parla { P = p, O = 1, G = (p.Y > 0 ? 1 : 0.7) * b }); }
        }
        else if (tur == 1)
        {
            int n = (int)Math.Round((5 + 8 * b) * (0.6 + 0.4 * Guc)); double yol = w * (0.12 + 0.2 * b) * Math.Min(1.4, 0.55 + 0.45 * Guc), y = h * A(0.3, 0.7);
            At(0, y, w, y, 0.75, n, yol, 3.4 + 3 * b, 7.5, 0.5, 0.075, 0.55); At(w, y, 0, y, 0.75, n, yol, 3.4 + 3 * b, 7.5, 0.5, 0.075, 0.55);
        }
        else
        {
            int n = 1 + (int)(3 * b * Guc); double yol = kg * (0.16 + 0.26 * b); bool sol = z.Next(2) == 0;
            At(sol ? 0 : w, 0, w * 0.5, h * 0.4, 0.7, n, yol, 1.7 + b, 8.5, 0.38, 0.05, 1); At(sol ? w : 0, 0, w * 0.5, h * 0.4, 0.7, n / 2, yol, 1.7 + b, 8.5, 0.38, 0.05, 1);
        }
    }

    public void Ilerle(double dt, float[] b)
    {
        dt = Math.Min(dt, 0.05); zaman += dt; double top = (b[0] * 1.5 + b[1] + b[2] + b[3] + b[4]) / 5.5; enerji += (top - enerji) * Math.Min(1, dt * 5); uzun += (top - uzun) * Math.Min(1, dt * 0.22); patlak = Math.Max(0, patlak - dt);
        // Gerilim birikirken ekrandaki zerreler köşelere doğru emilir.
        if (yuk > 0.03 && ActualWidth > 0) { toplanma += dt * (14 + 70 * yuk) * Guc; while (toplanma > 1) { toplanma--; var p = Kose(z.Next(4)); double a = Math.Atan2(ActualHeight / 2 - p.Y, ActualWidth / 2 - p.X) + A(-0.7, 0.7), g = A(160, 420 + 260 * yuk); oklar.Add(new Ok { X = p.X + Math.Cos(a) * g, Y = p.Y + Math.Sin(a) * g, YX = -Math.Cos(a), YY = -Math.Sin(a), V = g / 0.5, Fren = 0.1, O = 0.95, Omur = 0.5, R = A(1.2, 2.6), Kuyruk = 0.05, Beyaz = 1 }); } }
        for (int i = dalgalar.Count - 1; i >= 0; i--) if ((dalgalar[i].T += dt / 0.8) >= 1) dalgalar.RemoveAt(i);
        los += (1 - los) * Math.Min(1, dt * 1.8); vurusC *= Math.Exp(-7 * dt); sok *= Math.Exp(-2.4 * dt); if (Cubuk != null) for (int i = 0; i < 48; i++) { double v = Math.Min(1.15, Cubuk[i] * (1 + 0.22 * vurusC + 0.5 * sok)); if (v >= tepe[i]) { tepe[i] = v; tepeV[i] = 0; } else { tepeV[i] += 1.7 * dt; tepe[i] = Math.Max(0, tepe[i] - tepeV[i] * dt); } }
        HalkaIlerle(dt); DiskoIlerle(dt); bool huz = disko > 0 || TopVar; foreach (var q in huzme) { q.V += ((q.H - q.A) * 260 - q.V * 24) * dt; q.A += q.V * dt; q.O *= Math.Exp(-2.6 * dt); if (q.O > 0.02) huz = true; else q.O = 0; }
        bool vardi = oklar.Count > 0 || isiklar.Count > 0 || dalgalar.Count > 0 || huz || yuk > 0.02 || ciziliydi; ciziliydi = oklar.Count > 0 || isiklar.Count > 0 || dalgalar.Count > 0 || huz || yuk > 0.02;
        for (int i = oklar.Count - 1; i >= 0; i--) { var o = oklar[i]; o.X += o.YX * o.V * dt; o.Y += o.YY * o.V * dt; double a = o.Kivir * dt, c = Math.Cos(a), s = Math.Sin(a), x = o.YX; o.YX = x * c - o.YY * s; o.YY = x * s + o.YY * c; o.V *= Math.Exp(-o.Fren * dt); if ((o.O -= dt / o.Omur) <= 0) oklar.RemoveAt(i); }
        for (int i = isiklar.Count - 1; i >= 0; i--) if ((isiklar[i].O -= dt / 0.42) <= 0) isiklar.RemoveAt(i);
        InvalidateVisual();
    }

    // Her parçaya ayrı saydamlık vermek ekran kartını boğuyor. Aynı renk ve saydamlıktakiler tek şekilde toplanıp bir kerede çizilir.
    const int D = 16; readonly StreamGeometry[] sekil = new StreamGeometry[3 * D]; readonly StreamGeometryContext[] kalem = new StreamGeometryContext[3 * D]; readonly Brush[] firca = new Brush[3 * D]; readonly Brush[] hale = new Brush[12]; Color fircaRenk;

    void Fircalar()
    {
        var et = disko > 0.5 ? Karis(hedefRenk[0], Sicak, 0.25) : renk; if (firca[0] != null && fircaRenk == et) return; fircaRenk = et; var rk = new[] { Karis(et, Color.FromRgb(20, 22, 40), 0.3), et, Karis(et, Colors.White, 0.62) };
        for (int i = 0; i < firca.Length; i++) { var c = rk[i / D]; var f = new SolidColorBrush(Color.FromArgb((byte)(255 * (i % D + 1) / D), c.R, c.G, c.B)); f.Freeze(); firca[i] = f; }
        for (int i = 0; i < hale.Length; i++) { double a = 0.75 * (i + 1) / hale.Length; var q = new RadialGradientBrush(); foreach (var d in new[] { new[] { 0, 1.0 }, new[] { 0.25, 0.55 }, new[] { 0.55, 0.18 }, new[] { 1, 0.0 } }) q.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(255 * d[1] * a), et.R, et.G, et.B), d[0])); q.Freeze(); hale[i] = q; }
    }

    protected override void OnRender(DrawingContext c)
    {
        Fircalar(); Karart(c); CubukCiz(c); HalkaCiz(c); if (TopVar) DiskoCiz(c);
        foreach (var p in isiklar) { double a = 0.62 * p.O * p.O * Math.Min(1.1, 0.35 + p.G) / 0.75, r = (190 + 330 * p.G) * (1.15 - 0.15 * p.O) * (0.7 + 0.3 * Guc); int s = (int)Math.Round(a * hale.Length) - 1; if (s >= 0) c.DrawEllipse(hale[Math.Min(hale.Length - 1, s)], null, p.P, r, r); }
        if (yuk > 0.03) for (int i = 0; i < 4; i++) { double r = 90 + 260 * yuk; c.DrawEllipse(hale[Math.Min(hale.Length - 1, (int)(yuk * 9))], null, Kose(i), r, r); }
        double kg = Math.Sqrt(ActualWidth * ActualWidth + ActualHeight * ActualHeight) / 2;
        for (int i = 0; i < 4; i++)
        {
            var q = huzme[i]; if (q.O <= 0.02) continue; var p = Kose(i); double L = kg * 1.25;
            // Sahne ışını: geniş soluk hale, dar parlak öz.
            for (int j = 0; j < 2; j++)
            {
                double en = j == 0 ? 0.075 : 0.026, al = q.O * (j == 0 ? 0.3 : 0.55); var rk = j == 0 ? renk : acik; var f = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, Center = p, GradientOrigin = p, RadiusX = L, RadiusY = L }; f.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(255 * al), rk.R, rk.G, rk.B), 0)); f.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(120 * al), rk.R, rk.G, rk.B), 0.45)); f.GradientStops.Add(new GradientStop(Color.FromArgb(0, rk.R, rk.G, rk.B), 1)); f.Freeze();
                var g = new StreamGeometry(); using (var s = g.Open()) { s.BeginFigure(p, true, true); s.LineTo(new Point(p.X + Math.Cos(q.A - en) * L, p.Y + Math.Sin(q.A - en) * L), false, false); s.LineTo(new Point(p.X + Math.Cos(q.A + en) * L, p.Y + Math.Sin(q.A + en) * L), false, false); } g.Freeze(); c.DrawGeometry(f, null, g);
            }
        }
        foreach (var d in dalgalar)
        {
            if (d.T <= 0) continue; double e = 1 - Math.Pow(1 - d.T, 3), r = kg * (0.2 + 0.5 * d.G) * (0.6 + 0.4 * Guc) * e, s = (1 - d.T) * (1 - d.T); int a = Math.Min(D - 1, (int)(s * Math.Min(1, d.G) * D));
            c.DrawEllipse(null, new Pen(firca[D + a], 3 + 24 * s * d.G), d.P, r, r); c.DrawEllipse(null, new Pen(firca[2 * D + a], 1 + 5 * s * d.G), d.P, r, r);
        }
        for (int kat = 0; kat < 4; kat++)
        {
            foreach (var o in oklar)
            {
                // Hızlıyken uzun bir kuyruklu yıldız, yavaşlayınca damlaya döner.
                double sol = Math.Min(1, o.O * 2.2), r = o.R * (0.35 + 0.65 * Math.Min(1, o.O * 1.6)), boy = Math.Max(r * 1.5, Math.Min(620, o.V * o.Kuyruk)); bool zil = o.Beyaz > 0.8;
                if (kat == 0) Kuyrukla(1, sol * 0.1, o, r * 2.9, boy * 1.1); else if (kat == 1) Kuyrukla(1, sol * 0.2, o, r * 1.9, boy * 1.05); else if (kat == 2) Kuyrukla(zil ? 2 : 1, sol * 0.6, o, r, boy * 0.95); else Kuyrukla(2, sol, o, r * 0.5, boy * 0.7);
            }
            for (int i = 0; i < sekil.Length; i++) if (kalem[i] != null) { kalem[i].Close(); sekil[i].Freeze(); c.DrawGeometry(firca[i], null, sekil[i]); kalem[i] = null; sekil[i] = null; }
        }
    }

    void Kuyrukla(int rk, double saydam, Ok o, double r, double boy)
    {
        int n = rk * D + Math.Max(0, Math.Min(D - 1, (int)Math.Round(saydam * D) - 1)); var s = kalem[n]; if (s == null) { sekil[n] = new StreamGeometry { FillRule = FillRule.Nonzero }; s = kalem[n] = sekil[n].Open(); }
        double nx = -o.YY * r, ny = o.YX * r, kx = o.X - o.YX * boy, ky = o.Y - o.YY * boy, ox = o.X - o.YX * boy * 0.35, oy = o.Y - o.YY * boy * 0.35, ux = o.X + o.YX * r * 1.33, uy = o.Y + o.YY * r * 1.33;
        s.BeginFigure(new Point(kx, ky), true, true); s.QuadraticBezierTo(new Point(ox + nx * 0.9, oy + ny * 0.9), new Point(o.X + nx, o.Y + ny), false, true); s.BezierTo(new Point(ux + nx, uy + ny), new Point(ux - nx, uy - ny), new Point(o.X - nx, o.Y - ny), false, true); s.QuadraticBezierTo(new Point(ox - nx * 0.9, oy - ny * 0.9), new Point(kx, ky), false, true);
    }
}

class Dinleme : Window
{
    [StructLayout(LayoutKind.Sequential)] struct Pay { public int L, R, T, B; }
    [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref Pay p);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint k, byte a, uint f);
    [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h, uint a);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr s, int x, int y, int w, int b, uint f);
    public readonly Isik Isik = new Isik(); public Kedi Kedi; public readonly Iskelet Iskelet = new Iskelet(); public readonly Araba Araba = new Araba(); public readonly Para Para = new Para(); public readonly Dalgic Dalgic = new Dalgic(); readonly Duyarga yBas = new Duyarga(0, 6), yOrta = new Duyarga(12, 26); public Ritim R { get { return din.Ritim; } } readonly Dinleyici din = new Dinleyici(); readonly System.Diagnostics.Stopwatch saat = System.Diagnostics.Stopwatch.StartNew(); readonly int[] sonAtak = new int[3]; int sonPat; TimeSpan son; Yay belir; bool kapaniyor;
    public Func<double, float[]> Sahte;
    public static double Guc { get { var g = Ayar.Al("dinlemeguc", "Orta"); return g == "Hafif" ? 0.5 : g == "Güçlü" ? 1.7 : 1; } }

    public Dinleme(bool gizle)
    {
        // Tam ekran saydam pencere normalde çok yavaştır; saydamlığı ekran kartı yapsın diye katmanlı WPF penceresi kullanılmaz.
        Title = "Şarkı dinleme modu"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true; Background = Brushes.Transparent; Focusable = false; IsHitTestVisible = false;
        WindowStartupLocation = WindowStartupLocation.Manual; double s = Win.Olcek; var e = Win.Ekran; Left = e.Left / s; Top = e.Top / s; Width = e.Width / s; Height = e.Height / s; var ic = new System.Windows.Controls.Grid(); ic.Children.Add(Isik); ic.Children.Add(Dalgic); ic.Children.Add(Araba); ic.Children.Add(Iskelet); ic.Children.Add(Para); if (Ayar.Al("djkedi", "1") == "1") { 
            Kedi = new Kedi { Width = Height * 0.6, HorizontalAlignment = HorizontalAlignment.Center }; ic.Children.Add(Kedi); } Content = ic; Isik.Guc = Guc; Isik.Tarz = Ayar.Al("dinletarz", "Karışık"); Isik.Opacity = 0;
        SourceInitialized += delegate
        {
            var k = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle); k.CompositionTarget.BackgroundColor = Colors.Transparent; k.AddHook(delegate(IntPtr hw, int m, IntPtr a, IntPtr b, ref bool tamam) { if (m == 0x84) { tamam = true; return (IntPtr)(-1); }
                // WPF, katmanlı pencere biçimini (0x80000) sessizce siler; o olmadan tıklamalar başka programlara geçmez. Biçim değişirken geri konur.
                if (m == 0x7C && a.ToInt64() == -20 && gecirgen) { Marshal.WriteInt32(b, 4, Marshal.ReadInt32(b, 4) | 0x80000 | 0x20); tamam = true; } return IntPtr.Zero; });
            var p = new Pay { L = -1, R = -1, T = -1, B = -1 }; DwmExtendFrameIntoClientArea(k.Handle, ref p); if (gizle) SetWindowDisplayAffinity(k.Handle, 0x11);
        };
        belir = new Yay(0, 0.7, 1, 0.005, x => { Isik.Opacity = Math.Max(0, Math.Min(1, x)); Dalgic.Opacity = Iskelet.Opacity = Araba.Opacity = Para.Opacity = Isik.Opacity; if (kapaniyor && x < 0.02 && (Kedi == null || Kedi.Bitti)) Bitir(); });
    }

    // Adaların arkasında durur, ışık düğmelerin üstünü örtmez.
    public void Basla(IntPtr on)
    {
        Show(); var bh = new WindowInteropHelper(this).Handle;
        // WPF gösterirken stilleri sıfırladığı için tıklama geçirgenliği pencere açıldıktan sonra verilir.
        gecirgen = true; Win.SetWindowLong(bh, -20, Win.GetWindowLong(bh, -20) | 0x80000 | 0x20 | 0x80 | 0x08000000); SetLayeredWindowAttributes(bh, 0, 255, 2); if (on != IntPtr.Zero) SetWindowPos(new WindowInteropHelper(this).Handle, on, 0, 0, 0, 0, 0x13); if (Sahte == null) din.Ac(true); CompositionTarget.Rendering += Kare; if (SystemParameters.ClientAreaAnimation) belir.Git(1); else belir.Zorla(1); }
    public void Bitis() { if (kapaniyor) return; kapaniyor = true; if (Kedi != null) Kedi.Kapan(); if (SystemParameters.ClientAreaAnimation) belir.Git(0); else Bitir(); }
    bool gecirgen; bool bitti; public void Bitir() { if (bitti) return; bitti = true; CompositionTarget.Rendering -= Kare; din.Ac(false); Close(); }

    public double SahteEvre; int sonV; double sonKik = -9, sonTr = -9;
    void Ver(int tur, double s) { Isik.Vur(tur, s); if (Kedi != null) Kedi.Vur(tur, s); if (tur == 0 && !kapaniyor) { Iskelet.Vur(); Araba.Vur(s); Para.Vur(s); } }
    public void Patlat() { Isik.Patla(); if (Kedi != null) Kedi.Selam(); if (kapaniyor) return; Araba.Basla(); Para.Basla(); }

    // Tempo tutuyorsa ana hareket vuruşun kendisidir; trampet ve zil de ancak ritmin ızgarasına düşerse sayılır.
    // Tempo yoksa (serbest çalınan bölüm) yalnızca belirgin ses patlamalarına tepki verilir.
    void Vuruslar(Ritim r)
    {
        bool b0 = r.Atak[0] != sonAtak[0], b1 = r.Atak[1] != sonAtak[1], b2 = r.Atak[2] != sonAtak[2]; for (int i = 0; i < 3; i++) sonAtak[i] = r.Atak[i]; double t = zaman.Elapsed.TotalSeconds;
        Isik.Tempo = r.Tutuyor ? r.T.Bpm : 0;
        if (r.Tutuyor)
        {
            if (r.T.Vurus != sonV) { sonV = r.T.Vurus; double s = Math.Max(0.35, Math.Max(r.Bant[0], 0.75 * r.T.SonSiddet)); if (r.Yogunluk < 0.2) s *= 0.6; Ver(0, Math.Min(1, s)); sonKik = t; }
            else if (b0 && r.Siddet[0] > 0.6 && r.T.Izgarada(2, 0.045) && t - sonKik > 0.16) { Ver(0, 0.45 * r.Siddet[0]); sonKik = t; }
            if (b1 && r.T.Izgarada(2, 0.06) && t - sonTr > 0.2) { Ver(1, r.Siddet[1]); sonTr = t; } if (b2 && r.T.Izgarada(4, 0.045)) Ver(2, r.Siddet[2]);
        }
        else { if (r.T != null) sonV = r.T.Vurus; if (b0 && r.Siddet[0] > 0.55 && t - sonKik > 0.3) { Ver(0, r.Siddet[0]); sonKik = t; } if (b1 && r.Siddet[1] > 0.6 && t - sonTr > 0.35) { Ver(1, r.Siddet[1]); sonTr = t; } }
    }
    readonly System.Diagnostics.Stopwatch zaman = System.Diagnostics.Stopwatch.StartNew();

    void Kare(object o, EventArgs e)
    {
        var an = ((RenderingEventArgs)e).RenderingTime; if (an == son) return; double dt = saat.Elapsed.TotalSeconds; if (dt < 0.0065) return; son = an; saat.Restart(); var r = din.Ritim;
        if (Isik.Cubuk == null) Isik.Cubuk = r.Cubuk; if (Isik.DalgaKaynak == null) Isik.DalgaKaynak = r.DalgaAl; if (Sahte == null) { Isik.Bolum(r.Yogunluk, r.Yukselis, r.Parti); if (r.Patlama != sonPat) { sonPat = r.Patlama; Patlat(); } } if (Sahte == null) Vuruslar(r); Araba.Ilerle(dt, r.Tutuyor ? r.T.Bpm : 0); Para.Ilerle(dt); Iskelet.Ilerle(dt); yBas.Ilerle(dt, Isik.Cubuk); yOrta.Ilerle(dt, Isik.Cubuk); Dalgic.Ilerle(dt, r.Tutuyor, r.Tutuyor ? r.T.Vurus : 0, r.Tutuyor ? r.T.Evre : 0, yBas.X, yOrta.X); if (Kedi != null) { Kedi.Ilerle(dt, Isik.DiskoAcik, r.Tutuyor ? r.T.Evre : SahteEvre, r.Tutuyor || Sahte != null, Isik.Cubuk); if (kapaniyor && Kedi.Bitti && Isik.Opacity < 0.05) { Bitir(); return; } } Isik.Ilerle(dt, Sahte != null ? Sahte(dt) : r.Bant);
    }
}
