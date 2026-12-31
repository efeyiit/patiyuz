# Alet Çantası'nın iş yapan kısmı. İşi stdin'den JSON olarak alır, sonucu satır satır yazar:
#   ILER|0.5   CIKTI|dosya   SAYFA|no|resim|en|boy   NOT|mesaj   HATA|mesaj
import json
import os
import re
import subprocess
import sys
import tempfile
from pathlib import Path


class Sorun(Exception):
    """Kullanıcıya olduğu gibi gösterilecek hata."""


def yaz(tur, *deger):
    print("|".join([tur, *map(str, deger)]), flush=True)


def bos(yol):
    """Var olan dosyanın üstüne yazmamak için boş bir ad bulur."""
    yol = Path(yol)
    aday, n = yol, 2
    while aday.exists():
        aday = yol.with_name(f"{yol.stem} ({n}){yol.suffix}")
        n += 1
    return aday


def pdf_ac(yol, sifre=""):
    import pymupdf
    try:
        d = pymupdf.open(yol)
    except Exception:
        raise Sorun(f"{Path(yol).name} açılamadı, dosya bozuk olabilir.")
    if d.needs_pass and not d.authenticate(sifre):
        raise Sorun(f"{Path(yol).name} şifreli. Önce Şifre bölümünden şifresini kaldır." if not sifre else "Şifre yanlış.")
    return d


def onizle(dosyalar, o):
    import pymupdf
    d = pdf_ac(dosyalar[0])
    for i, s in enumerate(d):
        k = 220 / max(s.rect.width, s.rect.height)
        yol = Path(o["klasor"]) / f"{i:05}.png"
        s.get_pixmap(matrix=pymupdf.Matrix(k, k), alpha=False).save(yol)
        yaz("SAYFA", i, yol, round(s.rect.width, 3), round(s.rect.height, 3))
        yaz("ILER", (i + 1) / len(d))


def sayfa(dosyalar, o):
    d = pdf_ac(dosyalar[0])
    d[o["no"]].get_pixmap(dpi=130, alpha=False).save(o["hedef"])
    yaz("CIKTI", o["hedef"])


def renk(s):
    return tuple(int(s[i:i + 2], 16) / 255 for i in (1, 3, 5))


def birlestir(dosyalar, o):
    import pymupdf
    acik, yeni = {}, pymupdf.open()
    font = str(Path(os.environ["WINDIR"]) / "Fonts" / "segoeui.ttf")
    for n, p in enumerate(o["sayfalar"]):
        d = acik.setdefault(p["dosya"], None) or pdf_ac(p["dosya"])
        acik[p["dosya"]] = d
        yeni.insert_pdf(d, from_page=p["no"], to_page=p["no"])
        s = yeni[-1]
        if p["ekler"]:
            s.remove_rotation()
        R = lambda e: pymupdf.Rect(e["x"], e["y"], e["x"] + e["w"], e["y"] + e["h"])
        kapat = [e for e in p["ekler"] if e["tur"] == "kapat"]
        for e in kapat:  # Altındaki yazı da silinir, yalnızca üstü örtülmez.
            s.add_redact_annot(R(e), fill=(1, 1, 1))
        if kapat:
            s.apply_redactions()
        for e in p["ekler"]:
            if e["tur"] == "vurgu":
                s.draw_rect(R(e), color=None, fill=(1, 0.85, 0.2), fill_opacity=0.4)
            elif e["tur"] == "resim":
                s.insert_image(R(e), filename=e["yol"], keep_proportion=True)
            elif e["tur"] == "yazi":
                s.insert_text((e["x"], e["y"] + e["boy"] * 1.079), e["metin"].split("\n"), fontsize=e["boy"],
                              fontname="segoe", fontfile=font, color=renk(e["renk"]), lineheight=1.33)
        if p["don"]:
            s.set_rotation((s.rotation + p["don"]) % 360)
        yaz("ILER", (n + 1) / len(o["sayfalar"]) * 0.9)
    if any(p["ekler"] for p in o["sayfalar"]):
        yeni.subset_fonts()
    hedef = Path(o["hedef"])
    gecici = hedef.with_name(hedef.name + ".tmp")
    yeni.save(gecici, garbage=3, deflate=True)
    yeni.close()
    for d in acik.values():
        d.close()
    try:
        os.replace(gecici, hedef)
    except PermissionError:
        gecici.unlink(missing_ok=True)
        raise Sorun("Kaydedilemedi. Bu PDF başka bir programda açıksa kapatıp yeniden dene.")
    yaz("CIKTI", hedef)


