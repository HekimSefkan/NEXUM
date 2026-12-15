using System.Globalization;
using System.Text;

namespace Nexum.Daily
{
    /// <summary>
    /// Kararlı karma: FNV-1a 64 bit. <c>string.GetHashCode</c> KULLANILMAZ —
    /// .NET/Mono/IL2CPP sürümleri ve çalıştırmalar arasında farklı değer
    /// verebilir; günlük bulmaca "herkes aynı gün aynı bulmacayı alır" der.
    ///
    /// Girdi UTF-8 baytlarıdır (tarih dizgisi ASCII). Algoritma ve sabitler
    /// yayınlanmış FNV-1a 64 tanımıdır; testler bilinen vektörleri sınar.
    /// </summary>
    public static class DailyHash
    {
        public const ulong OffsetBasis = 14695981039346656037UL;
        public const ulong Prime = 1099511628211UL;

        public static ulong Fnv1a64(string text)
        {
            return Fnv1a64(Encoding.UTF8.GetBytes(text));
        }

        public static ulong Fnv1a64(byte[] bytes)
        {
            ulong h = OffsetBasis;
            for (int i = 0; i < bytes.Length; i++)
            {
                h ^= bytes[i];
                unchecked { h *= Prime; }
            }
            return h;
        }

        /// <summary>16 haneli küçük harf onaltılık (kültürden bağımsız).</summary>
        public static string Hex(ulong value)
        {
            return value.ToString("x16", CultureInfo.InvariantCulture);
        }
    }
}
