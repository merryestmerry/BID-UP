using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Auction
{
    public sealed partial class AuctionScreen
    {
        private void BuildLogo()
        {
            // 透明PNGをResources/Auction/title_logoに置くと文字版と差し替わる。
            var logo=Resources.Load<Texture2D>("Auction/title_logo");
            AuctionEffects.Glow(_board,new Color(1,.6f,.13f,.36f),0,201,1680,803);
            if (logo)
            {
                float scale=Mathf.Min(1420f/logo.width,575f/logo.height);
                Picture("Logo","title_logo",0,202,logo.width*scale,logo.height*scale);
                return;
            }
            CreateArt("Crest",1,0,206,1270,680);
            var shadow=CreateLabel("LogoShadow",0,190,930,265,198,"BID UP!");
            shadow.fontStyle=FontStyles.Bold;
            shadow.color=new Color32(62,21,7,255);
            shadow.characterSpacing=4;
            var title=CreateLabel("Logo",0,202,930,265,198,"BID UP!");
            title.fontStyle=FontStyles.Bold;
            title.characterSpacing=4;
            title.color=Color.white;
            title.enableVertexGradient=true;
            Color shine=new Color32(255,249,194,255),bronze=new Color32(232,152,39,255);
            title.colorGradient=new VertexGradient(shine,shine,bronze,bronze);
        }

        private void BuildCredits()
        {
            var menu=transform.Find("Menu").gameObject;
            var root=_board;
            _board=CreateBox(transform,"CreditsPanel",0,0,1920,1080);
            var panel=_board.gameObject;
            var veil=CreateArt("Dim",0,0,0,5000,5000);
            veil.color=new Color(0,0,0,.72f);
            veil.raycastTarget=true;
            CreateArt("CreditsFrame",9,0,0,1660,1160);
            CreateLabel("Heading",0,370,1120,90,66,"CREDITS");
            CreateArt("Rule",0,0,302,1290,3).color=GOLD;
            CreateArt("Divider",0,-98,11,2,523).color=GOLD;
            void Line(string id,float x,float y,string value,bool heading=false)
            {
                var label=CreateLabel(id,x,y,x<0?545:744,55,heading?37:32,value);
                if(!heading)label.color=Color.white;
            }
            Line("Author",-390,246,"■ 企画・制作",true);
            Line("Creator",-390,192,"山本");
            Line("Support",-390,116,"■ 制作支援",true);
            Line("Tools",-390,60,"ChatGPT　　Gemini");
            Line("Effects",-390,-15,"■ SE",true);
            Line("Lab",-390,-71,"効果音ラボ 様");
            Line("Pixabay",-390,-118,"木槌音は未収録");
            Line("Engine",-390,-196,"■ 使用エンジン・ライブラリ",true);
            Line("Libraries",-390,-250,"Unity 6　　UniTask");
            Line("Music",300,246,"■ 完成版のBGM（本版は未収録）",true);
            void Song(int i,string song,string author)
            {
                Line("Track"+i,300,181-i*125,"「"+song+"」");
                Line("Artist"+i,300,133-i*125,author+" 様");
            }
            Song(0,"胡散臭いキャラのご登場曲（shady）","ねむいぬ");
            Song(1,"Second Dealing","みんなの創作支援サイトＴスタ");
            Song(2,"Spooky Kooky Dog","zippy");
            Song(3,"コンティニュー？","どらいち");
            panel.SetActive(false);
            Button open=null;
            var close=MakeButton("CloseCredits",4,0,-374,395,96,()=>{
                AuctionAudio.Play("UI");
                panel.SetActive(false);
                menu.SetActive(true);
                open.Select();
            });
            SetCaption(close,"閉じる");
            _board=root;
            open=MakeButton("Credits",6,757,-450,311,89,()=>{
                AuctionAudio.Play("UI");
                menu.SetActive(false);
                panel.SetActive(true);
                close.Select();
            });
            open.transform.SetParent(menu.transform,true);
            SetCaption(open,"CREDITS");
        }

        private void BuildLedger()
        {
            var run=_result;
            Picture("EndingImage",run.Won ? WinStill : LoseStill,0,0,1920,1080);
            if (!run.Won)
                foreach(int id in run.Mistakes) PlacePurchase(id);
            CreateArt("Veil",0,0,0,1920,1080).color=new Color(.035f,.008f,.018f,.41f);
            // 勝利時は左の宝石、敗北時は右の誤落札品を見せる。
            float x=run.Won ? 403 : -403;
            CreateArt("Ledger",9,x,44,1190,1133);
            CreateLabel("Outcome",x,398,906,94,68,run.Won ? "幻の宝石を落札！" : "研究の夢、破れる");
            string reason=run.Final.Reason;
            bool unsold=reason.Contains("流札");
            reason=unsold ? "落札者が現れませんでした" : reason switch
            {
                "主人公が撤退" => "あなたは撤退しました",
                "主人公の精神力が尽きた" => "あなたの精神力が尽きました",
                "主人公の資金不足" => $"あなたの資金が不足しました（あと{Shortage(run):N0}万円）",
                "伯爵の精神力が尽きた" => "伯爵の精神力が尽きました",
                "伯爵の資金不足" => "伯爵の資金が不足しました",
                _ => reason
            };
            CreateLabel("Reason",x,309,918,63,37,reason).color=Color.white;
            void Rule(float y) => CreateArt("Rule",0,x,y,869,2).color=new Color(1,.76f,.35f,.58f);
            void Row(string id,float y,string field,string value)
            {
                CreateLabel(id+"Key",x-205,y,435,60,32,field).alignment=TextAlignmentOptions.MidlineLeft;
                var amount=CreateLabel(id,x+202,y,443,62,36,value);
                amount.alignment=TextAlignmentOptions.MidlineRight;
                amount.color=Color.white;
            }
            Rule(257);
            Row("Buyer",209,"幻の宝石　落札者",unsold ? "なし" : run.Won ? "あなた" : "ゴールドマン伯爵");
            Row("SoldPrice",147,"落札価格",unsold ? "流札" : $"{run.Price:N0}万円");
            Rule(103);
            Row("Cash",54,"あなたの残金",$"{run.Player:N0}万円");
            Row("RivalCash",-7,"ゴールドマン伯爵の残金",$"{run.Count:N0}万円");
            Rule(-49);
            Row("RivalSpent",-95,"伯爵に使わせた金額",$"{run.CountSpent:N0}万円");
            Row("Spent",-155,"自分が無駄遣いした金額",$"{run.PlayerSpent:N0}万円");
            Rule(-197);
            var list=new List<string>();
            foreach(int id in run.Mistakes) list.Add(AuctionText.Names[id]);
            CreateLabel("MistakeCount",x,-240,843,54,32,$"誤落札品　{list.Count}個");
            var names=list.Count==0 ? "なし" : list[0];
            int length=names.Length;
            for(int i=1;i<list.Count;i++)
            {
                bool wrap=length+3+list[i].Length>27;
                names+=(wrap ? "\n" : "　／　")+list[i];
                length=(wrap ? 0 : length+3)+list[i].Length;
            }
            var purchases=CreateLabel("Purchases",x,-308,863,90,29,names);
            purchases.color=Color.white;
            foreach(var button in GetComponentsInChildren<Button>(true))
            {
                bool retry=button.name=="RetryButton";
                if(!retry && button.name!="TitleButton") continue;
                var rect=(RectTransform)button.transform;
                rect.SetParent(_board,false);
                rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
                rect.anchoredPosition=new Vector2(x+(retry ? -238 : 238),-453);
                rect.sizeDelta=new Vector2(398,107);
                button.targetGraphic.rectTransform.sizeDelta=retry ? new Vector2(446,151) : new Vector2(491,190);
                SetCaption(button,retry ? "もう一度" : "タイトルへ");
            }
        }
    }
}
