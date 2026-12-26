using System;

namespace Auction
{
    /// <summary>宝石の競売。伯爵の応答と落札時の精算までを同期的に処理する。</summary>
    public sealed class FinalAuction
    {
        private readonly Random rng;
        private static readonly int[] Raises = { 50, 100, 200 };

        /// <summary>現在価格（万円）。</summary>
        public int Price { get; private set; }
        /// <summary>主人公の残高。決着後は精算済み。</summary>
        public int Player { get; private set; }
        /// <summary>伯爵の残高。決着後は精算済み。</summary>
        public int Count { get; private set; }
        /// <summary>主人公の精神力。</summary>
        public int PlayerHp { get; private set; } = 100;
        /// <summary>伯爵の精神力。</summary>
        public int CountHp { get; private set; } = 100;
        /// <summary>主人公の行動直後、伯爵の応札前の主人公の精神力。初回は開幕時の値。</summary>
        public int AfterPlayerHp { get; private set; } = 100;
        /// <summary>主人公の行動直後、伯爵の応札前の伯爵の精神力。初回は開幕時の値。</summary>
        public int AfterCountHp { get; private set; } = 100;
        /// <summary>直近の有効な操作で伯爵が応札したか。初回は伯爵が初値を付けたか。</summary>
        public bool Responded { get; private set; }
        /// <summary>伯爵の直近の上乗せ額。未入札ならゼロ。</summary>
        public int LastRaise { get; private set; }
        /// <summary>決着済みか。</summary>
        public bool Done { get; private set; }
        /// <summary>主人公が落札したか。</summary>
        public bool PlayerWon { get; private set; }
        /// <summary>決着理由。競売中は空文字。</summary>
        public string Reason { get; private set; } = "";

        /// <summary>通常競売の残高で開始する。伯爵が入札不能なら主人公から開始する。</summary>
        public FinalAuction(int player, int count, Random rng)
        {
            Player = player;
            Count = count;
            this.rng = rng ?? throw new ArgumentNullException(nameof(rng));
            if (Count >= 50) Respond(0);
            else if (Player < 50) Finish(false, "双方の資金不足で流札");
        }

        /// <summary>主人公が指定額を上乗せできるか。ゼロは撤退。</summary>
        public bool CanBid(int amount)
        {
            return !Done && (amount == 0 || Legal(amount, Player, PlayerHp));
        }

        /// <summary>主人公の手と伯爵の応答を処理する。不正な入力と決着後の入力は無視する。</summary>
        public void Bid(int amount)
        {
            if (!CanBid(amount)) return;
            Responded = false;
            if (amount == 0)
            {
                AfterPlayerHp = PlayerHp;
                AfterCountHp = CountHp;
                Finish(false, Price == 0 ? "主人公が撤退して流札" : "主人公が撤退");
                return;
            }

            Price += amount;
            PlayerHp -= Recoil(amount);
            CountHp = Math.Max(0, CountHp - Damage(amount, LastRaise));
            AfterPlayerHp = PlayerHp;
            AfterCountHp = CountHp;
            if (CountHp == 0) Finish(true, "伯爵の精神力が尽きた");
            else if (Count - Price < 50) Finish(true, "伯爵の資金不足");
            else Respond(amount);
        }

        private bool Legal(int amount, int funds, int hp)
        {
            return (amount == 50 || amount == 100 || amount == 200)
                && funds - Price >= amount && hp > Recoil(amount);
        }

        private static int Recoil(int amount) => amount == 200 ? 15 : amount == 100 ? 5 : 0;
        private static int Damage(int amount, int previous) =>
            amount == 50 && previous == 200 ? 20 : amount / 10;

        private void Respond(int previous)
        {
            // 小は反動なし。相手が次の小を払えなくなる手も即勝利に含める。
            int[] choices = new int[4];
            int size = 0;
            bool winning = false;
            foreach (int amount in Raises)
            {
                if (!Legal(amount, Count, CountHp)) continue;
                bool wins = Damage(amount, previous) >= PlayerHp || Player - Price - amount < 50;
                if (winning && !wins) continue;
                if (!winning && wins)
                {
                    winning = true;
                    size = 0;
                }
                choices[size++] = amount;
                if (amount == 50 && previous == 200) choices[size++] = amount;
            }

            LastRaise = choices[rng.Next(size)];
            Responded = true;
            Price += LastRaise;
            CountHp -= Recoil(LastRaise);
            PlayerHp = Math.Max(0, PlayerHp - Damage(LastRaise, previous));
            if (PlayerHp == 0) Finish(false, "主人公の精神力が尽きた");
            else if (Player - Price < 50) Finish(false, "主人公の資金不足");
        }

        private void Finish(bool won, string reason)
        {
            Done = true;
            PlayerWon = won;
            Reason = reason;
            if (won) Player -= Price;
            else Count -= Price;
        }
    }
}
