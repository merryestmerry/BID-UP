using System;
using System.Reflection;
using Auction;

class JamLogicTest
{
    private static int assertions;
    private static void Assert(bool ok, string where)
    {
        if (!ok) throw new Exception(where);
        assertions++;
    }

    private class Plan : Random
    {
        public int[] Moves;
        public int Calls;
        public Plan(params int[] moves) { Moves = moves; }
        public override int Next(int n) {return Calls < Moves.Length ? Math.Min(n-1, Moves[Calls++]) : 0;}
        public override double NextDouble() {return .5;}
    }

    private static void Set(object owner, string name, int value)
    {
        owner.GetType().GetProperty(name).SetValue(owner, value);
    }

    static void Normal()
    {
        var a = new NormalAuction(0,1000,2000,new Plan());
        Assert(a.Price == 10 && a.ThinkingBand == -1, "begin");
        a.Bid(10);
        Assert(a.Price == 30 && a.LastRaise == 10 && a.ThinkingBand == 0, "first");
        a.Bid(0); a.Bid(0); a.Bid(10);
        Assert(a.Done && a.Count == 1970 && a.Player == 1000 && a.ThinkingBand == -1, "pass");
        a = new NormalAuction(0,1000,2000,new Plan());
        a.Bid(10);a.Bid(50);a.Bid(30);
        Assert(a.Done && a.Price==120 && a.Player==880 && a.Count==2000 && a.PlayerWon && a.Mood==1 && a.ThinkingBand==3,"budget exit");
        a = new NormalAuction(2,1000,2000,new Plan());
        foreach (int x in new[]{50,50,50,10,10,10}) a.Bid(x);
        Assert(!a.Done && a.Heat == 78, "before heat cap");
        a.Bid(50);
        Assert(a.Done && a.Mood==4 && a.Heat==101 && a.ThinkingBand==-1 && a.PlayerWon,"cap");
        foreach (int heat in new[]{0,24,25,54,55,79,80,99,100})
        {
            a = new NormalAuction(2,1000,2000,new Plan());
            Set(a,"Heat",heat);
            Assert(a.Mood==(heat<=24?0:heat<=54?1:heat<=79?2:heat<=99?3:4), "heat boundary");
        }
        foreach (int price in new[]{70,80,90,120,130,140,160,170,180,190,200})
        {
            a = new NormalAuction(2,1000,200,new Plan());
            Set(a,"Price",price-10);
            a.Bid(10);
            Assert(a.ThinkingBand==(price<80?0:price<130?1:price<170?2:3), "think boundary");
            Assert(a.Margin==(a.Price<80?0:a.Price<130?1:a.Price<170?2:3), "speech boundary");
            Assert(a.LastRaise==(price==200?0:10), "last 10");
        }
        a = new NormalAuction(0,20,2000,new Plan());
        Assert(!a.CanBid(30) && a.CanBid(10),"exact");
        a.Bid(10);
        Assert(a.Done && !a.PlayerWon && a.Count==1970,"auto exit");
    }

    static void Final()
    {
        var f = new FinalAuction(1000,2000,new Plan(2,0,0));
        Assert(f.Responded && f.Price==200 && f.PlayerHp==80 && f.CountHp==85 && f.AfterCountHp==100 && f.AfterPlayerHp==100,"open big");
        f.Bid(50);
        Assert(f.Responded && f.Price-f.LastRaise==250 && f.AfterPlayerHp==80 && f.AfterCountHp==65 && f.CountHp==65 && f.PlayerHp==75,"counter player");
        f.Bid(50);
        Assert(f.AfterCountHp==60,"consume player counter");
        f = new FinalAuction(1000,2000,new Plan());
        f.Bid(200);
        Assert(f.Responded && f.LastRaise==50 && f.AfterPlayerHp==80 && f.PlayerHp==60 && f.AfterCountHp==80 && f.CountHp==80,"counter count");
        f.Bid(50);
        Assert(f.AfterPlayerHp==60 && f.PlayerHp==55 && f.CountHp==75,"consume count counter");
        f.Bid(0); f.Bid(50);
        Assert(f.Done && !f.PlayerWon && !f.Responded && f.AfterCountHp==f.CountHp && f.AfterPlayerHp==f.PlayerHp && f.Count==1600 && f.Player==1000, "retreat");
        f = new FinalAuction(1000,2000,new Plan());
        foreach (int hp in new[]{1,5,6,15,16})
        {
            Set(f,"PlayerHp",hp);
            Assert(f.CanBid(50) && f.CanBid(100)==(hp>5) && f.CanBid(200)==(hp>15),"recoil");
        }
        f = new FinalAuction(1000,250,new Plan(2));
        f.Bid(50); f.Bid(50);
        Assert(!f.Responded && f.Done && f.PlayerWon && f.Player==750 && f.Count==250 && f.CountHp==65 && f.Reason=="伯爵の資金不足","count low");
        f = new FinalAuction(50,50,new Plan());
        Assert(f.Done && !f.PlayerWon && f.Responded && f.Player==50 && f.Count==0 && f.Reason=="主人公の資金不足","player low");
        f = new FinalAuction(50,49,new Plan());
        Assert(!f.Done && !f.Responded && f.CanBid(50) && !f.CanBid(100),"player first");
        f.Bid(50);
        Assert(f.PlayerWon && f.Player==0 && f.Count==49,"player first paid");
        f = new FinalAuction(49,49,new Plan());
        Assert(f.Done && !f.Responded && f.Price==0 && f.Count==49 && f.Player==49,"no bidder");
        f = new FinalAuction(1000,2000,new Plan());
        Set(f,"CountHp",5);
        f.Bid(50);
        Assert(f.Done && !f.Responded && f.PlayerWon && f.CountHp==0 && f.Player==900 && f.Reason=="伯爵の精神力が尽きた","count hp");
        f = new FinalAuction(1000,2000,new Plan());
        Set(f,"PlayerHp",5);
        f.Bid(50);
        Assert(f.Done && f.Responded && !f.PlayerWon && f.PlayerHp==0 && f.Count==1850 && f.Reason=="主人公の精神力が尽きた","player hp");
    }

