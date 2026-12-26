using System.Collections;
using JamTemplate.Core;
using UnityEngine;

namespace Auction
{
    public sealed partial class AuctionScreen
    {
        private static readonly string[] Faces = {
            "02_count_01_calm","02_count_02_competitive","02_count_03_furious",
            "02_count_04_flustered","02_count_05_defeated"
        };
        private static readonly string[] Products = {
            "03_item_01_painting_tomorrow","03_item_02_golden_toilet","03_item_03_meteorite",
            "03_item_04_self_portrait","03_item_05_ordinary_stone","03_item_06_phantom_gem"
        };
        private static readonly float[] Thinking = { .2f,.3f,.5f,.8f };
        private static readonly int[] Sizes = { 506,530,578,517,501,535 };
        private static readonly int[] Bases = { 968,968,912,984,984,968 };
        private void Face(int index) => _face.texture = Resources.Load<Texture2D>("Auction/"+Faces[index]);

        private void Speak(string line)
        {
            // 句読点に近い位置で二行に分け、短い文末の孤立を防ぐ。
            if (line.Length>13 && !line.Contains("\n"))
            {
                int mid=line.Length/2, split=mid;
                int score=int.MaxValue;
                for(int i=3;i<line.Length-2;i++)
                {
                    if ("、。！？……」".Contains(line[i].ToString())) continue;
                    int rank=System.Math.Abs(i-mid)+("。！？」".Contains(line[i-1].ToString()) ? 0 :
                        "、……".Contains(line[i-1].ToString()) ? 3 : 12);
                    if (rank<score) { score=rank; split=i; }
                }
                line=line.Substring(0,split)+"\n"+line.Substring(split).TrimStart();
            }
            _speech.text = line;
            _bubble.transform.parent.gameObject.SetActive(line.Length>0);
        }

        private void Banner(string line)
        {
            _stripe.gameObject.SetActive(line.Length>0);
            _banner.text = line;
        }

        private void Wallet(int player,int count)
        {
            _funds.text = $"あなた　{player:N0}万円\n伯　爵　{count:N0}万円\n<size=80%>資金差 {player-count:+#,0;-#,0;0}万円</size>";
        }

        private void Price(int amount,bool player=false)
        {
            _price.text = $"{amount:N0}万円";
            _owner.text = amount==0 ? "入札前" : "最高入札者　"+(player ? "あなた" : "ゴールドマン伯爵");
        }

        // ポーズ中は時間を進めず、完了値を必ず描画する。
        private static IEnumerator Animate(float seconds,System.Action<float> frame)
        {
            for (float t=0;t<seconds;t+=Time.deltaTime)
            {
                frame(t/seconds);
                yield return null;
            }
            frame(1);
        }

        private IEnumerator Pulse(float seconds,float amount) => Animate(seconds,
            t=>_price.transform.localScale=Vector3.one*(1+amount*Mathf.Sin(t*Mathf.PI)));

        private static readonly string[] RuleNames={
            "オークションの目的","入札のしかた","伯爵の反応","降りるタイミング","宝石を落札せよ","カウンター"
        };

        private void RestoreHeader()
        {
            _balance.transform.localPosition=new Vector3(697,428,0);
            _balance.transform.localScale=Vector3.one;
            _balance.SetActive(true);
            _hud.SetActive(true);
            _bubble.transform.parent.localPosition=Vector3.zero;
        }

        private IEnumerator Explain(int index)
        {
            _ruleTitle.text=RuleNames[index];
            _ruleBody.text=AuctionText.TutorialTips[index];
            _rules.SetActive(true);
            yield return Say("","","次へ");
            _rules.SetActive(false);
        }

