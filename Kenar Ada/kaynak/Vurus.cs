// Tempo takipçisi. Her ses kıpırtısını vuruş saymaz: önce şarkının temposunu bulur, sonra vuruşların nereye düştüğünü
// izler ve bir sonrakini önceden kestirir. Ölçü kaçarsa kendini düzeltir, tempo yoksa (ör. serbest piyano) susar.
// Yöntem: Stark, Davies, Plumbley, "Real-time beat-synchronous analysis" (BTrack) yaklaşımı.
using System;
using System.Collections.Generic;

class TempoIzci
{
    const int H = 100, U = 700, Bant = 30; readonly int hiz, F, hop; readonly float[] halka; int yer, say; readonly double[] re, im, pen; readonly double[][] onceki = { new double[Bant], new double[Bant], new double[Bant] };
    readonly double[] odf = new double[U], puan = new double[U]; double ort, sapma = 1, periyot = 50, zamanlayici = -1, yarim = 25, tempoGuven; int kare, sonVurus = -1000; readonly Queue<double> uzerinde = new Queue<double>(), arasinda = new Queue<double>();
    // Vurus her vuruşta artar. Evre 0-1: iki vuruş arasındaki yer. Guven: temponun ne kadar net olduğu.
    public volatile int Vurus; public volatile float Guven, SonSiddet; public double Bpm { get { return 6000 / periyot; } } public readonly List<double> Kayit = new List<double>(); public bool Kaydet; public double OdfSon { get { return odf[(kare + U - 1) % U]; } }
    // Ekrana çizilip göze ulaşana dek geçen süre kadar önce haber verir.
    const int Oncelik = 2;

    public TempoIzci(int hiz)
    {
        this.hiz = hiz; F = hiz > 30000 ? 1024 : 512; hop = hiz / H; halka = new float[F]; re = new double[F]; im = new double[F]; pen = new double[F]; for (int i = 0; i < F; i++) pen[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (F - 1));
    }

    public double Evre { get { return Math.Max(0, Math.Min(1, (kare - sonVurus) / periyot)); } }
    public bool Tutuyor { get { return Guven > 0.3f; } }

    // Verilen an, ızgaranın (1/bol vuruş) üstünde mi? Tolerans saniye.
    public bool Izgarada(int bol, double tol) { double e = (kare - sonVurus) / periyot * bol, u = Math.Abs(e - Math.Round(e)) * periyot / bol / H; return u <= tol; }

    public void Isle(float x) { halka[yer] = x; yer = (yer + 1) % F; if (++say >= hop) { say = 0; Kare(); } }

    double Baslangic()
    {
        for (int i = 0; i < F; i++) { re[i] = halka[(yer + i) % F] * pen[i]; im[i] = 0; } Fft(re, im, F);
        var a = onceki[kare % 3]; var iki = onceki[(kare + 1) % 3]; double t = 0; var y = new double[Bant];
        for (int b = 0; b < Bant; b++)
        {
            double f0 = 35 * Math.Pow(300, b / (double)Bant), f1 = 35 * Math.Pow(300, (b + 1.0) / Bant); int k0 = Math.Max(1, (int)(f0 * F / hiz)), k1 = Math.Max(k0, (int)(f1 * F / hiz)); double g = 0; for (int k = k0; k <= k1 && k < F / 2; k++) g += re[k] * re[k] + im[k] * im[k]; y[b] = Math.Log(1 + 300 * Math.Sqrt(g / (k1 - k0 + 1)) * 2 / F * 10);
            // Komşu bantların en yükseğiyle karşılaştırmak, titreşen notaları vuruş saymayı önler.
            double e = Math.Max(iki[b], Math.Max(b > 0 ? iki[b - 1] : 0, b < Bant - 1 ? iki[b + 1] : 0)); t += Math.Max(0, y[b] - e) * (f1 < 170 ? 1.7 : f0 > 2500 ? 0.8 : 1);
        }
        Array.Copy(y, a, Bant); return t;
    }