def resimden_pdf(dosyalar, o):
    """Resimleri sayfa yapar, PDF'leri olduğu gibi ekler. ciktilar: her girdi için hedef ya da tek hedef."""
    import io
    import pymupdf
    from PIL import Image, ImageOps
    tek = pymupdf.open() if o["tek"] else None
    for i, f in enumerate(dosyalar):
        d = tek if o["tek"] else pymupdf.open()
        if f.lower().endswith(".pdf"):
            d.insert_pdf(pdf_ac(f))
        else:
            with Image.open(f) as r:
                r = ImageOps.exif_transpose(r).convert("RGB")
                b = io.BytesIO()
                r.save(b, "JPEG", quality=92)
                # A4'e sığdır, yatay resmi yatay sayfaya koy.
                w, h = (842, 595) if r.width > r.height else (595, 842)
            s = d.new_page(width=w, height=h)
            s.insert_image(pymupdf.Rect(18, 18, w - 18, h - 18), stream=b.getvalue(), keep_proportion=True)
        if not o["tek"]:
            h = bos(Path(f).with_suffix(".pdf"))
            d.save(h, garbage=3, deflate=True)
            yaz("CIKTI", h)
        yaz("ILER", (i + 1) / len(dosyalar))
    if o["tek"]:
        h = bos(o["hedef"])
        tek.save(h, garbage=3, deflate=True)
        yaz("CIKTI", h)


def pdf_resim(dosyalar, o):
    for f in dosyalar:
        d = pdf_ac(f)
        k = bos(Path(f).with_name(Path(f).stem + " - sayfalar"))
        k.mkdir()
        for i, s in enumerate(d):
            s.get_pixmap(dpi=200, alpha=False).save(k / f"Sayfa {i + 1:0{len(str(len(d)))}}.{o['tur'].lower()}")
            yaz("ILER", (i + 1) / len(d))
        yaz("CIKTI", k)


def pdf_kucult(dosyalar, o):
    dpi, q = {"Az": (150, 80), "Orta": (110, 65), "Çok": (80, 45)}[o["seviye"]]
    for i, f in enumerate(dosyalar):
        d = pdf_ac(f)
        d.rewrite_images(dpi_threshold=dpi + 10, dpi_target=dpi, quality=q)
        h = bos(Path(f).with_name(Path(f).stem + " (küçük).pdf"))
        d.save(h, garbage=4, deflate=True, use_objstms=1)
        a, b = os.path.getsize(f), h.stat().st_size
        if b >= a * 0.97:
            h.unlink()
            yaz("NOT", f"{Path(f).name} zaten küçük, daha fazla küçülmedi.")
        else:
            yaz("CIKTI", h)
            yaz("NOT", f"{a / 1048576:.1f} MB → {b / 1048576:.1f} MB")
        yaz("ILER", (i + 1) / len(dosyalar))


def pdf_sifre(dosyalar, o):
    import pymupdf
    if not o["sifre"]:
        raise Sorun("Önce şifreyi yaz.")
    for i, f in enumerate(dosyalar):
        kaldir = o["is"] == "Kaldır"
        d = pdf_ac(f, o["sifre"] if kaldir else "")
        h = bos(Path(f).with_name(Path(f).stem + (" (şifresiz).pdf" if kaldir else " (şifreli).pdf")))
        if kaldir:
            d.save(h, encryption=pymupdf.PDF_ENCRYPT_NONE)
        else:
            d.save(h, encryption=pymupdf.PDF_ENCRYPT_AES_256, user_pw=o["sifre"], owner_pw=o["sifre"])
        yaz("CIKTI", h)
        yaz("ILER", (i + 1) / len(dosyalar))


