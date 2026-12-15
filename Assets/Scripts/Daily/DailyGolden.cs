using System;
using System.Collections.Generic;
using System.Text;

namespace Nexum.Daily
{
    /// <summary>
    /// ALTIN DOSYA: 60 tarih → bulmaca özeti. Üreteç ya da katalog değişir ve
    /// özet kayarsa test düşer; "geçmiş bulmacalar değişmesin" sözünün
    /// ölçüsü budur. Saf metin işi (dosya okuma yok): oyun tarafı ve testler
    /// dosyayı okuyup buraya verir.
    ///
    /// Biçim (satır tabanlı, insan okur, git farkı anlamlı):
    /// <code>
    /// generator=1
    /// catalog=645d930db75a185b
    /// epoch=2027-01-01
    /// 2027-01-01 1a2b3c4d5e6f7081 #1 Chain d5 S=9 L=11
    /// </code>
    /// ELLE DÜZENLENMEZ: üreteç sürümünü bilerek artırınca
    /// <c>NEXUM → Günlük Bulmaca → Altın Dosyayı Yaz</c> ile yeniden yazılır.
    /// </summary>
    public static class DailyGolden
    {
        public const int ExpectedCount = 60;

        public sealed class Line
        {
            public string Date;
            public string Digest;
            public string Summary;
        }

        public sealed class File
        {
            public int Generator;
            public string Catalog;
            public string Epoch;
            public List<Line> Lines = new List<Line>();
        }

        public static string Format(IList<DailyDate> dates, DailyCatalog catalog)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("generator=").Append(DailyTables.GeneratorVersion.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("catalog=").Append(catalog.Fingerprint).Append('\n');
            sb.Append("epoch=").Append(DailyCalendar.Epoch.ToString()).Append('\n');

            foreach (DailyDate d in dates)
            {
                DailyResult r = DailyGenerator.Generate(d, catalog);
                sb.Append(d.ToString()).Append(' ').Append(r.Puzzle.Digest()).Append(' ').Append(r.Puzzle.Summary()).Append('\n');
            }
            return sb.ToString();
        }

        public static File Parse(string text)
        {
            File f = new File();
            string[] satirlar = text.Replace("\r\n", "\n").Split('\n');

            foreach (string ham in satirlar)
            {
                string s = ham.Trim();
                if (s.Length == 0 || s[0] == '#') continue;

                if (s.StartsWith("generator=", StringComparison.Ordinal))
                {
                    f.Generator = int.Parse(s.Substring(10), System.Globalization.CultureInfo.InvariantCulture);
                }
                else if (s.StartsWith("catalog=", StringComparison.Ordinal)) f.Catalog = s.Substring(8);
                else if (s.StartsWith("epoch=", StringComparison.Ordinal)) f.Epoch = s.Substring(6);
                else
                {
                    int a = s.IndexOf(' ');
                    int b = a < 0 ? -1 : s.IndexOf(' ', a + 1);
                    Line l = new Line();
                    l.Date = a < 0 ? s : s.Substring(0, a);
                    l.Digest = a < 0 ? "" : (b < 0 ? s.Substring(a + 1) : s.Substring(a + 1, b - a - 1));
                    l.Summary = b < 0 ? "" : s.Substring(b + 1);
                    f.Lines.Add(l);
                }
            }
            return f;
        }

        /// <summary>Boş liste = altın dosya canlı üreteçle ve katalogla tutarlı.</summary>
        public static List<string> Check(string text, DailyCatalog catalog)
        {
            List<string> sorun = new List<string>();
            File f;
            try { f = Parse(text); }
            catch (Exception e) { sorun.Add("altın dosya okunamadı: " + e.Message); return sorun; }

            if (f.Generator != DailyTables.GeneratorVersion)
            {
                sorun.Add("üreteç sürümü " + DailyTables.GeneratorVersion + ", altın dosya " + f.Generator + " diyor");
            }
            if (f.Epoch != DailyCalendar.Epoch.ToString())
            {
                sorun.Add("başlangıç tarihi (epoch) " + DailyCalendar.Epoch + ", altın dosya " + f.Epoch + " diyor");
            }
            if (f.Catalog != catalog.Fingerprint)
            {
                sorun.Add("KATALOG DEĞİŞTİ (parmak izi " + f.Catalog + " -> " + catalog.Fingerprint + "): tarif/taş/formül " +
                          "değişti. Geçmiş bulmacaları korumak için üreteç sürümünü artır, eski sürümün katalog " +
                          "kopyasını dondur, sonra altın dosyayı yeniden yaz");
            }
            if (f.Lines.Count != ExpectedCount) sorun.Add("altın dosyada " + f.Lines.Count + " tarih var, " + ExpectedCount + " olmalı");

            // Özet karşılaştırması katalog/sürüm tutarsızken de koşar: hangi günlerin
            // kaydığını göstermek, "değişti" demekten daha çok bilgi verir.
            foreach (Line l in f.Lines)
            {
                DailyDate d;
                if (!DailyDate.TryParse(l.Date, out d)) { sorun.Add("altın dosyada geçersiz tarih: " + l.Date); continue; }

                DailyResult r;
                try { r = DailyGenerator.Generate(d, catalog); }
                catch (Exception e) { sorun.Add(l.Date + ": üretilemedi (" + e.Message + ")"); continue; }

                string ozet = r.Puzzle.Digest();
                if (ozet != l.Digest)
                {
                    sorun.Add(l.Date + ": özet " + l.Digest + " beklenirken " + ozet + " üretildi  [" + l.Summary + " -> " + r.Puzzle.Summary() + "]");
                }
            }
            return sorun;
        }

        /// <summary>
        /// 60 tarih: epoch'tan itibaren 45 ardışık gün + 15 özel gün (yıl sonu,
        /// artık gün, yüzyıl kuralı, epoch öncesi / negatif numara).
        /// </summary>
        public static List<DailyDate> Dates()
        {
            List<DailyDate> d = new List<DailyDate>();
            for (int i = 0; i < 45; i++) d.Add(DailyCalendar.Epoch.AddDays(i));

            string[] ozel =
            {
                "2026-01-01",   // epoch'tan önce: negatif numara
                "2026-12-15",   // bu adımın başladığı gün
                "2026-12-31",   // epoch'tan önceki gün: numara 0
                "2027-12-31",
                "2028-02-28",
                "2028-02-29",   // artık gün
                "2028-03-01",
                "2028-12-31",   // artık yılın son günü
                "2029-01-01",
                "2030-06-15",
                "2035-07-04",
                "2050-01-01",
                "2100-02-28",
                "2100-03-01",   // 2100 artık yıl DEĞİL (yüzyıl kuralı)
                "2400-02-29",   // 2400 artık yıl (400 kuralı)
            };
            foreach (string s in ozel)
            {
                DailyDate x;
                if (!DailyDate.TryParse(s, out x)) throw new InvalidOperationException("altın tarih geçersiz: " + s);
                d.Add(x);
            }
            return d;
        }
    }
}
