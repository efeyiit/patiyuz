// Ekranın üst kenarına yapışmış sıvı. Sol, alt ve sağ kenarı tek bir yüzeydir ve dalga denklemiyle hareket eder:
// bas bütün kenarları iter, ortalar gezen dalga, tizler ince ve hızlı kırışık yapar, sert vuruşlar damla koparır.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

class Sivi : FrameworkElement
{
    const int N = 168; const double Adim = 1 / 240.0;
    readonly double[] y = new double[N], v = new double[N], ince = new double[N], uc = new double[N]; readonly Random zar = new Random(7); double birikim, zaman, guc, parlak, enerji, tizOnce, ton;
    class Damla { public double X, Y, V, R, T; public bool Koptu; } readonly List<Damla> damlalar = new List<Damla>(); Point[] dis;
    // Boyut yay gibi hedefe gider, açılırken hafif taşar.
    public double Yari = 0, Derin = 0; double yariV, derinV; public double HedefYari = 58, HedefDerin = 38;
    public bool Coskulu = true; Color renk = Color.FromRgb(0xD9, 0xDC, 0xE0);
    public Color Renk { set { renk = value; } }
    public bool Durgun { get { if (damlalar.Count > 0 || enerji > 0.01 || Math.Abs(Yari - HedefYari) > 0.2 || Math.Abs(Derin - HedefDerin) > 0.2) return false; for (int i = 0; i < N; i++) if (Math.Abs(y[i]) > 0.15 || Math.Abs(v[i]) > 2) return false; return true; } }