def resim(dosyalar, o):
    from PIL import Image, ImageOps
    tur = o["tur"].lower()
    for i, f in enumerate(dosyalar):
        with Image.open(f) as r:
            r = ImageOps.exif_transpose(r)
            if o["boyut"] != "Aynı":
                r.thumbnail((int(o["boyut"]),) * 2, Image.LANCZOS)
            h = bos(Path(f).with_suffix("." + tur))
            if tur == "jpg":
                if r.mode in ("RGBA", "LA", "P"):
                    r = r.convert("RGBA")
                    z = Image.new("RGB", r.size, "white")
                    z.paste(r, mask=r.getchannel("A"))
                    r = z
                r.convert("RGB").save(h, "JPEG", quality=88, optimize=True)
            elif tur == "ico":
                r = ImageOps.pad(r.convert("RGBA"), (256, 256), color=(0, 0, 0, 0))
                r.save(h, sizes=[(n, n) for n in (16, 24, 32, 48, 64, 128, 256)])
            else:
                if r.mode not in ("RGB", "RGBA", "L"):
                    r = r.convert("RGBA")
                r.save(h, tur.upper(), **({"quality": 85} if tur == "webp" else {"optimize": True}))
        yaz("CIKTI", h)
        yaz("ILER", (i + 1) / len(dosyalar))


MODEL = "isnet-general-use.onnx"