        private IEnumerator Arrival()
        {
            _skip.gameObject.SetActive(true);
            _availableAtSeconds=Time.unscaledTime;
            yield return new WaitForSeconds(.35f);
            if (_teaching)
            {
                _balance.transform.localPosition=new Vector3(0,-57,0);
                _balance.transform.localScale=Vector3.one*1.68f;
                _balance.SetActive(true);
                _bubble.transform.parent.localPosition=new Vector3(135,165,0);
                yield return CountLine("今晩は2,000万ぐらいしか\nポケットマネーがないな。");
                Speak("");
            }
            if (_teaching) yield return Say("俺","（くそ、金持ちめ……）");
            if (_teaching) yield return Say("俺","（"+AuctionText.TutorialThoughts[0]+"）");
            for(float t=0;_teaching && t<1;t+=Time.deltaTime/.58f)
            {
                float ease=Mathf.SmoothStep(0,1,t);
                _balance.transform.localPosition=Vector3.Lerp(new Vector3(0,-57),new Vector3(697,428),ease);
                _balance.transform.localScale=Vector3.one*Mathf.Lerp(1.68f,1,ease);
                yield return null;
            }
            RestoreHeader();
            if (_teaching)
            {
                _hud.SetActive(false);
                yield return Explain(0);
            }
            RestoreHeader();
            _skip.gameObject.SetActive(false);
        }

        private void Skip()
        {
            if (!Ready || !_teaching) return;
            _teaching=false;
            RestoreHeader();
            _rules.SetActive(false);
            _waiting=false;
            _forced=false;
            _skip.gameObject.SetActive(false);
            _availableAtSeconds=Time.unscaledTime+.2f;
            if (_choosing) Buttons();
        }

        private IEnumerator Say(string who,string line,string next="次へ")
        {
            _speaker.text=who;
            _message.text=line;
            SetCaption(_proceed,next);
            _dialog.SetActive(true);
            _waiting=true;
            _availableAtSeconds=Time.unscaledTime+.18f;
            while (_waiting || !GameManager.Instance.IsPlaying) yield return null;
            _dialog.SetActive(false);
        }

        private IEnumerator CountLine(string line)
        {
            Speak(line);
            yield return Say("","","次へ");
        }

        private IEnumerator Lesson(int index)
        {
            if (!_teaching) yield break;
            _skip.gameObject.SetActive(true);
            if (index!=4) yield return Say("俺","（"+AuctionText.TutorialThoughts[index]+"）");
            if (_teaching) yield return Explain(index);
            _skip.gameObject.SetActive(false);
        }

        private void Choose(int index)
        {
            if (!Ready || !_choosing || !_actions[index].interactable) return;
            _choice=(_run.Final==null ? _normalBids : _finalBids)[index];
            _choosing=false;

            _halo.gameObject.SetActive(false);
            _skip.gameObject.SetActive(false);
            for(int i=0;i<_actions.Length;i++) SetEnabled(i,false);
        }

        private void SetEnabled(int index,bool enabled)
        {
            _actions[index].interactable=enabled;
            _masks[index].transform.SetAsLastSibling();
            _masks[index].SetActive(!enabled);
        }

        private readonly TMPro.TMP_Text[] _costs=new TMPro.TMP_Text[3];

        private void Buttons()
        {
            bool jewel=_run.Final!=null;
            bool counter=jewel && _run.Raise==200;
            _halo.gameObject.SetActive(counter || _forced);
            _skip.gameObject.SetActive(_forced);
            for (int i=0;i<4;i++)
            {
                var button=_actions[i];
                button.gameObject.SetActive(true);
                int value=(jewel ? _finalBids : _normalBids)[i];
                bool legal=(!_forced || i==0) && _run.CanBid(value);
                string caption=i==3 ? (jewel ? "降りる（敗北）" : "降りる") : $"＋{value}万";
                if (jewel && i<3)
                {
                    string type=i==0 ? (counter ? "カウンター" : "小") : i==1 ? "中" : "大";
                    int attack=counter && i==0 ? 20 : value/10;
                    var title=button.GetComponentInChildren<TMPro.TMP_Text>(true);
                    title.rectTransform.anchoredPosition=new Vector2(0,18);
                    title.rectTransform.sizeDelta=new Vector2(265,47);
                    title.fontSizeMax=counter && i==0 ? 29 : 37;
                    caption=type+" "+caption;
                    if (!_costs[i])
                    {
                        _costs[i]=CreateLabel("Cost"+i,0,-19,244,38,27);
                        _costs[i].transform.SetParent(button.transform,false);
                    }
                    _costs[i].text=$"攻撃 {attack}　反動 {value/10-5}";
                    _costs[i].color=title.color;

                }
                SetCaption(button,caption);
                SetEnabled(i,legal);
                button.transform.localScale=i==0 && (counter || _forced) ? Vector3.one*1.07f : Vector3.one;
            }
        }