    static void Main()
    {
        Normal();
        Final();
        Console.WriteLine("Boundary, timing and counter tests passed: "+assertions);
        var bids = new[]{10,30,50,10,30,50,10,20,0};
        var moves = new[]{50,100,200,50,100,200,50,60,0};
        var outcomes=new System.Collections.Generic.HashSet<string>();
        for(int seed=0;seed<10000;seed++)
        {
            var random=new Random(seed);
            var left=new Random(seed+1);
            var right=new Random(seed+1);
            int player=1000,count=2000;
            int total=0;
            for(int i=0;i<5 && count>=10;i++)
            {
                var a=new NormalAuction(i,player,count,left);
                var b=new Baseline.NormalAuction(i,player,count,right);
                for(int j=0;j<100;j++)
                {
                    int x=bids[random.Next(bids.Length)];
                    Assert(a.CanBid(x)==b.CanBid(x),"normal legal");
                    int old=a.Price;
                    bool check=a.CanBid(x) && x!=0;
                    a.Bid(x);b.Bid(x);
                    Assert(a.Price==b.Price && a.Heat==b.Heat && a.Mood==b.Mood && a.Player==b.Player && a.Count==b.Count && a.Done==b.Done && a.PlayerWon==b.PlayerWon && a.LastRaise==b.LastRaise && a.Margin==b.Margin,"normal regression");
                    if(check) Assert(old+x==a.Price-a.LastRaise,"normal step");
                    if(a.Done)break;
                }
                Assert(a.Done,"normal complete");
                total+=a.Price;
                player=a.Player;count=a.Count;
            }
            var f=new FinalAuction(player,count,left);
            var g=new Baseline.FinalAuction(player,count,right);
            for(int j=0;j<100;j++)
            {
                int x=moves[random.Next(moves.Length)];
                Assert(f.CanBid(x)==g.CanBid(x),"final legal");
                int price=f.Price,raise=f.LastRaise,hp=f.PlayerHp,opp=f.CountHp;
                bool check=f.CanBid(x) && x!=0;
                f.Bid(x);g.Bid(x);
                Assert(f.Price==g.Price && f.PlayerHp==g.PlayerHp && f.CountHp==g.CountHp && f.Player==g.Player && f.Count==g.Count && f.Done==g.Done && f.PlayerWon==g.PlayerWon && f.LastRaise==g.LastRaise && f.Reason==g.Reason,"final regression");
                if(check)
                {
                    Assert(f.AfterPlayerHp==hp-(x/10-5) && f.AfterCountHp==Math.Max(0,opp-(x==50&&raise==200?20:x/10)),"step hp");
                    Assert(price+x==f.Price-(f.Responded?f.LastRaise:0),"step price");
                }
                if(f.Done) break;
            }
            Assert(f.Done && f.Count+f.Player+f.Price+total==3000 && f.Count>=0 && f.Player>=0 && left.Next()==right.Next(),"money and RNG");
            outcomes.Add(f.Reason);
        }
        Console.WriteLine("Matched original 10000 runs, assertions "+assertions+"; reasons: "+string.Join(", ",outcomes));
    }
}
