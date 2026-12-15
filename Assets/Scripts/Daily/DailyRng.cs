using System;
using System.Collections.Generic;

namespace Nexum.Daily
{
    /// <summary>
    /// Günlük bulmacanın KENDİ rastgele sayı üreteci: PCG32 (XSH-RR, 64 bit
    /// durum). <c>System.Random</c> ve <c>UnityEngine.Random</c> bilerek
    /// kullanılmaz: ikisinin algoritması sürümler arasında değişebilir ve
    /// bulmaca "aynı tarih → aynı bulmaca" sözünü kaybeder.
    ///
    /// Yalnızca tamsayı aritmetiği kullanılır (kayan nokta yok).
    /// Referans: pcg-c-basic <c>pcg32_srandom_r</c> / <c>pcg32_random_r</c>.
    /// </summary>
    public sealed class DailyRng
    {
        private const ulong Multiplier = 6364136223846793005UL;

        private ulong state;
        private readonly ulong inc;

        public DailyRng(ulong seed, ulong stream)
        {
            state = 0UL;
            unchecked { inc = (stream << 1) | 1UL; }
            NextU32();
            unchecked { state += seed; }
            NextU32();
        }

        public uint NextU32()
        {
            ulong old = state;
            unchecked
            {
                state = old * Multiplier + inc;
                uint xorshifted = (uint)(((old >> 18) ^ old) >> 27);
                int rot = (int)(old >> 59);
                return (xorshifted >> rot) | (xorshifted << ((-rot) & 31));
            }
        }

        /// <summary>[0, bound) — kayma (modulo bias) olmadan.</summary>
        public int NextBelow(int bound)
        {
            if (bound <= 0) throw new ArgumentOutOfRangeException("bound");

            uint b = (uint)bound;
            uint threshold = unchecked((uint)(-(int)b)) % b;
            while (true)
            {
                uint r = NextU32();
                if (r >= threshold) return (int)(r % b);
            }
        }

        public T Pick<T>(IList<T> list)
        {
            if (list.Count == 0) throw new InvalidOperationException("Pick: boş liste");
            return list[NextBelow(list.Count)];
        }

        /// <summary>Fisher–Yates; sabit sırada rastgele sayı tüketir.</summary>
        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = NextBelow(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
