using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Nexum.Daily
{
    /// <summary>
    /// YASAKLI API TARAMASI: üreteç kaynağında "aynı tarih → aynı bulmaca"
    /// sözünü bozabilecek çağrıların bulunmadığını gösterir.
    ///
    /// Yorumlar ve metin sabitleri ÖNCE ayıklanır; kalan koda bakılır. Yani
    /// bir yorumda "System.Random kullanılmaz" yazmak taramaya takılmaz,
    /// ama kodda kullanmak takılır. Derleme düzeyindeki ikinci kapı
    /// <c>noEngineReferences</c>: <c>UnityEngine.Random</c> bu derlemede
    /// derlenemez bile.
    ///
    /// Bu tarama KAYNAK METNİ üzerinde çalışır (dosya okumaz): test ve
    /// doğrulayıcı dosyayı okuyup verir.
    /// </summary>
    public static class DailySourceGuard
    {
        private sealed class Rule
        {
            public string Name;
            public Regex Pattern;
        }

        private static readonly Rule[] Rules =
        {
            R("string/nesne GetHashCode çağrısı (kararsız karma)", @"\.\s*GetHashCode\s*\("),
            R("HashCode.Combine", @"\bHashCode\b"),
            R("RuntimeHelpers", @"\bRuntimeHelpers\b"),
            R("System.Random / new Random", @"\bSystem\s*\.\s*Random\b|\bnew\s+Random\b"),
            R("Random.* (UnityEngine.Random)", @"\bRandom\s*\."),
            R("UnityEngine", @"\bUnityEngine\b"),
            R("DateTime / DateTimeOffset / TimeZone", @"\bDateTime(Offset)?\b|\bTimeZone(Info)?\b"),
            R("Environment (TickCount vb.)", @"\bEnvironment\b"),
            R("Stopwatch / Time", @"\bStopwatch\b|\bTime\s*\.\s*(time|realtimeSinceStartup|unscaledTime)\b"),
            R("Guid", @"\bGuid\b"),
            R("kayan nokta (float/double/decimal)", @"\b(float|double|decimal)\b"),
            R("Thread / Task", @"\b(Thread|Task|Parallel)\b"),
        };

        private static Rule R(string name, string pattern)
        {
            Rule r = new Rule();
            r.Name = name;
            r.Pattern = new Regex(pattern, RegexOptions.CultureInvariant);
            return r;
        }

        /// <summary>Boş liste = temiz. Her madde "dosya:satır: kural" biçiminde.</summary>
        public static List<string> Scan(string fileName, string source)
        {
            List<string> bulgu = new List<string>();
            string kod = StripCommentsAndStrings(source);
            string[] satirlar = kod.Split('\n');

            for (int i = 0; i < satirlar.Length; i++)
            {
                foreach (Rule r in Rules)
                {
                    if (r.Pattern.IsMatch(satirlar[i]))
                    {
                        bulgu.Add(fileName + ":" + (i + 1) + ": yasaklı kullanım -> " + r.Name);
                    }
                }
            }
            return bulgu;
        }

        /// <summary>Satır sayısını koruyarak // ve /* */ yorumlarını ile "..." sabitlerini boşaltır.</summary>
        public static string StripCommentsAndStrings(string s)
        {
            StringBuilder sb = new StringBuilder(s.Length);
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                char n = i + 1 < s.Length ? s[i + 1] : '\0';

                if (c == '/' && n == '/')
                {
                    while (i < s.Length && s[i] != '\n') i++;
                }
                else if (c == '/' && n == '*')
                {
                    i += 2;
                    while (i < s.Length && !(s[i] == '*' && i + 1 < s.Length && s[i + 1] == '/'))
                    {
                        if (s[i] == '\n') sb.Append('\n');
                        i++;
                    }
                    i += 2;
                }
                else if (c == '"')
                {
                    sb.Append("\"\"");
                    i++;
                    while (i < s.Length && s[i] != '"')
                    {
                        if (s[i] == '\\') i++;
                        if (i < s.Length && s[i] == '\n') sb.Append('\n');
                        i++;
                    }
                    i++;
                }
                else if (c == '\'')
                {
                    sb.Append("' '");
                    i++;
                    while (i < s.Length && s[i] != '\'')
                    {
                        if (s[i] == '\\') i++;
                        i++;
                    }
                    i++;
                }
                else
                {
                    sb.Append(c);
                    i++;
                }
            }
            return sb.ToString();
        }
    }
}
