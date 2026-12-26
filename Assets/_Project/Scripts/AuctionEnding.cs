using JamTemplate.Core;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Auction
{
    public sealed partial class AuctionScreen
    {
        private const string WinStill="05_still_03_ed_win";
        private const string LoseStill="05_still_04_ed_lose";
        private bool _skipEnding;
        private bool _advanceEnding;

        private TMP_Text Subtitle()
        {
            CreateArt("NarrationPanel",0,0,-432,1920,216).color=new Color(.062f,.018f,.025f,.91f);
            CreateArt("GoldRule",0,0,-324,1920,3).color=GOLD;
            var label=CreateLabel("Narration",0,-380,1690,99,38);
            label.color=new Color32(255,240,204,255);
            return label;
        }

        // 資金不足を起こした側は落札していないため、決着後の残高で不足額を求められる。
        private static int Shortage(AuctionRun run) =>
            Mathf.Max(0,run.Price+50-(run.Won ? run.Count : run.Player));

        private IEnumerator Decision()
        {
            _choosing=false;
            foreach(var button in _actions) button.gameObject.SetActive(false);
            Speak("");
            string reason=_run.Final.Reason;
            if (reason.Contains("流札"))
            {
                yield return Say("競売人","本商品は流札となります。");
                yield break;
            }
            switch(reason)
            {
                case "伯爵の精神力が尽きた":
                    Face(4);
                    yield return CountLine("も、もういい……。\n好きにしたまえ……。");
                    break;
                case "伯爵の資金不足":
                    Face(3);
                    yield return CountLine("馬鹿な……！\nこの私が、金を\n使い果たしただと……！？");
                    break;
                case "主人公の精神力が尽きた":
                    yield return Say("俺","（もう……これ以上は……。）");
                    Face(0);
                    yield return CountLine("ふん。なかなか\n楽しませてもらったよ。");
                    break;
                case "主人公の資金不足":
                    yield return Say("俺",$"（あと……{Shortage(_run):N0}万円あれば……！）");
                    Face(0);
                    yield return CountLine("残念だったな。\nこれが財力の差というものだ。");
                    break;
                case "主人公が撤退":
                    yield return Say("俺","（……降りるしかない。）");
                    Face(0);
                    yield return CountLine("賢明な判断だ。");
                    break;
            }
            Speak("");
            yield return Say("競売人",_run.Won ? $"それでは、{_run.Price:N0}万円で落札です！" :
                $"ゴールドマン伯爵、{_run.Price:N0}万円で落札です！");
            AuctionAudio.Play("Hammer");
            yield return new WaitForSeconds(.13f);
            AuctionAudio.Play("Sold");
            if (!_run.Won)
            {
                Banner($"ゴールドマン伯爵　落札！\n<size=53%>幻の宝石　　{_run.Price:N0}万円</size>");
                yield return Settle();
                yield return new WaitForSeconds(.68f);
                Banner("");
                yield break;
            }
            _hud.SetActive(false);
            _details.SetActive(false);
            _meters.SetActive(false);
            _item.gameObject.SetActive(false);
            _light.gameObject.SetActive(false);
            RawImage gem=null;
            Group("Victory",out var party,()=>{
                CreateArt("Night",0,0,98,1920,884).color=new Color(.01f,.025f,.11f,.82f);
                AuctionEffects.Glow(_board,new Color(.05f,.53f,1,.94f),0,90,1490,1140);
                AuctionEffects.Glow(_board,new Color(.52f,.95f,1,.9f),0,106,760,735);
                gem=Picture("Gem",Products[5],0,75,592,592);
                CreateLabel("Congratulations",0,419,1000,130,79,"幻の宝石を落札！");
                CreateLabel("WinningPrice",0,-253,1100,108,60,$"おめでとうございます！　{_run.Price:N0}万円");
                AuctionEffects.Confetti(this, _board,true);
            });
            party.SetActive(true);
            _balance.transform.SetAsLastSibling();
            AuctionAudio.Play("Fanfare");
            yield return Animate(.43f,t=>gem.transform.localScale=Vector3.one*(1-.58f*(1-t)*(1-t)+.10f*Mathf.Sin(t*Mathf.PI)));
            yield return Settle();
            yield return Say("俺","（ついに……手に入れた……！）");
        }

        // 基準画面左上からの接地点・表示サイズ・傾き。透過余白を商品別に補正する。
        private static readonly Vector4[] Placements={
            new Vector4(1144,366,309,-5),
            new Vector4(1652,839,459,-2),
            new Vector4(1330,448,198,0),
            new Vector4(1566,447,341,5),
            new Vector4(1193,495,84,-7)
        };

        private RectTransform PlacePurchase(int id)
        {
            var p=Placements[id];
            float x=p.x-960,y=540-p.y;
            var holder=CreateBox(_board,"Purchase"+id,x,y,1,1);
            var root=_board;
            _board=holder;
            AuctionEffects.Glow(holder,new Color(0,0,0,.85f),0,0,p.z*1.15f,p.z*.23f);
            var art=Picture("Object"+id,Products[id],0,p.z*(Bases[id]/1024f-.5f),p.z,p.z);
            art.rectTransform.localRotation=Quaternion.Euler(0,0,p.w);
            art.color=new Color(.89f,.82f,.74f,1);
            _board=root;
            return holder;
        }

        private IEnumerator WaitForPage(TMP_Text caption,string text)
        {
            if (_skipEnding) yield break;
            caption.text=text;
            _advanceEnding=false;
            _availableAtSeconds=Time.unscaledTime+.22f;
            while ((!_advanceEnding && !_skipEnding) || !GameManager.Instance.IsPlaying) yield return null;
        }

        private IEnumerator Ending()
        {
            AuctionAudio.Play(_run.Won ? "WinEndingBgm" : "LoseEndingBgm");
            var black=CreateArt("Fade",0,0,0,1920,1080);
            yield return Animate(.36f,t=>black.color=new Color(0,0,0,t));
            var game=_board;
            _board=CreateBox(transform,"Ending",0,0,1920,1080);
            _board.SetAsFirstSibling();
            game.gameObject.SetActive(false);
            Picture("EndingImage",_run.Won ? WinStill : LoseStill,0,0,1920,1080);
            var caption=Subtitle();
            var next=MakeButton("EndNext",4,265,-481,400,91,()=>{
                if(Ready) _advanceEnding=true;
            });
            SetCaption(next,"次へ");
            var skip=MakeButton("EndSkip",6,-265,-481,400,91,()=>{
                if(Ready) _skipEnding=true;
            });
            SetCaption(skip,"スキップ");
            var reveal=CreateArt("Reveal",0,0,0,1920,1080);
            _availableAtSeconds=Time.unscaledTime+.26f;
            yield return Animate(.26f,t=>reveal.color=new Color(0,0,0,1-t));
            if (_run.Won)
            {
                yield return WaitForPage(caption,"念願の研究対象を手に入れた。");
                yield return WaitForPage(caption,"これで、ようやく研究を進められる。");
                yield return WaitForPage(caption,"……しばらくは、もやし生活だな。");
            }
            else
            {
                yield return WaitForPage(caption,"幻の宝石は、手に入らなかった。");
                if (_run.Mistakes.Count==0)
                    yield return WaitForPage(caption,"……また、研究の日々に戻るとしよう。");
                else if (!_skipEnding)
                {
                    yield return WaitForPage(caption,"そして、俺の研究室には……");
                    next.gameObject.SetActive(false);
                    foreach(int id in _run.Mistakes)
                    {
                        if (_skipEnding) break;
                        var item=PlacePurchase(id);
                        for(float t=0;t<1 && !_skipEnding;t+=Time.deltaTime/.29f)
                        {
                            item.localScale=Vector3.one*(1-(1-t)*(1-t)*(1-2.9f*t));
                            yield return null;
                        }
                        item.localScale=Vector3.one;
                    }
                    for(float t=0;t<.48f && !_skipEnding;t+=Time.deltaTime) yield return null;
                    next.gameObject.SetActive(true);
                    yield return WaitForPage(caption,"……余計なことをした。");
                }
            }
            next.interactable=skip.interactable=false;
            while (!GameManager.Instance.IsPlaying) yield return null;
        }
    }
}