    static void Fft(double[] re, double[] im, int F)
    {
        for (int i = 1, j = 0; i < F; i++) { int b = F >> 1; for (; (j & b) != 0; b >>= 1) j ^= b; j ^= b; if (i < j) { double q = re[i]; re[i] = re[j]; re[j] = q; } }
        for (int l = 2; l <= F; l <<= 1) { double a = -2 * Math.PI / l, wr = Math.Cos(a), wi = Math.Sin(a); for (int i = 0; i < F; i += l) { double cr = 1, ci = 0; for (int k = 0; k < l / 2; k++) { int p = i + k, q = p + l / 2; double tr = re[q] * cr - im[q] * ci, ti = re[q] * ci + im[q] * cr; re[q] = re[p] - tr; im[q] = im[p] - ti; re[p] += tr; im[p] += ti; double n = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = n; } } }
    }

    double O(int geri) { return geri < 0 || geri >= U - 1 || kare - geri < 0 ? 0 : odf[((kare - geri) % U + U) % U]; }

    void Kare()
    {
        double h = Baslangic(); ort += (h - ort) * 0.012; sapma += (Math.Abs(h - ort) - sapma) * 0.012; double o = Math.Max(0, (h - ort) / Math.Max(0.02, sapma)); odf[kare % U] = Math.Min(8, o);
        // Birikimli puan: bir periyot önceki güçlü vuruşa bağlanan anlar yükselir.
        puan[kare % U] = 0.12 * odf[kare % U] + 0.88 * EnIyi(kare);
        if (kare % 20 == 0 && kare > 200) PeriyotBul();
        if (--yarim <= 0 && zamanlayici < 0) Kestir();
        if (zamanlayici >= 0 && --zamanlayici < 0) Vurdu();
        kare++;
    }

    double EnIyi(int an)
    {
        double e = 0; int a = (int)(periyot * 0.5), b = (int)(periyot * 2); for (int g = a; g <= b && g < U - 1; g++) { int k = an - g; if (k < 0) break; double l = 5.5 * Math.Log(g / periyot), w = Math.Exp(-l * l / 2) * puan[k % U]; if (w > e) e = w; } return e;
    }

    void Kestir()
    {
        // Bir periyot ilerisi hayali olarak sürdürülür; en yüksek puanlı an bir sonraki vuruştur.
        int n = (int)Math.Ceiling(periyot) + 1; double beklenen = sonT + periyot - kare; if (beklenen < 1 || beklenen > periyot * 1.2) beklenen = periyot * 0.5; double en = -1; int yer_ = (int)beklenen;
        for (int g = 1; g <= n; g++) { double v = 0; int a = (int)(periyot * 0.5), b = (int)(periyot * 2); for (int q = Math.Max(a, g); q <= b; q++) { int k = kare + g - q; if (k < 0) break; if (k > kare) continue; double l = 5.5 * Math.Log(q / periyot), w = Math.Exp(-l * l / 2) * puan[k % U]; if (w > v) v = w; } double d = (g - beklenen) / (periyot * 0.22); v *= Math.Exp(-d * d / 2); if (v > en) { en = v; yer_ = g; } }
        // Ölçü oturduysa tek bir vuruşun sapmasına kapılmaz, payını azar azar düzeltir: çizgi titremez ama kaymaz da.
        double hedef = yer_; if (Guven > 0.4 && Math.Abs(yer_ - (sonT + periyot - kare)) < periyot * 0.2) hedef = sonT + periyot - kare + (yer_ - (sonT + periyot - kare)) * (Guven > 0.7 ? 0.35 : 0.55); planT = kare + hedef; zamanlayici = Math.Max(0, (int)Math.Round(hedef) - Oncelik); yarim = periyot * 3;
    }

