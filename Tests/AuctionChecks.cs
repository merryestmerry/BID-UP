using System;
using System.Collections.Generic;
using System.Linq;
using Auction;

static class AuctionChecks
{
    sealed class High : Random
    {
        public override int Next(int maxValue) => maxValue - 1;
    }

    static void Check(bool condition, string label, int seed = -1)
    {
        if (!condition) throw new Exception($"{label} (seed={seed})");
    }

    static void Main()
    {
        var run = new AuctionRun(new Random(3));
        run.Bid(10);
        Check(run.Price == 30, "first reply");
        run.Bid(0);
        run.Bid(0);
        Check(run.Count == 1970 && run.Player == 1000 && run.CountSpent == 30, "settlement");
        var final = new FinalAuction(1000, 250, new High());
        Check(final.Price == 200 && final.PlayerHp == 80 && final.CountHp == 85, "opening");
        final.Bid(50);
        Check(final.Price == 250 && final.PlayerHp == 80 && final.CountHp == 65 && final.PlayerWon, "counter");
        Check(new FinalAuction(0, 0, new High()).Done, "no funds");

        int wins = 0;
        for (int seed = 0; seed < 10000; seed++)
            if (Simulate(seed)) wins++;
        Console.WriteLine($"10000 runs passed, wins {wins}");
    }

    static bool Simulate(int seed)
    {
        // 比較用に旧測定と同じ乱数列を対戦相手と共有する。
        var rng = new Random(seed);
        var run = new AuctionRun(rng);
        var mistakes = new List<int>();
        for (int item = 0; item < 6; item++)
        {
            Check(run.Item == item, "item order in sample", seed);
            int turns = 0;
            int[] bids = item == 5 ? new[] { 50, 100, 200 } : new[] { 10, 30, 50 };
            while (!run.Done)
            {
                Check(++turns < 100, "turn limit", seed);
                int bid = bids[rng.Next(3)];
                if (!run.CanBid(bid)) bid = bids[0];
                Check(run.CanBid(bid), "minimum bid", seed);
                run.Bid(item != 5 && rng.Next(6) == 0 ? 0 : bid);
            }
            if (item < 5 && run.Won) mistakes.Add(item);
            int player = run.Player, count = run.Count;
            run.Bid(0);
            Check(run.Player == player && run.Count == count && player >= 0 && count >= 0, "balance", seed);
            Check(run.Mistakes.SequenceEqual(mistakes), "mistake order", seed);
            Check(player + count + run.CountSpent + run.PlayerSpent + (item == 5 ? run.Price : 0) == 3000,
                "total funds", seed);
            run.Next();
        }
        return run.Won;
    }
}
