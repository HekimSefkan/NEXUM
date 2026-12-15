namespace Nexum.Daily
{
    /// <summary>
    /// 4x4 tahtada KAYDIRMA — <c>GridManager.Shift</c>'in saf (Unity'siz)
    /// kopyası. Aynı algoritma, aynı tarama sırası:
    ///
    ///  * hedef kenara en yakın hücreden başlayarak tek hücrelik tarama,
    ///    hiçbir taş ilerlemeyene kadar tekrar (en çok 24 tur);
    ///  * boş hücreye kayma önce, birleşme sonra denenir;
    ///  * bu kaydırmada ÜRETİLMİŞ bir bileşik aynı kaydırmada ikinci kez
    ///    birleşmez (işaret taşla birlikte kayar).
    ///
    /// Rastgele doğma, entropi cezası ve Joker YOK: günlük bulmaca tahtası
    /// sabittir. Gerçek oyunla eşitlik <c>DailyParityTests</c> ile ölçülür
    /// (rastgele tahtalar, dört yön, gerçek GridManager).
    /// </summary>
    public static class DailyBoard
    {
        public const int Cells = 16;
        public const int Up = 0;
        public const int Down = 1;
        public const int Left = 2;
        public const int Right = 3;

        private static readonly int[] ScanUp = { 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 };
        private static readonly int[] ScanDown = { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1, 0 };
        private static readonly int[] ScanLeft = { 1, 2, 3, 5, 6, 7, 9, 10, 11, 13, 14, 15 };
        private static readonly int[] ScanRight = { 14, 13, 12, 10, 9, 8, 6, 5, 4, 2, 1, 0 };

        private static readonly int[][] Scan = { ScanUp, ScanDown, ScanLeft, ScanRight };
        private static readonly int[] Step = { -4, 4, -1, 1 };

        public static string DirectionName(int dir)
        {
            switch (dir)
            {
                case Up: return "up";
                case Down: return "down";
                case Left: return "left";
                default: return "right";
            }
        }

        /// <summary>
        /// Tahtayı yerinde kaydırır. Dönüş: tahta DEĞİŞTİ mi (oyundaki
        /// <c>actionHappened || moveHappened</c>; değişmeyen hamle sayılmaz).
        /// <paramref name="products"/> bu kaydırmada üretilen taşların kimlikleri
        /// (en fazla 8 birleşme olabilir; dizi >= 16 olmalı).
        /// <paramref name="unsafeMerge"/>: bilgi güvenli OLMAYAN bir tarif tetiklendi.
        /// <paramref name="excluded"/>: yok sayılan tarif (null = hepsi geçerli).
        /// </summary>
        public static bool Shift(byte[] cells, int dir, DailyCatalog catalog, DailyRecipe excluded,
                                 int[] products, out int productCount, out bool unsafeMerge, byte[] mark)
        {
            int[] scan = Scan[dir];
            int step = Step[dir];

            for (int i = 0; i < Cells; i++) mark[i] = 0;

            productCount = 0;
            unsafeMerge = false;
            bool moved = false;
            bool merged = false;

            int safety = 0;
            bool pass;
            do
            {
                pass = false;

                for (int k = 0; k < scan.Length; k++)
                {
                    int i = scan[k];
                    byte cur = cells[i];
                    if (cur == 0) continue;

                    int target = i + step;
                    byte tgt = cells[target];

                    if (tgt == 0)
                    {
                        cells[target] = cur;
                        cells[i] = 0;
                        mark[target] = mark[i];
                        mark[i] = 0;
                        moved = true;
                        pass = true;
                        continue;
                    }

                    if (mark[i] != 0 || mark[target] != 0) continue;

                    DailyRecipe recipe = catalog.RecipeFor(cur, tgt);
                    if (recipe == null || recipe == excluded) continue;

                    cells[target] = (byte)recipe.Product;
                    cells[i] = 0;
                    mark[target] = 1;
                    mark[i] = 0;

                    if (productCount < products.Length) products[productCount] = recipe.Product;
                    productCount++;
                    if (!recipe.KnowledgeSafe) unsafeMerge = true;

                    merged = true;
                    pass = true;
                }

                safety++;
            }
            while (pass && safety < 24);

            return moved || merged;
        }
    }
}