def arkaplan(dosyalar, o):
    import numpy as np
    from PIL import Image, ImageOps
    m = Path.home() / "Documents" / "Kenar Ada" / "modeller" / MODEL
    if not m.exists():
        raise Sorun("Bu araç için gereken model henüz indirilmedi.")
    import onnxruntime as ort
    ort.set_default_logger_severity(3)
    s = ort.InferenceSession(str(m), providers=["CPUExecutionProvider"])
    ad = s.get_inputs()[0].name
    for i, f in enumerate(dosyalar):
        with Image.open(f) as r:
            r = ImageOps.exif_transpose(r).convert("RGBA")
        z = Image.new("RGB", r.size, "white")
        z.paste(r, mask=r.getchannel("A"))
        x = np.asarray(z.resize((1024, 1024), Image.LANCZOS), dtype=np.float32)
        x = (x / max(float(x.max()), 1e-6) - 0.5).transpose(2, 0, 1)[None]
        y = s.run(None, {ad: x})[0][0, 0]
        y = (y - y.min()) / max(float(y.max() - y.min()), 1e-6)
        maske = Image.fromarray((y * 255).astype("uint8")).resize(r.size, Image.LANCZOS)
        r.putalpha(Image.fromarray((np.asarray(maske, dtype=np.uint16) * np.asarray(r.getchannel("A"), dtype=np.uint16) // 255).astype("uint8")))
        if o["kirp"] and (kutu := r.getchannel("A").point(lambda v: 255 if v > 12 else 0).getbbox()):
            r = r.crop(kutu)
        if o["zemin"] != "Saydam":
            z = Image.new("RGB", r.size, "white" if o["zemin"] == "Beyaz" else "black")
            z.paste(r, mask=r.getchannel("A"))
            r = z
        h = bos(Path(f).with_name(Path(f).stem + " (arka plansız).png"))
        r.save(h, "PNG")
        yaz("CIKTI", h)
        yaz("ILER", (i + 1) / len(dosyalar))


GIZLI = {"creationflags": 0x08000000, "stdin": subprocess.DEVNULL}


def bilgi(f):
    p = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration:stream=codec_type,height", "-of", "json", f],
                       capture_output=True, **GIZLI)
    try:
        j = json.loads(p.stdout)
        v = next((s for s in j["streams"] if s["codec_type"] == "video"), None)
        return float(j["format"]["duration"]), (v or {}).get("height"), any(s["codec_type"] == "audio" for s in j["streams"])
    except (ValueError, KeyError):
        raise Sorun(f"{Path(f).name} okunamadı, video ya da ses dosyası olmayabilir.")


def ffmpeg(arg, sure, bas=0.0, pay=1.0, cwd=None):
    p = subprocess.Popen(["ffmpeg", "-hide_banner", "-loglevel", "error", "-nostats", "-progress", "pipe:1", "-n", *map(str, arg)],
                         stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf8", errors="replace", cwd=cwd, **GIZLI)
    son = ""
    for l in p.stdout:
        if m := re.match(r"out_time_us=(\d+)", l):
            yaz("ILER", round(bas + pay * min(1, int(m[1]) / 1e6 / max(sure, 0.1)), 3))
        elif not re.match(r"[a-z_0-9]+=", l) and l.strip():
            son = l.strip()
    if p.wait():
        raise Sorun("Video işlenemedi: " + son[:200])


def video_kucult(dosyalar, o):
    hedef_mb = float(o["mb"])
    for f in dosyalar:
        sure, boy, ses = bilgi(f)
        if boy is None:
            raise Sorun(f"{Path(f).name} içinde görüntü yok.")
        if os.path.getsize(f) <= hedef_mb * 1e6:
            yaz("NOT", f"{Path(f).name} zaten {hedef_mb:g} MB'tan küçük.")
            continue
        sesk = 96 if ses else 0
        kbps = hedef_mb * 8000 * 0.94 / sure - sesk
        if kbps < 90:
            raise Sorun(f"{Path(f).name} bu boyuta sığmayacak kadar uzun. Daha büyük bir boyut seç ya da önce kes.")
        en_boy = 1080 if kbps > 3500 else 720 if kbps > 1200 else 480 if kbps > 450 else 360
        olcek = ["-vf", f"scale=-2:{min(en_boy, boy) // 2 * 2}"]
        h = bos(Path(f).with_name(f"{Path(f).stem} ({hedef_mb:g} MB).mp4"))
        with tempfile.TemporaryDirectory() as t:
            ortak = ["-i", str(Path(f).resolve()), *olcek, "-c:v", "libx264", "-preset", "medium", "-b:v", f"{kbps:.0f}k", "-pix_fmt", "yuv420p"]
            ffmpeg([*ortak, "-pass", "1", "-an", "-f", "null", "NUL"], sure, 0, 0.45, t)
            ffmpeg([*ortak, "-pass", "2", *(["-c:a", "aac", "-b:a", "96k"] if ses else ["-an"]), "-movflags", "+faststart", h.resolve()], sure, 0.45, 0.55, t)
        yaz("CIKTI", h)


def saniye(s, bos_deger):
    if not s.strip():
        return bos_deger
    if not re.fullmatch(r"\d+([:.]\d+){0,2}", s.strip()):
        raise Sorun("Süreyi 1:30 gibi yaz.")
    t = 0
    for p in re.split(r"[:.]", s.strip()):
        t = t * 60 + int(p)
    return t


def video_kes(dosyalar, o):
    for f in dosyalar:
        sure, boy, _ = bilgi(f)
        a, b = saniye(o["bas"], 0), min(saniye(o["son"], sure), sure)
        if a >= b:
            raise Sorun("Bitiş, başlangıçtan sonra ve videonun içinde olmalı.")
        tur = o["tur"].lower()
        if tur == "gif" and b - a > 60:
            raise Sorun("GIF en fazla 60 saniye olabilir, daha kısa bir aralık seç.")
        if tur != "mp3" and boy is None:
            raise Sorun(f"{Path(f).name} içinde görüntü yok.")
        h = bos(Path(f).with_name(f"{Path(f).stem} (kesit).{tur}"))
        ek = {"mp4": ["-c:v", "libx264", "-crf", "20", "-pix_fmt", "yuv420p", "-vf", "scale=trunc(iw/2)*2:trunc(ih/2)*2", "-c:a", "aac", "-b:a", "160k", "-movflags", "+faststart"],
              "mp3": ["-vn", "-c:a", "libmp3lame", "-b:a", "192k"],
              "gif": ["-vf", "fps=12,scale=480:-2:flags=lanczos,split[a][b];[a]palettegen[p];[b][p]paletteuse", "-loop", "0"]}[tur]
        ffmpeg(["-ss", a, "-i", f, "-t", b - a, *ek, h], b - a)
        yaz("CIKTI", h)


def video_indir(dosyalar, o):
    import yt_dlp
    link = o["link"].strip()
    if not re.match(r"https?://\S+$", link):
        raise Sorun("Önce video linkini yapıştır.")
    k = Path.home() / "Videos" / "İndirilen videolar"
    k.mkdir(parents=True, exist_ok=True)

    def ilerle(d):
        t = d.get("total_bytes") or d.get("total_bytes_estimate")
        if d["status"] == "downloading" and t:
            yaz("ILER", round(0.95 * d["downloaded_bytes"] / t, 3))

    class Sus:
        def debug(self, m): pass
        info = warning = error = debug

    a = {"outtmpl": str(k / "%(title).150B [%(id)s].%(ext)s"), "noplaylist": True, "quiet": True, "no_warnings": True, "noprogress": True, "logger": Sus(),
         "format": "bv*+ba/b", "format_sort": [f"res:{o['kalite'].rstrip('p')}", "vcodec:h264", "acodec:m4a"], "merge_output_format": "mp4",
         "js_runtimes": {"node": {}}, "progress_hooks": [ilerle], "postprocessor_args": {"merger": ["-movflags", "+faststart"]}}
    try:
        with yt_dlp.YoutubeDL(a) as y:
            b = y.extract_info(link)
            b = b["entries"][0] if b.get("entries") else b
            yaz("CIKTI", b["requested_downloads"][0]["filepath"])
    except yt_dlp.utils.DownloadError as e:
        m = re.sub(r"\x1b\[[0-9;]*m", "", str(e)).replace("ERROR: ", "")
        if "login" in m.lower() or "sign in" in m.lower() or "cookies" in m.lower():
            raise Sorun("Site bu video için giriş istiyor, bu yüzden indirilemedi.")
        raise Sorun("Video indirilemedi: " + m[:180])


def qr(dosyalar, o):
    import pymupdf
    from PIL import Image
    if not o["metin"].strip():
        raise Sorun("Önce QR kodun içine girecek link ya da yazıyı yaz.")
    m = pymupdf.mupdf
    p = m.fz_new_barcode_pixmap(m.FZ_BARCODE_QRCODE, o["metin"].strip(), 0, 4, 1, 0)
    r = pymupdf.Pixmap("raw", p)
    i = Image.frombytes("L" if r.n == 1 else "RGB", (r.width, r.height), r.samples).convert("L")
    k = max(1, 1000 // i.width)
    i = i.resize((i.width * k, i.height * k), Image.NEAREST)
    z = Image.new("L", (i.width + 8 * k, i.height + 8 * k), 255)
    z.paste(i, (4 * k, 4 * k))
    kl = Path.home() / "Pictures" / "QR kodlar"
    kl.mkdir(parents=True, exist_ok=True)
    ad = re.sub(r'[<>:"/\\|?*\x00-\x1f]+', " ", re.sub(r"^https?://(www\.)?", "", o["metin"].strip()))[:50].strip(" .") or "QR"
    h = bos(kl / f"{ad}.png")
    z.save(h)
    yaz("CIKTI", h)


ISLER = {f.__name__: f for f in (onizle, sayfa, birlestir, resimden_pdf, pdf_resim, pdf_kucult, pdf_sifre, resim, arkaplan, video_kucult, video_kes, video_indir, qr)}

if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf8")
    j = json.loads(sys.stdin.buffer.read().decode("utf8"))
    try:
        ISLER[j["is"]](j["dosyalar"], j["secenek"])
    except Sorun as e:
        yaz("HATA", str(e).replace("\n", " "))
    except Exception as e:
        yaz("HATA", f"Beklenmeyen bir sorun çıktı: {type(e).__name__}: {e}".replace("\n", " ")[:300])
