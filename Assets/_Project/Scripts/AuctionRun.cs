using System;
using System.Collections.Generic;

namespace Auction
{
    /// <summary>一回の競売。残高の精算は各競売に任せ、通常品の記録だけを保持する。</summary>
    public sealed class AuctionRun
    {
        private readonly Random _random;
        private readonly List<int> _mistakes = new List<int>();
        public IReadOnlyList<int> Mistakes => _mistakes;
        public int Item { get; private set; } = -1;
        public NormalAuction Normal { get; private set; }
        public FinalAuction Final { get; private set; }
        public int Player => Final?.Player ?? Normal.Player;
        public int Count => Final?.Count ?? Normal.Count;
        public int Price => Final?.Price ?? Normal.Price;
        public bool Done => Final?.Done ?? Normal.Done;
        public bool Won => Final?.PlayerWon ?? Normal.PlayerWon;
        public int PlayerSpent { get; private set; }
        public int CountSpent { get; private set; }
        public int Raise => Final?.LastRaise ?? Normal.LastRaise;

        public AuctionRun(Random random)
        {
            _random = random;
            Next();
        }

        public bool CanBid(int amount) => Final?.CanBid(amount) ?? Normal.CanBid(amount);

        public void Bid(int amount)
        {
            if (!CanBid(amount)) return;
            if (Final != null) Final.Bid(amount);
            else
            {
                Normal.Bid(amount);
                Record();
            }
        }

        public void Next()
        {
            if (Final != null || (Normal != null && !Done)) return;
            int player = Normal?.Player ?? 1000;
            int count = Normal?.Count ?? 2000;
            Item = count < 10 ? 5 : Item + 1;
            if (Item == 5)
            {
                Final = new FinalAuction(player, count, _random);
                Normal = null;
                return;
            }
            Normal = new NormalAuction(Item, player, count, _random);
            Record();
        }

        private void Record()
        {
            if (!Normal.Done) return;
            if (Normal.PlayerWon)
            {
                PlayerSpent += Normal.Price;
                _mistakes.Add(Item);
            }
            else CountSpent += Normal.Price;
        }
    }
}
