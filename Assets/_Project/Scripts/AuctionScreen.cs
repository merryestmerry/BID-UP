using System.Collections;
using UnityEngine.EventSystems;
using JamTemplate.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Auction
{
    /// <summary>生成済みテンプレートのCanvasに作品画面を追加する。</summary>
    public sealed partial class AuctionScreen : MonoBehaviour
    {
        private static AuctionRun _result;
        private TMP_FontAsset _font;
        private Transform _board;
        private GameObject _intro;
        private AuctionRun _run;
        private TMP_Text _price, _owner, _funds, _lot, _speech, _name, _info, _message, _speaker, _banner, _tip;
        private RawImage _item, _face, _shade, _bubble, _light, _halo, _stripe;
        private GameObject _hud, _details, _dialog, _meters, _tooltip;
        private readonly RectTransform[] _bars = new RectTransform[4];
        private readonly TMP_Text[] _health = new TMP_Text[2], _hits = new TMP_Text[2];
        private readonly Button[] _actions = new Button[4];
        private Button _proceed, _skip;
        private bool _hovering, _teaching, _forced, _waiting, _choosing, _finished;
        private int _choice, _cash = 1000, _wealth = 2000;
        private float _availableAtSeconds;
        private bool Ready => !_finished && GameManager.Instance && GameManager.Instance.IsPlaying && Time.unscaledTime >= _availableAtSeconds;
        private static readonly int[] _normalBids = {10,30,50,0};
        private static readonly int[] _finalBids = {50,100,200,0};
        private static readonly Color GOLD = new Color32(255,213,133,255);
        private static readonly Color INK = new Color32(54,24,20,255);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            _result = null;
            SceneManager.sceneLoaded -= Attach;
            SceneManager.sceneLoaded += Attach;
        }

        private static void Attach(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Title" && scene.name != "Game" && scene.name != "Result") return;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "Canvas" && root.GetComponent<Canvas>() && !root.GetComponent<AuctionScreen>())
                    root.AddComponent<AuctionScreen>().Build(scene.name);
        }

        private static RectTransform CreateBox(Transform parent, string id, float x, float y, float width, float height)
        {
            var rect = new GameObject(id, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.anchoredPosition = new Vector2(x,y);
            rect.sizeDelta = new Vector2(width,height);
            return rect;
        }

        private RawImage CreateArt(string id, int number, float x, float y, float width, float height)
        {
            var image = CreateBox(_board,id,x,y,width,height).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            if (number == 0) image.color = new Color32(25,12,23,255);
            else image.texture = Resources.Load<Texture2D>($"Auction/ui{number:00}");
            return image;
        }

        private TMP_Text CreateLabel(string id, float x, float y, float width, float height, float size, string value = "")
        {
            var textLabel = CreateBox(_board,id+"Text",x,y,width,height).gameObject.AddComponent<TextMeshProUGUI>();
            textLabel.font = _font;
            textLabel.fontSize = textLabel.fontSizeMax = size;
            textLabel.fontSizeMin = size * .7f;
            textLabel.enableAutoSizing = true;
            textLabel.alignment = TextAlignmentOptions.Center;
            textLabel.color = GOLD;
            textLabel.raycastTarget = false;
            textLabel.text = value;
            return textLabel;
        }

        private Button MakeButton(string id, int style, float x, float y, float width, float height, UnityEngine.Events.UnityAction click)
        {
            var rect = CreateBox(_board,id+"Button",x,y,width,height);
            var hit = rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var art = CreateArt(id+"Frame",style,x,y,width*(style==6 ? 1.235f : 1.12f),height*(style==6 ? 1.78f : 1.41f));
            art.transform.SetParent(rect,false);
            art.rectTransform.anchoredPosition = Vector2.zero;
            var label = CreateLabel("Caption",0,0,width*.87f,height*.78f,id.StartsWith("Bid") ? 42 : 36);
            label.transform.SetParent(rect,false);
            label.color = style < 5 ? INK : Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = art;
            button.navigation = new Navigation {mode=Navigation.Mode.None};
            var colors = button.colors;
            colors.normalColor = new Color(.9f,.9f,.9f);
            colors.disabledColor = new Color(.45f,.45f,.45f,.6f);
            colors.highlightedColor = new Color(1.25f,1.2f,1.07f);
            colors.pressedColor = new Color(.7f,.59f,.46f);
            colors.fadeDuration = .06f;
            button.colors = colors;
            if (!id.StartsWith("Bid") || id=="Bid3") button.onClick.AddListener(() => { if (Ready) AuctionAudio.Play("UI"); });
            button.onClick.AddListener(click);
            return button;
        }

        private static void SetCaption(Button button,string value) => button.GetComponentInChildren<TMP_Text>(true).text = value;

        private void Build(string scene)
        {
            _font = GetComponentInChildren<TMP_Text>(true).font;
            var scaler = GetComponent<CanvasScaler>();
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _board = CreateBox(transform,"Auction",0,0,1920,1080);
            _board.SetAsFirstSibling();
            CreateArt("Backdrop",0,0,0,5000,5000);
            if (scene!="Result" || _result==null) Picture("Hall","01_bg_auction_hall_1920x1080",0,0,1920,1080);
            if (scene=="Title") CreateArt("Veil",0,0,0,1920,1080).color = new Color(.09f,.02f,.04f,.43f);
            foreach (var button in GetComponentsInChildren<Button>(true))
            {
                button.onClick.AddListener(()=>AuctionAudio.Play("UI"));
                if (button.transform.parent.name=="Card") continue;
                var frame = CreateArt("GiltFrame",button.name=="StartButton" || button.name=="RetryButton" ? 4 : 6,0,0,470,147);
                frame.transform.SetParent(button.transform,false);
                frame.transform.SetAsFirstSibling();
                button.image.color = Color.clear;
                button.targetGraphic = frame;
                var caption = button.GetComponentInChildren<TMP_Text>(true);
                caption.color = frame.texture.name=="ui04" ? INK : Color.white;
                caption.fontSize = 38;
            }
            if (scene == "Title")
            {
                _result = null;
                var title = transform.Find("Menu/TitleLabel").GetComponent<TMP_Text>();
                title.text = string.Empty;
                BuildLogo();
                BuildCredits();
                AuctionAudio.Play("TitleBgm");
                return;
            }
            if (scene == "Result")
            {
                if (_result == null) return;
                transform.Find("ResultLabel").gameObject.SetActive(false);
                BuildLedger();
                AuctionAudio.Play(_result.Won ? "WinResultBgm" : "LoseResultBgm");
                return;
            }
            _teaching = _result == null;
            _result = null;
            _run = new AuctionRun(new System.Random());
            BuildGame();
            if (_teaching)
            {
                AuctionAudio.Play("OpeningBgm");
                ShowIntro();
            }
        }

        private void ShowIntro()
        {
            Transform game = _board;
            game.gameObject.SetActive(false);
            _board = CreateBox(transform,"IntroPanel",0,0,1920,1080);
            _board.SetAsFirstSibling();
            _intro = _board.gameObject;
            var still = CreateArt("IntroImage",0,0,0,1920,1080);
            still.color = Color.white;
            still.texture = Resources.Load<Texture2D>("Auction/05_still_01_op_lab");
            var narration = Subtitle();
            narration.text = "百年ものあいだ、光が強まり続けている幻の宝石。\n在野の科学者である俺は、長年その謎を追ってきた。";
            int page=0;
            void CloseIntro()
            {
                if (!Ready) return;
                _intro.SetActive(false);
                game.gameObject.SetActive(true);
                _availableAtSeconds = Time.unscaledTime + .3f;
            }
            var forward = MakeButton("Story",4,265,-481,400,91,() =>
            {
                if (!Ready) return;
                if (++page==3) { CloseIntro(); return; }
                still.texture=Resources.Load<Texture2D>("Auction/"+(page==1 ? "05_still_05_op_catalog" : "05_still_02_op_venue"));
                narration.text=page==1 ? "長年追い求めていた研究対象が、ついに出品された。" :
                    "俺は全財産1,000万円を握りしめ、競売会場へ向かった。\n相手は美術品を数千点も所有し、宇宙開発にも投資する大富豪、ゴールドマン伯爵だ。";
                _availableAtSeconds = Time.unscaledTime + .3f;
            });
            SetCaption(forward,"次へ");
            SetCaption(MakeButton("SkipStory",6,-265,-481,400,91,CloseIntro),"導入をスキップ");
            _board = game;
        }


        private RawImage Picture(string id,string path,float x,float y,float w,float h)
        {
            var image = CreateArt(id,0,x,y,w,h);
            image.color = Color.white;
            image.texture = Resources.Load<Texture2D>("Auction/"+path);
            return image;
        }

        private void Group(string id,out GameObject group,System.Action populate)
        {
            var root = _board;
            _board = CreateBox(root,id,0,0,1920,1080);
            group = _board.gameObject;
            populate();
            group.SetActive(false);
            _board = root;
        }

        private void Update()
        {
            if (!_tooltip) return;
            bool show = _hovering && _choosing && Ready;
            if (show==_tooltip.activeSelf) return;
            _tooltip.SetActive(show);
            // ヒット領域は固定し、展示品のみ説明欄の上へ収める。
            bool stone=_run.Item==4;
            _item.rectTransform.localScale = show ? Vector3.one*(stone ? .4f : .75f) : Vector3.one;
            _item.rectTransform.anchoredPosition += Vector2.up*(stone ? 185 : 87)*(show ? 1 : -1);
        }

        private GameObject _balance, _rules;
        private TMP_Text _ruleTitle, _ruleBody;
        private RawImage _counterLight;
        private readonly GameObject[] _masks=new GameObject[4];

        private void BuildGame()
        {
            _shade = CreateArt("Dusk",0,0,0,1920,1080);
            _shade.color = Color.clear;
            _light = AuctionEffects.Glow(_board,new Color(.23f,.75f,1,.88f),-505,85,980,1050);
            _light.gameObject.SetActive(false);
            _item = CreateArt("Item",0,-505,0,500,500);
            _item.color = Color.white;
            _item.gameObject.SetActive(false);
            _face = Picture("Face",Faces[0],553,-125,1288,966);
            Group("Header",out _hud,() =>
            {
                CreateArt("Badge",7,-824,413,233,233);
                _lot = CreateLabel("Lot",-824,413,150,82,43);
                CreateArt("PriceFrame",1,0,398,610,321);
                CreateLabel("Heading",0,463,320,43,30,"現在価格");
                _price = CreateLabel("Price",0,406,436,78,65);
                _price.color = new Color32(255,239,198,255);
                _owner = CreateLabel("Owner",0,357,422,39,25);
            });
            Group("Balance",out _balance,() =>
            {
                CreateArt("Wallet",9,0,0,515,240);
                _funds = CreateLabel("Funds",0,0,407,157,32);
                _funds.color = Color.white;
            });

            Price(0);
            Wallet(_cash,_wealth);
            _lot.text="1 / 6";

            Group("Details",out _details,() =>
            {
                CreateArt("Plaque",9,-502,-248,640,182);
                _name = CreateLabel("Product",-502,-224,521,55,37);
                _info = CreateLabel("Category",-502,-278,512,48,27);
                _info.color = Color.white;
            });
            Group("SpeechPanel",out var speechGroup,() =>
            {
                _bubble = CreateArt("Bubble",2,40,118,696,522);
                CreateLabel("Count",40,231,246,42,25,"ゴールドマン伯爵");
                _speech = CreateLabel("Speech",18,93,459,148,34);
                _speech.color = INK;
                _speech.textWrappingMode = TextWrappingModes.NoWrap;
            });
            Group("Meters",out _meters,() =>
            {
                for (int i=0;i<2;i++)
                {
                    float x = i==0 ? 96 : 671;
                    CreateArt("MeterShade",0,x,-241,548,164).color = new Color(.08f,.02f,.04f,.85f);
                    _health[i] = CreateLabel("Spirit"+i,x,-202,483,50,32);
                    for (int k=0;k<3;k++)
                    {
                        var fill = CreateArt("Fill",0,x,-267,450,39);
                        fill.color = k==0 ? INK : k==1 ? Color.white : i==0 ? new Color32(39,168,207,255) : new Color32(201,45,70,255);
                        fill.rectTransform.pivot = new Vector2(0,.5f);
                        fill.rectTransform.anchoredPosition = new Vector2(x-225,-267);
                        if (k!=0) _bars[i*2+k-1] = fill.rectTransform;
                    }
                    CreateArt("Meter",8,x,-267,524,132);
                    _hits[i] = CreateLabel("Damage"+i,x,-125,410,78,48);
                    _hits[i].fontStyle = FontStyles.Bold;
                }
            });
            Group("Tooltip",out _tooltip,() =>
            {
                CreateArt("TipCard",9,-521,-78,602,182);
                _tip = CreateLabel("Description",-521,-78,489,125,27);
                _tip.color = Color.white;
            });
            var hitArea=CreateArt("Inspect",0,-505,100,455,460);
            hitArea.color=Color.clear;
            hitArea.raycastTarget=true;
            var hover = hitArea.gameObject.AddComponent<EventTrigger>();
            void OnHover(EventTriggerType type,bool visible)
            {
                var entry = new EventTrigger.Entry {eventID=type};
                entry.callback.AddListener(_ => _hovering=visible);
                hover.triggers.Add(entry);
            }
            OnHover(EventTriggerType.PointerEnter,true);
            OnHover(EventTriggerType.PointerExit,false);
            CreateArt("Console",10,0,-419,1936,265);
            _halo = AuctionEffects.Glow(_board,new Color(1,.76f,.1f,1),-727,-440,600,288);
            _halo.gameObject.SetActive(false);
            for(int i=0;i<4;i++)
            {
                int index=i;
                _actions[i] = MakeButton("Bid"+i,3+i,i==3 ? 706 : -727+402*i,-440,346,151,()=>Choose(index));
                var button=_actions[i];
                var colors=button.colors;
                colors.disabledColor=colors.normalColor;
                button.colors=colors;
                var frame=(RawImage)button.targetGraphic;
                var mask=CreateBox(button.transform,"Disabled",0,0,frame.rectTransform.sizeDelta.x,frame.rectTransform.sizeDelta.y)
                    .gameObject.AddComponent<RawImage>();
                mask.texture=frame.texture;
                mask.color=new Color(0,0,0,.60f);
                mask.raycastTarget=false;
                _masks[i]=mask.gameObject;
                _actions[i].gameObject.SetActive(false);
            }
            Group("RulePanel",out _rules,() =>
            {
                CreateArt("Shade",0,0,0,1920,1080).color=new Color(.035f,.012f,.025f,.55f);
                CreateArt("RuleFrame",9,-40,8,1060,546);
                _ruleTitle=CreateLabel("RuleTitle",-40,131,810,82,52);
                _ruleBody=CreateLabel("RuleBody",-40,-50,843,234,36);
                _ruleBody.color=Color.white;
                _ruleBody.lineSpacing=16;
            });
            Group("Dialogue",out _dialog,() =>
            {
                _speaker = CreateLabel("Speaker",-707,-435,303,96,35);
                _message = CreateLabel("Message",-12,-435,1068,144,34);
                _message.color = Color.white;
                _message.alignment = TextAlignmentOptions.MidlineLeft;
                _proceed = MakeButton("Continue",4,716,-440,285,107,()=> { if (Ready) _waiting=false; });
            });
            _skip = MakeButton("Skip",6,-459,473,371,88,Skip);
            SetCaption(_skip,"説明をスキップ");
            _skip.gameObject.SetActive(false);
            _stripe = CreateArt("Band",0,0,20,1920,236);
            _stripe.color = new Color(.12f,.025f,.045f,.91f);
            _counterLight=AuctionEffects.Glow(_board,Color.white,0,-39,1910,363);
            _counterLight.gameObject.SetActive(false);
            _banner = CreateLabel("Banner",0,20,1770,218,88);
            Banner("");
            if (!_teaching) RestoreHeader();
        }
    }
}
