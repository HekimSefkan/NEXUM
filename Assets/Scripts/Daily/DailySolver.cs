using System;
using System.Collections.Generic;

namespace Nexum.Daily
{
    public struct DailyGoalSpec
    {
        public int Tile;      // taş kimliği
        public int Amount;    // üretilmesi gereken adet (üretim OLAYI sayılır — oyundaki sayaç gibi)

        public DailyGoalSpec(int tile, int amount)
        {
            Tile = tile;
            Amount = amount;
        }
    }

    public sealed class DailySolveResult
    {
        public bool Solved;
        public int Length;          // en kısa çözüm (hamle); Solved ise geçerli
        public int[] Path;          // yön dizisi
        public int Nodes;           // ziyaret edilen farklı durum sayısı
        public bool Capped;         // düğüm sınırına takıldı (sonuç KESİN DEĞİL)
        public bool UnsafeMerge;    // taranan oyunlarda bilgi-güvenli olmayan tarif tetiklendi
    }

    /// <summary>
    /// Genişlik öncelikli arama (BFS) — en kısa çözümü BULUR, tahmin etmez.
    /// Durum = tahta + hedef sayaçları. Zaman sınırı YOK: kesme ölçütü
    /// düğüm sayısıdır, böylece sonuç cihazdan bağımsız ve tekrarlanabilir.
    /// </summary>
    public static class DailySolver
    {
        private struct Key : IEquatable<Key>
        {
            public ulong A;
            public ulong B;

            public bool Equals(Key o) { return A == o.A && B == o.B; }
            public override bool Equals(object obj) { return obj is Key && Equals((Key)obj); }
            public override int GetHashCode()
            {
                unchecked { return (int)((A * 0x9E3779B97F4A7C15UL ^ B * 0xC2B2AE3D27D4EB4FUL) >> 32); }
            }
        }

        /// <summary>En kısa çözüm; <paramref name="maxDepth"/> içinde yoksa Solved = false.</summary>
        public static DailySolveResult FindShortest(DailyCatalog catalog, byte[] board, DailyGoalSpec[] goals,
                                                    int maxDepth, int nodeCap, DailyRecipe excluded)
        {
            return Search(catalog, board, goals, maxDepth, nodeCap, excluded, true);
        }

        /// <summary>
        /// Çözüm bulununca DURMAZ: <paramref name="depth"/> hamleye kadar
        /// ulaşılabilen her durumu tarar (hedefe varılan durumlar genişletilmez —
        /// oyun orada biter) ve güvenli olmayan bir tarifin tetiklenip
        /// tetiklenmediğini bildirir.
        /// </summary>
        public static DailySolveResult ScanUnsafe(DailyCatalog catalog, byte[] board, DailyGoalSpec[] goals,
                                                  int depth, int nodeCap, DailyRecipe excluded)
        {
            return Search(catalog, board, goals, depth, nodeCap, excluded, false);
        }

        private static DailySolveResult Search(DailyCatalog catalog, byte[] board, DailyGoalSpec[] goals,
                                               int maxDepth, int nodeCap, DailyRecipe excluded, bool stopAtGoal)
        {
            DailySolveResult sonuc = new DailySolveResult();
            if (goals.Length > 6) throw new ArgumentException("en çok 6 hedef");

            int g = goals.Length;
            List<byte> cellsPool = new List<byte>(1024);
            List<byte> counts = new List<byte>(256);
            List<int> parent = new List<int>(256);
            List<byte> moveOf = new List<byte>(256);
            Dictionary<Key, int> visited = new Dictionary<Key, int>(256);

            byte[] work = new byte[DailyBoard.Cells];
            byte[] mark = new byte[DailyBoard.Cells];
            int[] products = new int[DailyBoard.Cells];
            byte[] cnt = new byte[Math.Max(g, 1)];

            // başlangıç durumu
            for (int i = 0; i < DailyBoard.Cells; i++) cellsPool.Add(board[i]);
            for (int j = 0; j < g; j++) counts.Add(0);
            parent.Add(-1);
            moveOf.Add(0);
            visited[MakeKey(board, cnt, g)] = 0;

            int levelStart = 0;
            int levelEnd = 1;

            for (int depth = 0; depth < maxDepth; depth++)
            {
                for (int s = levelStart; s < levelEnd; s++)
                {
                    for (int dir = 0; dir < 4; dir++)
                    {
                        for (int i = 0; i < DailyBoard.Cells; i++) work[i] = cellsPool[s * DailyBoard.Cells + i];
                        for (int j = 0; j < g; j++) cnt[j] = counts[s * g + j];

                        int n;
                        bool unsafeMerge;
                        bool changed = DailyBoard.Shift(work, dir, catalog, excluded, products, out n, out unsafeMerge, mark);
                        if (!changed) continue;
                        if (unsafeMerge) sonuc.UnsafeMerge = true;

                        for (int p = 0; p < n && p < products.Length; p++)
                        {
                            for (int j = 0; j < g; j++)
                            {
                                if (products[p] == goals[j].Tile && cnt[j] < goals[j].Amount) cnt[j]++;
                            }
                        }

                        Key key = MakeKey(work, cnt, g);
                        if (visited.ContainsKey(key)) continue;

                        int index = parent.Count;
                        visited[key] = index;
                        for (int i = 0; i < DailyBoard.Cells; i++) cellsPool.Add(work[i]);
                        for (int j = 0; j < g; j++) counts.Add(cnt[j]);
                        parent.Add(s);
                        moveOf.Add((byte)dir);

                        if (AllMet(cnt, goals, g))
                        {
                            if (stopAtGoal)
                            {
                                sonuc.Solved = true;
                                sonuc.Length = depth + 1;
                                sonuc.Path = Reconstruct(parent, moveOf, index, depth + 1);
                                sonuc.Nodes = parent.Count;
                                return sonuc;
                            }
                            // Hedefe varılan durum terminal: oyun orada biter, genişletilmez.
                            // Tahtası boşaltılırsa hiçbir hamle onu değiştirmez (genişleme yok).
                            for (int i = 0; i < DailyBoard.Cells; i++) cellsPool[index * DailyBoard.Cells + i] = 0;
                        }

                        if (parent.Count > nodeCap)
                        {
                            sonuc.Capped = true;
                            sonuc.Nodes = parent.Count;
                            return sonuc;
                        }
                    }
                }

                int yeniBas = levelEnd;
                int yeniSon = parent.Count;
                if (yeniSon == yeniBas) break;

                levelStart = yeniBas;
                levelEnd = yeniSon;
            }

            sonuc.Nodes = parent.Count;
            return sonuc;
        }

        private static bool AllMet(byte[] cnt, DailyGoalSpec[] goals, int g)
        {
            for (int j = 0; j < g; j++) if (cnt[j] < goals[j].Amount) return false;
            return true;
        }

        private static Key MakeKey(byte[] cells, byte[] cnt, int g)
        {
            Key k = new Key();
            ulong a = 0;
            for (int i = 0; i < 12; i++) a = (a << 5) | (ulong)cells[i];
            ulong b = 0;
            for (int i = 12; i < 16; i++) b = (b << 5) | (ulong)cells[i];
            for (int j = 0; j < g; j++) b = (b << 3) | (ulong)(uint)(cnt[j] & 7);
            k.A = a;
            k.B = b;
            return k;
        }

        private static int[] Reconstruct(List<int> parent, List<byte> moveOf, int index, int length)
        {
            int[] path = new int[length];
            int at = index;
            for (int i = length - 1; i >= 0; i--)
            {
                path[i] = moveOf[at] & 0x7F;
                at = parent[at];
            }
            return path;
        }
    }
}