    void Vurdu()
    {
        // Az önceki vuruşun tutup tutmadığı ölçülür: vuruş anındaki ses ile iki vuruşun ortasındaki ses.
        int d = kare - sonVurus; if (d < U - 60 && sonVurus > 0) { double u = 0, a = 0; for (int i = -5; i <= 5; i++) { u = Math.Max(u, O(d + i - Oncelik)); a = Math.Max(a, O(d - (int)(periyot / 4) + i)); a = Math.Max(a, O(d - (int)(periyot * 0.75) + i) * 0.9); } uzerinde.Enqueue(u); arasinda.Enqueue(a); if (uzerinde.Count > 12) { uzerinde.Dequeue(); arasinda.Dequeue(); } double su = 0, sa = 0; foreach (var q in uzerinde) su += q; foreach (var q in arasinda) sa += q; double g = uzerinde.Count < 4 || su < 1 ? 0 : Math.Max(0, (su - sa) / (su + sa)); Guven = (float)Math.Min(1, 0.55 * tempoGuven + 1.1 * g); SonSiddet = (float)Math.Min(1, u / 5); }
        sonVurus = kare; sonT = planT; Vurus++; yarim = periyot * 0.45; if (Kaydet && Tutuyor) Kayit.Add((kare + Oncelik) / (double)H);
    }

    void PeriyotBul()
    {
        int n = Math.Min(kare, 600); var r = new double[360]; double s0 = 0; for (int i = 0; i < n; i++) { double q = O(i); s0 += q * q; } if (s0 < 1) { tempoGuven = 0; return; }
        for (int g = 20; g < 360 && g < n; g++) { double t = 0; for (int i = 0; i + g < n; i++) t += O(i) * O(i + g); r[g] = t / (n - g); } double or = 0; int sy = 0; for (int g = 20; g < 360 && g < n; g++) { or += r[g]; sy++; } or /= Math.Max(1, sy);
        double en = 0, enP = periyot;
        for (double p = 32; p <= 88; p += 0.25)
        {
            double t = 0; for (int k = 1; k <= 4; k++) t += Math.Max(0, Ara(r, p * k) - or) * (k == 1 ? 1 : k == 2 ? 0.8 : k == 3 ? 0.35 : 0.7); // Periyodun kendisi zayıf, yalnızca katları güçlüyse bu gerçek tempo değil onun 3/2 katıdır.
            double r1 = Math.Max(0, Ara(r, p) - or), rm = Math.Max(1e-9, Math.Max(r1, Math.Max(Ara(r, p * 2) - or, Ara(r, p * 3) - or))); t *= 0.25 + 0.75 * Math.Min(1, 1.5 * r1 / rm); double bucuk = Math.Max(0, Ara(r, p * 1.5) - or); t *= 1 - 0.35 * Math.Min(1, bucuk / rm) * (r1 < bucuk ? 1 : 0);
            double lo = Math.Log(6000 / p / 125, 2) / 0.85; t *= Math.Exp(-lo * lo / 2); double y = Math.Log(p / periyot) / 0.035; t *= 1 + 0.45 * tempoGuven * Math.Exp(-y * y / 2); if (t > en) { en = t; enP = p; }
        }
        double guc = en / (3 * (s0 / n) + 1e-9); tempoGuven += (Math.Max(0, Math.Min(1, (guc - 0.07) * 4)) - tempoGuven) * 0.35; if (en <= 0) return;
        // Yakınsa yumuşak kaydır, uzaksa ancak birkaç kez üst üste çıkarsa geç.
        if (Math.Abs(Math.Log(enP / periyot)) < 0.05) { periyot += (enP - periyot) * 0.35; aday = 0; } else { if (Math.Abs(Math.Log(enP / Math.Max(1, adayP))) < 0.05) aday++; else { adayP = enP; aday = 1; } zayif = tempoGuven < 0.12 ? zayif + 1 : 0; // Kısa bir duraklamada eski tempo korunur, 6 saniye boş kalırsa bırakılır.
            if (aday >= 3 && (tempoGuven > 0.2 || zayif > 24) || kare < 700) { periyot = enP; aday = 0; uzerinde.Clear(); arasinda.Clear(); } }
    }

    double sonT = -1000, planT; int aday, zayif; double adayP = 1; static double Ara(double[] r, double p) { int i = (int)p; if (i + 1 >= r.Length) return 0; double o = p - i; return Math.Max(r[i] * (1 - o) + r[i + 1] * o, 0); }
    public void Sifirla() { tempoGuven = 0; Guven = 0; uzerinde.Clear(); arasinda.Clear(); }
}