        private IEnumerator Start()
        {
            if (_run==null) yield break;
            while (!Ready || (_intro && _intro.activeSelf)) yield return null;
            AuctionAudio.Play("NormalBgm");
            Wallet(_cash,_wealth);
            for (;;)
            {
                int i=_run.Item;
                Face(0);
                Price(0);
                _lot.text=$"{i+1} / 6";
                _name.text=AuctionText.Names[i];
                _tip.text=AuctionText.Descriptions[i];
                bool stone=i==4;
                var card=(RectTransform)_tooltip.transform.Find("TipCard");
                card.sizeDelta=stone ? new Vector2(688,378) : new Vector2(602,182);
                card.anchoredPosition=_tip.rectTransform.anchoredPosition=stone ? new Vector2(-580,12) : new Vector2(-521,-78);
                _tip.rectTransform.sizeDelta=stone ? new Vector2(513,282) : new Vector2(489,125);
                _tip.fontSizeMax=stone ? 25.5f : 27f;
                _tip.alignment=stone ? TMPro.TextAlignmentOptions.MidlineLeft : TMPro.TextAlignmentOptions.Center;
                _info.text=AuctionText.Categories[i]+(i==5 ? "" : $"　／　参考価格 {_run.Normal.ReferencePrice}万円");
                if (i==5) yield return Finale();
                else yield return Opening(i);

                while (!_run.Done)
                {
                    _forced=i==0 && _teaching && _run.Price==10;
                    _choosing=true;
                    Buttons();
                    _availableAtSeconds=Time.unscaledTime+.18f;
                    while (_choosing || !GameManager.Instance.IsPlaying) yield return null;
                    int old=_run.Price, previous=_run.Raise;
                    Speak("");
                    // ここだけで入札を確定。以降は一手ごとの結果を順に再生する。
                    _run.Bid(_choice);
                    if (_choice!=0)
                    {
                        if (i==5)
                        {
                            var f=_run.Final;
                            yield return Strike(true,_choice,previous,old+_choice,f.AfterPlayerHp,f.AfterCountHp);
                            if (f.Responded) yield return Strike(false,f.LastRaise,_choice,f.Price,f.PlayerHp,f.CountHp);
                        }
                        else yield return Exchange(old+_choice);
                    }
                    foreach (var button in _actions) button.gameObject.SetActive(false);
                    if (_forced)
                    {
                        _forced=false;
                        yield return Lesson(2);
                        yield return Lesson(3);
                    }
                }
                if (i==5) break;
                yield return Sale(i);
                _hovering=false;
                Speak("");
                _details.SetActive(false);
                _item.gameObject.SetActive(false);
                _run.Next();
            }
            yield return Decision();
            yield return Ending();
            if (_finished) yield break;
            _finished=true;
            _result=_run;
            GameManager.Instance.Finish(_run.Won);
        }

        private IEnumerator DisplayItem(int i)
        {
            _item.texture=Resources.Load<Texture2D>("Auction/"+Products[i]);
            _item.rectTransform.sizeDelta=Vector2.one*Sizes[i];
            _item.gameObject.SetActive(true);
            float y=-136+Sizes[i]*(Bases[i]/1024f-.5f);
            yield return Animate(.39f,t=>{
                _item.color=new Color(1,1,1,t);
                _item.rectTransform.anchoredPosition=new Vector2(-505,y+65*(1-t)*(1-t));
            });
            _details.SetActive(true);
        }

        private IEnumerator Opening(int i)
        {
            if (i==0 && _teaching) yield return Arrival();
            yield return DisplayItem(i);
            if (i==4)
            {
                foreach (var page in AuctionText.StonePages) yield return Say("競売人",page);
            }
            else yield return Say("競売人",AuctionText.Descriptions[i]);
            yield return Say("俺",AuctionText.Thoughts[i]);
            yield return CountLine(AuctionText.Openings[i]);
            AuctionAudio.Play("CountBid");
            Price(_run.Price);
            yield return Pulse(.2f,.13f);
            if (i==0) yield return Lesson(1);
        }

