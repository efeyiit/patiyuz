// DJ Pati: Pati'nin kendi fotoğraflarından kesilmiş parçalarla stop-motion. Saniyede 12 poz verir, her pozda parçalar elle
// oynatılmış gibi azıcık kayar. Bas vurunca kafa sallar, trampette plağı çizer, parti başlayınca panda maskesini takar, arada göz kırpar.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

class Kedi : FrameworkElement
{
    const double Poz = 1 / 12.0; static BitmapSource[] bas; static BitmapSource govde, pati, plak, maske, bant, yastik; int yuz, yuzSure, temel; static readonly int[] temeller = { 0, 3, 4, 7, 6 }; readonly Random z = new Random(11);
    double birikim, giris = 1, gozluk = 1, plakAci, plakHiz = 26; int n, vurus, kaldir, yan = 1, isik; bool cikiyor, parti; public bool Bitti { get; private set; }
    // Sıradaki pozlar: kafa aşağı, kafa açısı, sağ pati kayması, sol pati kayması.
    readonly Queue<double> kafa = new Queue<double>(), sag = new Queue<double>(), sol = new Queue<double>(); double kafaG = 12, kafaA = 3, kY, kA, sX, lX, solI, sagI; readonly Queue<double> solV = new Queue<double>(), sagV = new Queue<double>(); readonly int[] vurAn = new int[2]; int sonTrampet = -99, zipla; readonly double[] tit = new double[24];

    public Kedi() { if (bas == null) { bas = new[] { Al("bas"), Al("dil"), Al("sok"), Al("yuz3"), Al("yuz4"), Al("yuz5"), Al("yuz6"), Al("yuz7") }; bant = Al("bant"); yastik = Al("yastik"); maske = Al("maske"); govde = Al("govde"); pati = Al("pati"); plak = Al("plak"); } Titre(); }

