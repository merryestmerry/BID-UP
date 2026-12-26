using System;

namespace Auction
{
    /// <summary>通常商品一品の入札と清算。金額の単位は万円。</summary>
    public sealed class NormalAuction
    {
        private static readonly int[] Prices = { 150, 200, 200, 150, 100 };
        private static readonly double[] Preferences = { 0.7, 1.5, 1.8, 0.7, 1.8 };
        private static readonly double[] Multipliers = { 1, 1.15, 1.35, 0.90, 0 };
        private readonly double valuation;

        /// <summary>現在価格。終了後は落札額。</summary>
        public int Price { get; private set; }
        /// <summary>この商品の入札で累積した感情値。</summary>
        public int Heat { get; private set; }
        /// <summary>主人公の残金。</summary>
        public int Player { get; private set; }
        /// <summary>伯爵の残金。</summary>
        public int Count { get; private set; }
        /// <summary>冷静、対抗心、激怒、動揺、心が折れるの順に0～4。</summary>
        public int Mood => Heat < 25 ? 0 : Heat < 55 ? 1 : Heat < 80 ? 2 : Heat < 100 ? 3 : 4;
        /// <summary>上限に対する価格の割合。0が最も余裕あり、3が限界間近。</summary>
        public int Margin { get; private set; }
        /// <summary>主人公の上乗せ直後、伯爵が応札する前の予算帯。思考不要なら -1。</summary>
        public int ThinkingBand { get; private set; } = -1;
        /// <summary>商品の参考価格。</summary>
        public int ReferencePrice { get; }
        /// <summary>直近の操作に対する伯爵の上乗せ額。応答なしなら0。</summary>
        public int LastRaise { get; private set; }
        /// <summary>終了済みなら真。</summary>
        public bool Done { get; private set; }
        /// <summary>主人公が落札した場合だけ真。</summary>
        public bool PlayerWon { get; private set; }

        /// <summary>商品番号0～4で開始し、個体差を一度だけ決める。</summary>
        public NormalAuction(int index, int player, int count, Random rng)
        {
            ReferencePrice = Prices[index];
            Player = player;
            Count = count;
            if (count < 10)
            {
                Done = true;
                return;
            }

            valuation = ReferencePrice * Preferences[index] * (0.9 + rng.NextDouble() * 0.2);
            Price = 10;
            Margin = GetBudgetBand(Limit);
            CheckPlayerFunds();
        }

        private double Limit => Math.Min(Count, valuation * Multipliers[Mood]);

        /// <summary>0は撤退。入札は指定の三種類かつ所持金以内に限る。</summary>
        public bool CanBid(int amount) => !Done && (amount == 0 ||
            ((amount == 10 || amount == 30 || amount == 50) && Price + amount <= Player));

        /// <summary>伯爵の応答と必要な清算まで進める。無効な操作は無視する。</summary>
        public void Bid(int amount)
        {
            if (!CanBid(amount)) return;
            LastRaise = 0;
            ThinkingBand = -1;
            if (amount == 0)
            {
                Settle(false);
                return;
            }

            Price += amount;
            Heat += amount == 10 ? 3 : amount == 30 ? 12 : 23;
            double limit = Limit;
            // 思考時間は主人公の提示額、台詞は応札後の価格で決める。
            if (limit > 0) ThinkingBand = GetBudgetBand(limit);
            double remaining = limit - Price;
            if (remaining < 10)
            {
                Margin = GetBudgetBand(limit);
                Settle(true);
                return;
            }

            if (Mood == 2 && remaining >= 100) LastRaise = 50;
            else if ((Mood == 1 || Mood == 2) && remaining >= 50) LastRaise = 30;
            else LastRaise = 10;
            Price += LastRaise;
            Margin = GetBudgetBand(limit);
            CheckPlayerFunds();
        }

        private int GetBudgetBand(double limit)
        {
            return Price < limit * 0.4 ? 0 : Price < limit * 0.65 ? 1 :
                Price < limit * 0.85 ? 2 : 3;
        }

        private void CheckPlayerFunds()
        {
            if (!CanBid(10)) Settle(false);
        }

        private void Settle(bool playerWon)
        {
            Done = true;
            PlayerWon = playerWon;
            if (playerWon) Player -= Price;
            else Count -= Price;
        }
    }
}