        private IEnumerator Exchange(int offer)
        {
            var normal=_run.Normal;
            AuctionAudio.Play("PlayerBid");
            Price(offer,true);
            yield return Pulse(.15f,.1f);
            Face(normal.Mood);
            yield return new WaitForSeconds(.2f);
            if (normal.ThinkingBand>=0) yield return new WaitForSeconds(Thinking[normal.ThinkingBand]);
            if (normal.PlayerWon) yield break;
            Speak(AuctionText.Line(normal.Margin,normal.Mood));
            yield return new WaitForSeconds(.12f);
            AuctionAudio.Play("CountBid");
            Price(normal.Price);
            yield return Pulse(.2f,.14f);
            if (normal.Done) yield return new WaitForSeconds(.65f);
        }

        private IEnumerator Settle()
        {
            yield return Animate(.63f,t=>Wallet(Mathf.RoundToInt(Mathf.Lerp(_cash,_run.Player,t)),
                Mathf.RoundToInt(Mathf.Lerp(_wealth,_run.Count,t))));
            _cash=_run.Player;
            _wealth=_run.Count;
        }

        private IEnumerator Sale(int i)
        {
            var reaction=AuctionText.Settlement(_run.Won,_run.Normal.Mood);
            Face(reaction.face);
            Speak(reaction.line);
            yield return new WaitForSeconds(.93f);
            if (_run.Won)
            {
                Speak("");
                yield return new WaitForSeconds(.37f);
            }
            AuctionAudio.Play("Hammer");
            yield return new WaitForSeconds(.12f);
            AuctionAudio.Play("Sold");
            if (!_run.Won)
            {
                yield return SettleWithReceipt(i);
                yield break;
            }
            _details.SetActive(false);
            _item.gameObject.SetActive(false);
            _hud.SetActive(false);
            _balance.SetActive(false);
            Group("Celebration",out var party,()=>{
                CreateArt("Amber",0,0,0,1920,1080).color=new Color(.38f,.16f,.01f,.48f);
                AuctionEffects.Glow(_board,new Color(1,.76f,.2f,1),0,0,1570,1320);
                Picture("Prize",Products[i],0,31,550,550);
                CreateArt("Ribbon",0,0,-321,1920,144).color=new Color(.25f,.04f,.03f,.94f);
                CreateLabel("Receipt",0,-320,1750,114,57,$"{AuctionText.Names[i]}　　あなた　{_run.Price:N0}万円で落札！");
            });
            party.SetActive(true);
            _stripe.transform.SetAsLastSibling();
            _counterLight.transform.SetAsLastSibling();
            _banner.transform.SetAsLastSibling();
            _stripe.rectTransform.anchoredPosition=_banner.rectTransform.anchoredPosition=new Vector2(0,374);
            _stripe.rectTransform.sizeDelta=new Vector2(1920,145);
            Banner("祝！ 落札おめでとうございます！");
            AuctionAudio.Play("Fanfare");
            AuctionEffects.Confetti(this, party.transform);
            yield return new WaitForSeconds(1.65f);
            Banner("");
            _stripe.rectTransform.anchoredPosition=_banner.rectTransform.anchoredPosition=new Vector2(0,20);
            _stripe.rectTransform.sizeDelta=new Vector2(1920,236);
            RestoreHeader();
            yield return Settle();
            Destroy(party);
            _item.gameObject.SetActive(true);
            _details.SetActive(true);
            yield return Say("俺",AuctionText.Regrets[i]);
            yield return Say("俺","（……余計なことをした。）","次へ");
        }

        private IEnumerator SettleWithReceipt(int i)
        {
            _speaker.text="落札確定";
            _message.text=$"{AuctionText.Names[i]}\nゴールドマン伯爵　{_run.Price:N0}万円で落札！";
            _dialog.SetActive(true);
            _proceed.gameObject.SetActive(false);
            yield return Settle();
            _proceed.gameObject.SetActive(true);
            yield return Say(_speaker.text,_message.text,"次へ");
        }