    public Sivi() { for (int i = 0; i < N; i++) { double u = i / (N - 1.0); uc[i] = Yumusak(u / 0.13) * Yumusak((1 - u) / 0.13); } }
    static double Yumusak(double x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
    static double Cik(double u, double m, double g) { double a = (u - m) / g; return Math.Exp(-a * a / 2); }

    public void Vur(double s)
    {
        guc = Math.Max(guc, s); double k = Coskulu ? 1.5 : 0.75, kay = (zar.NextDouble() - 0.5) * 0.12;
        // Vuruş altın ortasını ve iki yanı birlikte dışarı iter, aralarını içeri çeker.
        for (int i = 0; i < N; i++) { double u = i / (N - 1.0) - kay; v[i] += s * k * (330 * Cik(u, 0.5, 0.075) + 230 * Cik(u, 0.17, 0.05) + 230 * Cik(u, 0.83, 0.05) - 110 * Cik(u, 0.33, 0.045) - 110 * Cik(u, 0.67, 0.045)); }
        int n = s < 0.5 ? 0 : Coskulu ? 2 + (s > 0.8 ? 2 : 0) : 1; for (int d = 0; d < n && damlalar.Count < (Coskulu ? 14 : 4); d++) Kopar(130 + 170 * s * zar.NextDouble(), 2.4 + 3.2 * zar.NextDouble());
    }

    void Kopar(double hiz, double r) { double x = (zar.NextDouble() + zar.NextDouble() - 1) * 0.85; damlalar.Add(new Damla { X = x, V = hiz, R = r, T = (x + 1) / 2 }); }

    public void Ilerle(double dt, float[] b)
    {
        birikim += Math.Min(dt, 0.05); while (birikim >= Adim) { birikim -= Adim; Coz(b); }
        if (Coskulu && b[4] > 0.55 && b[4] - tizOnce > 0.16 && damlalar.Count < 14) Kopar(110 + 90 * b[4], 1.4 + zar.NextDouble() * 1.4); tizOnce = b[4];
        // Dalga sayısı çevre uzunluğuna göre: küçükken testere gibi sivrilmesin.
        double k = Coskulu ? 1 : 0.35, p = 2 * Math.PI, bolme = Math.Max(5, Math.Min(15, (2 * Yari + 2 * Derin) / 34)); k *= 0.65 + 0.35 * bolme / 15;
        for (int i = 0; i < N; i++) { double u = i / (N - 1.0), t = Math.Sin(p * bolme * u + zaman * 27); ince[i] = uc[i] * k * (7.5 * b[4] * t * t * t + 4.5 * b[3] * Math.Sin(p * bolme * 0.6 * u - zaman * 19) + 2.5 * b[3] * Math.Sin(p * bolme * 1.4 * u + zaman * 31)); }
        InvalidateVisual();
    }

    void Coz(float[] b)
    {
        double top = (b[0] * 1.5 + b[1] + b[2] + b[3] + b[4]) / 5.5; enerji += (top - enerji) * 0.02; zaman += Adim * (0.75 + 0.7 * enerji); ton += Adim * (0.05 + 0.25 * enerji); guc *= 0.985; parlak += ((b[0] * 0.7 + guc * 0.5) - parlak) * 0.05;
        yariV += ((HedefYari - Yari) * 210 - yariV * 21) * Adim; Yari += yariV * Adim; derinV += ((HedefDerin - Derin) * 210 - derinV * 21) * Adim; Derin += derinV * Adim;
        double c = 9000, k = Coskulu ? 1.7 : 0.7, once = y[0], p = 2 * Math.PI, bas = b[0] * b[0] * (0.6 + 0.4 * Math.Sin(zaman * 33)), ort = 0;
        for (int i = 0; i < N; i++)
        {
            double u = i / (N - 1.0), sol = i > 0 ? once : 0, sag = i < N - 1 ? y[i + 1] : 0; once = y[i];
            double it = bas * (900 * Cik(u, 0.5, 0.11) + 620 * Cik(u, 0.17, 0.06) + 620 * Cik(u, 0.83, 0.06)) + 620 * b[1] * Math.Sin(p * 2.5 * u + zaman * 5) + 640 * b[2] * Math.Sin(p * 5 * u - zaman * 9);
            v[i] += (c * (sol + sag - 2 * y[i]) - 88 * y[i] + it * k - 4.6 * v[i]) * Adim;
        }
        // Sıvı eksilmez: bir yer çıkınca başka yer çekilir.
        for (int i = 0; i < N; i++) { y[i] += v[i] * Adim; ort += y[i]; } ort = ort / N * 0.015; for (int i = 0; i < N; i++) y[i] -= ort;
        for (int i = damlalar.Count - 1; i >= 0; i--)
        {
            var d = damlalar[i]; double yz = Yuzey(d.X); d.V -= 560 * Adim; d.Y += d.V * Adim; if (d.Y > yz + d.R * 2.4) d.Koptu = true;
            if (d.V < 0 && d.Y < yz - d.R) { int m = (int)((0.5 - d.X * 0.24) * (N - 1)); for (int j = Math.Max(0, m - 3); j <= Math.Min(N - 1, m + 3); j++) v[j] -= 24 * d.R / (1 + Math.Abs(j - m)); damlalar.RemoveAt(i); }
        }
    }

    double Sinirla(double d) { double s = Coskulu ? 25 : 13; return d < 0 ? 7 * Math.Tanh(d / 7) : s * Math.Tanh(d / s); }

    // Damlanın bağlı olduğu alt yüzey, tabana göre.
    double Yuzey(double x)
    {
        if (dis == null) return 0; double hedef = ActualWidth / 2 + x * Yari * 0.92, en = 0; for (int i = N / 5; i < N * 4 / 5; i++) if (Math.Abs(dis[i].X - hedef) < 4) en = Math.Max(en, dis[i].Y); return en == 0 ? 0 : en - Derin;
    }

    // Sol kenardan başlayıp altı dönüp sağ kenara çıkan çevre; her nokta dışarı doğru kayar.
    Point[] Cevre(double ox, double hw, double h, double f, double r, double kat)
    {
        var q = new Point[N]; double yan = Math.Max(0, h - r - f), yay = Math.PI * r / 2, dip = 2 * (hw - r), L = 2 * yan + 2 * yay + dip;
        for (int i = 0; i < N; i++)
        {
            double s = L * i / (N - 1.0), x, z, nx, nz; bool ayna = s > L / 2; if (ayna) s = L - s;
            if (s < yan) { x = -hw; z = f + s; nx = -1; nz = 0; }
            else if (s < yan + yay) { double a = (s - yan) / r; x = -hw + r - r * Math.Cos(a); z = h - r + r * Math.Sin(a); nx = -Math.Cos(a); nz = Math.Sin(a); }
            else { x = -hw + r + (s - yan - yay); z = h; nx = 0; nz = 1; }
            double d = Sinirla((y[i] * uc[i] + ince[i]) * kat); x += nx * d; z += nz * d; q[i] = new Point(ox + (ayna ? -x : x), Math.Max(1, z));
        }
        return q;
    }

    static StreamGeometry Govde(Point[] q, double ox, double hw, double f)
    {
        var g = new StreamGeometry { FillRule = FillRule.Nonzero }; using (var s = g.Open())
        {
            // Üst kenara içbükey eğriyle yapışır, bulaşmış gibi yayılır.
            s.BeginFigure(new Point(ox - hw - f * 1.8, 0), true, true); s.BezierTo(new Point(ox - hw - f * 0.6, 0), new Point(ox - hw, f * 0.35), q[0], true, true); Egri(s, q); s.BezierTo(new Point(ox + hw, f * 0.35), new Point(ox + hw + f * 0.6, 0), new Point(ox + hw + f * 1.8, 0), true, true);
        }
        g.Freeze(); return g;
    }

    static void Egri(StreamGeometryContext s, Point[] p)
    {
        for (int i = 1; i < p.Length - 1; i++) s.QuadraticBezierTo(p[i], new Point((p[i].X + p[i + 1].X) / 2, (p[i].Y + p[i + 1].Y) / 2), true, true); s.LineTo(p[p.Length - 1], true, true);
    }

    static Color Hsv(double h, double s, double v)
    {
        h = (h - Math.Floor(h)) * 6; int i = (int)h; double f = h - i, p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f)), r, g, b;
        switch (i % 6) { case 0: r = v; g = t; b = p; break; case 1: r = q; g = v; b = p; break; case 2: r = p; g = v; b = t; break; case 3: r = p; g = q; b = v; break; case 4: r = t; g = p; b = v; break; default: r = v; g = p; b = q; break; }
        return Color.FromRgb((byte)(r * 255), (byte)(g * 255), (byte)(b * 255));
    }

    Brush Akan(double ox, double gen, double kay, double doy, double par)
    {
        var f = new LinearGradientBrush { StartPoint = new Point(ox - gen, 0), EndPoint = new Point(ox + gen, 40), MappingMode = BrushMappingMode.Absolute }; for (int i = 0; i <= 6; i++) f.GradientStops.Add(new GradientStop(Hsv(ton + kay + i * 0.135, doy, par), i / 6.0)); f.Freeze(); return f;
    }

    protected override void OnRender(DrawingContext c)
    {
        double ox = ActualWidth / 2, hw = Yari + (Coskulu ? 6 : 2) * parlak, h = Derin + (Coskulu ? 4 : 0) * parlak; if (hw < 10 || h < 6) return; double f = Math.Min(20, h * 0.5), r = Math.Min(Math.Min(hw * 0.6, 28), h - f);
        double k = Math.Max(0, Math.Min(1, parlak)), gen = hw + 30; var koyu = Tema.R("#202225"); dis = Cevre(ox, hw, h, f, r, 1);
        if (Coskulu)
        {
            // Dıştan içe: her katman aynı dalganın daha durgun hâli, böylece renk şeritleri kalınlaşıp incelir.
            double par = 0.72 + 0.28 * Math.Min(1, enerji * 1.6 + k * 0.4);
            foreach (var d in damlalar) Damlat(c, d, ox, hw, h, new SolidColorBrush(Hsv(ton + d.T * 0.81, 0.78, par)));
            c.DrawGeometry(Akan(ox, gen, 0, 0.78, par), null, Govde(dis, ox, hw, f)); c.DrawGeometry(Akan(ox, gen, 0.13, 0.7, par * 0.94), null, Govde(Cevre(ox, hw - 1.5, h - 1.5, f, r, 0.72), ox, hw - 1.5, f)); c.DrawGeometry(Akan(ox, gen, 0.28, 0.74, par * 0.8), null, Govde(Cevre(ox, hw - 3, h - 3, f, r, 0.46), ox, hw - 3, f));
            var ic = new SolidColorBrush(koyu); ic.Freeze(); c.DrawGeometry(ic, null, Govde(Cevre(ox, hw - 4.5, h - 4.5, f, r, 0.2), ox, hw - 4.5, f)); return;
        }
        var dolgu = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, h + 14), MappingMode = BrushMappingMode.Absolute }; dolgu.GradientStops.Add(new GradientStop(koyu, 0)); dolgu.GradientStops.Add(new GradientStop(koyu, HedefDerin > 60 ? 0.72 : 0.35)); dolgu.GradientStops.Add(new GradientStop(Karis(koyu, renk, 0.10 + 0.42 * k), 1)); dolgu.Freeze();
        c.DrawGeometry(dolgu, null, Govde(dis, ox, hw, f)); foreach (var d in damlalar) Damlat(c, d, ox, hw, h, dolgu);
        var cz = new StreamGeometry(); using (var s = cz.Open()) { s.BeginFigure(dis[0], false, false); Egri(s, dis); } cz.Freeze(); var t = Karis(renk, Colors.White, 0.25 + 0.35 * k); byte al = (byte)(110 + 140 * k);
        var isik = new LinearGradientBrush { StartPoint = new Point(0, f), EndPoint = new Point(0, h), MappingMode = BrushMappingMode.Absolute }; isik.GradientStops.Add(new GradientStop(Color.FromArgb(0, t.R, t.G, t.B), 0)); isik.GradientStops.Add(new GradientStop(Color.FromArgb(al, t.R, t.G, t.B), 1)); isik.Freeze(); var kalem = new Pen(isik, 1.6 + k); kalem.Freeze(); c.DrawGeometry(null, kalem, cz);
    }

    void Damlat(DrawingContext c, Damla d, double ox, double hw, double h, Brush f)
    {
        if (f.CanFreeze) f.Freeze(); double x = ox + d.X * hw * 0.92, yz = h + Yuzey(d.X), my = h + d.Y; if (my + d.R < yz) return; double ara = my - yz, bag = 1 - ara / (d.R * (d.Koptu ? 3 : 6));
        c.DrawEllipse(f, null, new Point(x, my), d.R, d.R * (1 + Math.Min(0.35, Math.Abs(d.V) / 900))); if (bag <= 0 || ara <= 0) return;
        // Kopana kadar yüzeye incelen bir boyunla bağlı kalır.
        double en = d.R * (1.2 + 1.6 * bag), bel = d.R * 0.75 * bag, orta = yz + ara * 0.5; var b = new StreamGeometry();
        using (var s = b.Open()) { s.BeginFigure(new Point(x - en, yz - 3), true, true); s.QuadraticBezierTo(new Point(x - bel, orta), new Point(x - d.R * 0.85, my), true, true); s.LineTo(new Point(x + d.R * 0.85, my), true, true); s.QuadraticBezierTo(new Point(x + bel, orta), new Point(x + en, yz - 3), true, true); }
        b.Freeze(); c.DrawGeometry(f, null, b);
    }

    static Color Karis(Color a, Color b, double k) { return Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k)); }
}