    internal static BitmapSource Al(string ad)
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("dj." + ad + ".png")) { if (s == null) return null; var m = new MemoryStream(); s.CopyTo(m); m.Position = 0; var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = m; b.EndInit(); b.Freeze(); return b; }
    }

    static void Diz(Queue<double> q, params double[] d) { q.Clear(); foreach (var x in d) q.Enqueue(x); }
    void Titre() { for (int i = 0; i < tit.Length; i++) tit[i] = z.NextDouble() * 2 - 1; }

    public void Vur(int tur, double s)
    {
        if (tur == 0)
        {
            vurus++; yan = -yan; if (kollar > 0) kollar--; isik++; double g = 13 + 20 * s; Diz(kafa, g, g * 0.8, g * 0.35, 0); kafaG = g; kafaA = 2.5 + 4.5 * s; kA = yan * kafaA; if (parti && kollar == 0 && vurus % 16 == 8) kaldir = 14; // Yüz hep vuruşta değişir: sekiz vuruşta bir başka bakış, arada dil çıkarma ve kameraya burun dayama.
            if (vurus % 8 == 0) { temel = (temel + 1) % temeller.Length; if (yuzSure == 0) yuz = temeller[temel]; } if (vurus % 16 == 5) { yuz = 1; yuzSure = 9; } else if (vurus % 32 == 29) { yuz = 5; yuzSure = 10; }
            // Patiler havada bekler, vuruşta plağa iner. Trampet yoksa baslar iki patiye sırayla dağılır.
            if (n - sonTrampet > 18 && vurus % 2 == 0) { Diz(sagV, 1, 1, 0.45, 0); vurAn[1] = 3; } else { Diz(solV, 1, 1, 0.45, 0); vurAn[0] = 3; }
        }
        else if (tur == 1) { sonTrampet = n; Diz(sagV, 1, 1, 1, 1, 0.4, 0); Diz(sag, -24, 22, -16, 0); vurAn[1] = 3; }
        else { if (solV.Count == 0) Diz(solV, 0.45, 0); if (sagV.Count == 0) Diz(sagV, 0.3, 0); return; }
        // Poz tam vuruşta değişsin diye sayaç beklenmez.
        birikim = Poz;
    }

    public void Selam() { kollar = 32; kolSure = 240; kaldir = 0; yuz = z.Next(2) == 0 ? 2 : 5; yuzSure = 11; zipla = 6; birikim = Poz; }
    public void Kapan() { cikiyor = true; }

    float[] ses; public void Ilerle(double dt, bool parti, double evre, bool tutuyor, float[] ses)
    {
        this.parti = parti; this.ses = ses; birikim += Math.Min(dt, 0.1);
        // Her karede: barlar neyi görüyorsa kafa ve sol pati bası, sağ pati tizi, kafanın eğimi sesin ortasını anında izler.
        kalin.Ilerle(dt, ses); orta.Ilerle(dt, ses); ince.Ilerle(dt, ses); if (tutuyor) Salla(evre); InvalidateVisual();        // Stop-motion titremesi ve yüz değişimi saniyede 12 poz kalır.
        if (birikim < Poz) return; birikim %= Poz; n++; Titre();
        // Tempo tutuyorsa kafa vuruşun evresini izler: vuruşta aşağıda, iki vuruşun ortasında yukarıda. Tempo yoksa kendi kendine sallanmaz.
        if (tutuyor) { Salla(evre); kafa.Clear(); } else { sal += (yan - sal) * 0.5; kY = kafa.Count > 0 ? kafa.Dequeue() : 0; if (kafa.Count == 0) kA *= 0.6; } sX = sag.Count > 0 ? sag.Dequeue() : 0; lX = sol.Count > 0 ? sol.Dequeue() : 0; solI = solV.Count > 0 ? solV.Dequeue() : 0; sagI = sagV.Count > 0 ? sagV.Dequeue() : 0; if (vurAn[0] > 0) vurAn[0]--; if (vurAn[1] > 0) vurAn[1]--; if (kolSure > 0 && --kolSure == 0) kollar = 0; kolY = kollar > 0 ? Math.Min(1, kolY + 0.34) : Math.Max(0, kolY - 0.34); if (zipla > 0) zipla--; if (kaldir > 0) kaldir--; if (yuzSure > 0 && --yuzSure == 0) yuz = temeller[temel];
        plakAci += sX != 0 ? sX * 2.2 : plakHiz; giris = cikiyor ? Math.Min(1, giris + 0.17) : Math.Max(0, giris - 0.15); gozluk = parti && vurus / 8 % 4 == 1 ? Math.Max(0, gozluk - 0.2) : Math.Min(1, gozluk + 0.25); if (cikiyor && giris >= 1) Bitti = true; InvalidateVisual();
    }

    // Şarkı patlayınca iki pati havaya kalkar; bir vuruşta sağa, sonrakinde sola varır. 32 vuruş (en çok 20 sn) sürer.
    int kollar, kolSure; double kolY, sal; public void DeneKol(double s) { kollar = 1; kolY = 1; sal = s; yuz = temeller[temel]; InvalidateVisual(); }
    readonly Duyarga kalin = new Duyarga(0, 6), orta = new Duyarga(12, 26), ince = new Duyarga(30, 46);
    double Bas { get { return kY * 0.28 + 42 * kalin.X - 9; } } double Egim { get { return kA * 0.7 + yan * 6 * orta.X; } } public double Olcum { get { return Bas; } }
    void Salla(double evre) { sal = yan * Math.Cos(Math.PI * evre); double z_ = Math.Pow(1 - evre, 2.2); kY = kafaG * z_ - 5 * Math.Sin(Math.PI * evre); kA = yan * kafaA * (0.25 + 0.75 * z_); }
    // Geliştirme: verilen yüzü bekletir.
    public void Dene(int y) { yuz = y; yuzSure = 999; gozluk = 1; giris = 0; InvalidateVisual(); }

    static Brush F(string s) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(s)); b.Freeze(); return b; }
    static readonly Brush Kagit = F("#F7F3EA"), Koyu = F("#1B1A22"), Karton = F("#B98A55"), KartonKoyu = F("#8F6638"), Bant = F("#CCF0E3B4"), Turuncu = F("#F0803C"), Golge = F("#59100C18"), Cam = F("#0E0E14"), Parilti = F("#B3FFFFFF"); static readonly string[] led = { "#FF5E6C", "#FFC154", "#58D6B4", "#7E8CFF" };
    static Pen K(Brush b, double k) { var p = new Pen(b, k) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); return p; }

    // Masa saniyede 12 kez kurulur, aradaki karelerde hazırı çizilir.
    DrawingGroup masa; int masaN = -1;

    protected override void OnRender(DrawingContext c)
    {
        double h = ActualHeight, w = ActualWidth; if (w == 0) return; double o = h * 0.40 / 640; c.PushTransform(new MatrixTransform(o, 0, 0, o, w / 2 - 350 * o, h - 640 * o + 10 + giris * 700 * o - new[] { 0, 8, 26, 44, 40, 20, 0 }[Math.Min(6, zipla)] * o));
        // Gövde, kafayla birlikte hafifçe çöker.
        c.PushTransform(new RotateTransform(tit[0] * 0.5, 350, 600)); c.DrawImage(govde, new Rect(350 - 268 + tit[1] * 1.3, 186 + Bas * 0.35 + tit[2] * 1.3, 540, 655)); c.Pop(); bool iki = kolY > 0; if (iki || kaldir > 0) Pati(c, false, 0); if (iki) Pati(c, true, 0);
        Kafa(c); if (masa == null || masaN != n) { masaN = n; masa = new DrawingGroup(); using (var d = masa.Open()) Masa(d); masa.Freeze(); } c.DrawDrawing(masa); if (!iki && kaldir == 0) Pati(c, false, lX); if (!iki) Pati(c, true, sX); c.Pop();
    }

    void Kafa(DrawingContext c)
    {
        // Kafa resminin kendi ölçüsünde çizilir; çene ucu dönme noktasıdır.
        c.PushTransform(new MatrixTransform(0.84, 0, 0, 0.84, 350 - 243 * 0.84 + tit[3] * 1.6, 326 - 455 * 0.84 + Bas + tit[4] * 1.6)); c.PushTransform(new RotateTransform(Egim + tit[5] * 0.9, 243, 430));
        // Gerçek kulaklık: bant kafanın arkasından geçer, yastıklar kulak hizasında öne biner.
        c.DrawImage(bant, new Rect(-48, -28, 546, 284));
        // Yüzler gözlerinden hizalı: aynı yere çizilince yalnızca ifade değişir.
        var yer = new Rect(-130, -153, 640, 698); c.DrawImage(bas[yuz], yuz == 5 ? new Rect(-222, -335, 858, 936) : yer); // 5: burun yakın çekimi, kameraya dayanmış gibi büyük durur
        double yh = 236, yw = yh * yastik.PixelWidth / yastik.PixelHeight; for (int i = 0; i < 2; i++) { c.PushTransform(new MatrixTransform(i == 0 ? -1 : 1, 0, 0, 1, i == 0 ? 2 : 448, 262)); c.DrawImage(yastik, new Rect(-yw / 2, -yh / 2, yw, yh)); c.Pop(); }
        // Maske yukarıdan basamak basamak iner; yüz değişince kısa süreliğine kalkar.
        if (gozluk < 1 && yuz == temeller[temel]) { c.PushTransform(new TranslateTransform(tit[6], -gozluk * 520 + tit[7])); c.DrawImage(maske, yer); c.Pop(); }
        c.Pop(); c.Pop();
    }

    void Masa(DrawingContext c)
    {
        double x = tit[8] * 0.8, y = tit[9] * 0.8; c.PushTransform(new TranslateTransform(x, y)); c.DrawGeometry(Golge, null, Geometry.Parse("M 6,452 L 700,446 L 714,740 L -6,740 Z"));
        var us = Geometry.Parse("M 44,398 L 654,394 L 706,452 L -4,458 Z"); c.DrawGeometry(Kagit, K(Kagit, 15), us); c.DrawGeometry(KartonKoyu, null, us); var on = Geometry.Parse("M -4,456 L 706,450 L 696,740 L 8,740 Z"); c.DrawGeometry(Kagit, K(Kagit, 15), on); c.DrawGeometry(Karton, null, on);
        for (int i = 0; i < 13; i++) c.DrawLine(K(KartonKoyu, 1.1), new Point(12 + i * 3, 474 + i * 20), new Point(694 - i * 2, 470 + i * 20));
        for (int s = 0; s < 2; s++)
        {
            double cx = s == 0 ? 150 : 550; c.PushTransform(new MatrixTransform(1, 0, 0, 0.36, cx, 420)); c.DrawEllipse(Kagit, null, new Point(0, 0), 143, 150); c.DrawEllipse(Koyu, null, new Point(0, 0), 133, 137); c.PushTransform(new RotateTransform(plakAci * (s == 0 ? 0.8 : 1))); c.DrawImage(plak, new Rect(-128, -128, 256, 256)); c.Pop(); c.Pop();
            c.DrawLine(K(Kagit, 13), new Point(cx + 118, 378), new Point(cx + 62, 414)); c.DrawLine(K(F("#8C93A3"), 6), new Point(cx + 118, 378), new Point(cx + 62, 414)); c.DrawEllipse(F("#5B6070"), null, new Point(cx + 118, 378), 11, 8);
        }
        c.DrawRoundedRectangle(Kagit, null, new Rect(292, 396, 116, 54), 9, 9); c.DrawRoundedRectangle(Koyu, null, new Rect(298, 401, 104, 44), 6, 6); for (int i = 0; i < 4; i++) { int d = ses == null ? 0 : (int)(4.4 * Math.Min(1, ses[4 + i * 11] * 1.2)) - 1; for (int j = 0; j < 4; j++) c.DrawRectangle(j <= d ? F(led[i]) : F("#34333F"), null, new Rect(308 + i * 23, 435 - j * 9, 16, 6)); }
        // El yazısı tabela, bantla tutturulmuş.
        c.PushTransform(new RotateTransform(-2 + tit[10] * 0.4, 350, 545)); c.DrawRectangle(Kagit, null, new Rect(206, 488, 288, 108)); c.DrawRectangle(Bant, null, new Rect(188, 480, 58, 22)); c.DrawRectangle(Bant, null, new Rect(456, 582, 58, 22));
        var t = new FormattedText("DJ PATİ", new CultureInfo("tr-TR"), FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe Print"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), 58, Koyu, 1.0); c.DrawText(t, new Point(350 - t.Width / 2, 540 - t.Height / 2)); c.Pop();
        for (int i = 0; i < 6; i++) { bool y_ = (i + isik) % 2 == 0; double px = i < 3 ? 50 + i * 48 : 550 + (i - 3) * 48; c.DrawEllipse(Kagit, null, new Point(px, 545), 17, 17); c.DrawEllipse(y_ ? F(led[(i + isik) % 4]) : F("#4A4652"), null, new Point(px, 545), 11.5, 11.5); } c.Pop();
    }

    void Pati(DrawingContext c, bool sagda, double kay)
    {
        // Resimde omuz sol üstte, pati ucu sağ alttadır; sol kol aynalanır.
        bool iki = kolY > 0, ust = iki || (!sagda && kaldir > 0); int a = sagda ? 11 : 15; double vur = Math.Max(sagda ? sagI : solI, sagda ? ince.X : kalin.X); double ox = (sagda ? 500 : 200) + (iki ? (sagda ? 34 : -34) : 0), oy = 288 + Bas * 0.3 - (iki ? (kolY - 1) * 170 + (sagda ? ince.X : kalin.X) * 26 - 13 : ust ? 0 : (1 - vur) * 40), in_ = vur; c.PushTransform(new TranslateTransform(ox + tit[a] * 1.5, oy + tit[a + 1] * 1.5)); if (!sagda) c.PushTransform(new ScaleTransform(-1, 1));
        c.PushTransform(new RotateTransform((iki ? -140 + (sagda ? 1 : -1) * sal * 20 : ust ? -152 + (kaldir / 2 % 2 == 0 ? 11 : -11) : -14 - (1 - in_) * 34 - kay * 0.55) + tit[a + 2] * 1.1)); double k = ust ? 1.15 : 0.66; c.DrawImage(pati, new Rect(-100 * k + (sagda ? kay : 0) * 0.5, -36 * k + (sagda ? 0 : kay), pati.PixelWidth * k, pati.PixelHeight * k)); c.Pop(); if (!sagda) c.Pop(); c.Pop();
        // Pati plağa değdiği anda çizgi çizgi "pat" işareti çıkar.
        int va = vurAn[sagda ? 1 : 0]; if (ust || va == 0) return; double px = sagda ? 590 : 110, py = 440, r0 = 40 + (3 - va) * 12, r1 = r0 + 30 - (3 - va) * 6; for (int i = 0; i < 7; i++) { double q = Math.PI * (1.02 + i * 0.16) + tit[i] * 0.05, cx = Math.Cos(q), sy = Math.Sin(q) * 0.75; var p0 = new Point(px + cx * r0 * 1.4, py + sy * r0); var p1 = new Point(px + cx * r1 * 1.4, py + sy * r1); c.DrawLine(K(Koyu, 11), p0, p1); c.DrawLine(K(F(led[(i + isik) % 4]), 6), p0, p1); }
    }
}