        private IEnumerator Finale()
        {
            AuctionAudio.Play("FadeOut");
            yield return Animate(.7f,t=>_shade.color=new Color(.018f,.02f,.12f,.76f*t));
            yield return Say("競売人","今宵最後の出品は、幻の宝石。"+AuctionText.Descriptions[5]);
            _light.gameObject.SetActive(true);
            yield return DisplayItem(5);
            yield return Say("俺","（ようやく来たか……。）");
            yield return Say("俺","（こいつだけは、絶対に譲れない。）");
            yield return CountLine("ほう……！ これが例の宝石か！");
            yield return CountLine("いくらかかろうと、私のものにしてみせよう！");
            Speak("");
            _meters.SetActive(true);
            Spirit(100,100,1);
            yield return Animate(.3f,t=>_meters.transform.localScale=Vector3.one*t);
            AuctionAudio.Play("FinalBgm");
            AuctionAudio.Play("Finale");
            Banner("最終競売");
            yield return new WaitForSeconds(1.12f);
            Banner("");
            yield return Lesson(4);
            yield return Lesson(5);
            var f=_run.Final;
            if (f.Responded) yield return Strike(false,f.LastRaise,0,f.Price,f.PlayerHp,f.CountHp);
        }

        private int _hp=100,_rival=100;

        private void Spirit(int player,int count,float t)
        {
            for (int i=0;i<2;i++)
            {
                int hp=i==0 ? player : count;
                _health[i].text=(i==0 ? "あなた" : "伯爵")+"　精神力　"+hp+" / 100";
                _bars[i*2].sizeDelta=new Vector2(4.5f*Mathf.Lerp(i==0 ? _hp : _rival,hp,t),39);
                _bars[i*2+1].sizeDelta=new Vector2(4.5f*hp,39);
            }
        }

        private IEnumerator Strike(bool player,int amount,int prior,int price,int hp,int rival)
        {
            bool counter=amount==50 && prior==200;
            int strength=counter || amount==200 ? 3 : amount==100 ? 2 : 1;
            if (counter)
            {
                yield return new WaitForSeconds(.12f);
                _stripe.color=player ? new Color32(4,28,77,235) : new Color32(82,5,20,235);
                _counterLight.color=player ? new Color32(0,152,255,175) : new Color32(255,30,48,175);
                _stripe.rectTransform.anchoredPosition=_banner.rectTransform.anchoredPosition=new Vector2(0,-39);
                _counterLight.gameObject.SetActive(true);
                _banner.color=Color.white;
                Banner("COUNTER！\n<size=52%>"+(player ? "あなたが伯爵に反撃！" : "伯爵があなたに反撃！")+"</size>");
                AuctionAudio.Play("Counter");
                yield return new WaitForSeconds(.46f);
                Banner("");
                _counterLight.gameObject.SetActive(false);
                _stripe.rectTransform.anchoredPosition=_banner.rectTransform.anchoredPosition=new Vector2(0,20);
                _stripe.color=new Color(.12f,.025f,.045f,.91f);
                _banner.color=GOLD;
            }
            else AuctionAudio.Play(strength==1 ? "Small" : strength==2 ? "Medium" : "Large");
            Price(price,player);
            int face=rival>75 ? 0 : rival>50 ? 1 : rival>25 ? 2 : rival>0 ? 3 : 4;
            Face(counter && player ? 3 : face);
            AuctionAudio.Play("Damage");
            for(int i=0;i<2;i++)
            {
                bool recoil=(i==0)==player;
                int loss=i==0 ? _hp-hp : _rival-rival;
                _hits[i].text=loss==0 ? "" : (recoil ? "反動 " : "被ダメージ ")+"-"+loss;
                _hits[i].color=recoil ? GOLD : new Color32(255,123,108,255);
            }
            var root=(RectTransform)_board;
            yield return Animate(.66f,t=>{
                Spirit(hp,rival,Mathf.InverseLerp(.33f,.86f,t));
                float pop=Mathf.Sin(Mathf.PI*Mathf.Min(1,t*2.6f));
                _price.transform.localScale=Vector3.one*(1+pop*strength*.077f);
                _hits[player ? 1 : 0].transform.localScale=Vector3.one*(1+pop*strength*.089f);
                float shake=(strength==3 ? 12 : strength==2 ? 4 : 0)*Mathf.Max(0,1-t*3);
                root.anchoredPosition=new Vector2(Mathf.Sin(t*92),Mathf.Cos(t*113))*shake;
            });
            _hp=hp;
            _rival=rival;
            Face(face);
            yield return new WaitForSeconds(.29f);
            foreach (var hit in _hits) hit.text="";
        }
    }
}
