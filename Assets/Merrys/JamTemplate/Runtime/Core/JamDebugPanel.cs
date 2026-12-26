#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JamTemplate.Core
{
    /// <summary>開発時にF1で表示する操作パネル。開閉だけでは進行を変えない。</summary>
    /// <remarks>接続: 作品固有のボタンはOnEnableで登録し、OnDisableで同じデリゲートを解除する。</remarks>
    [DefaultExecutionOrder(-600)]
    public sealed class JamDebugPanel : MonoBehaviour
    {
        private sealed class Command
        {
            public string Label;
            public Action Run;
        }

        private static readonly List<Command> Commands = new();
        private static readonly float[] Speeds = { .25f, .5f, 1f, 2f, 4f };
        private static readonly int[] Seconds = { -60, -10, 10, 60 };
        private static JamDebugPanel _instance;
        private const int Slots = 3;
        private readonly Button[] _speed = new Button[5];
        private readonly Button[] _seconds = new Button[4];
        private readonly Button[] _custom = new Button[Slots];
        private readonly Dictionary<Button, TMP_Text> _labels = new();
        private Button _pause, _win, _lose, _reload, _prev, _next;
        private TMP_Text _state, _clock, _pageLabel;
        private TMP_FontAsset _font;
        private RectTransform _panel;
        private Canvas _canvas;
        private int _page, _frames;
        private float _elapsed, _fps;
        private bool _dragging, _capture;
        private float _nextRefresh;
        private Vector2 _offset;
        private static readonly Color Ink = new(.08f, .11f, .17f, .98f);
        private static readonly Color Accent = new(.05f, .38f, .39f);

        /// <summary>同じコールバックの重複登録を防ぐ。無名関数は解除用に保持する。</summary>
        public static void Register(string label, Action action)
        {
            if (string.IsNullOrWhiteSpace(label)) throw new ArgumentException(nameof(label));
            if (action == null) throw new ArgumentNullException(nameof(action));
            if (Commands.Exists(c => c.Run == action)) return;
            Commands.Add(new Command { Label = label, Run = action });
        }

        /// <summary>登録時と同じコールバックを解除する。</summary>
        public static void Unregister(Action action) => Commands.RemoveAll(c => c.Run == action);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Commands.Clear();
            _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (_instance) return;
            string scene = SceneManager.GetActiveScene().name;
            if (scene == "AudioPreview" || scene == "AudioPreviewNext") return;
            var go = new GameObject("Jam Debug", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<JamDebugPanel>();
        }

        internal static bool CapturesMouse => _instance && _instance._capture;

        private static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, -y);
            return rect;
        }

        private TMP_Text Label(Transform parent, string value, float x, float y, float w, float h)
        {
            var text = Box(parent, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            if (_font) text.font = _font;
            text.text = value;
            text.richText = false;
            text.fontSize = 15;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        private Button Add(string title, float x, float y, float width, Action run, bool accent = false)
        {
            var rect = Box(_panel, title, x, y, width, 30);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = accent ? Accent : new Color(.20f, .27f, .37f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                if (!SceneLoader.IsTransitioning) run();
            });
            _labels.Add(button, Label(rect, title, 0, 0, width, 30));
            return button;
        }

        private void Build()
        {
            _canvas = GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 998;
            var sceneLabel = FindFirstObjectByType<TextMeshProUGUI>();
            if (sceneLabel) _font = sceneLabel.font;
            _panel = Box(transform, "Panel", 16, 60, 360, 352);
            _panel.gameObject.AddComponent<Image>().color = Ink;
            Label(_panel, "JAM DEBUG     /     DRAG HERE     /     F1", 0, 0, 360, 32);
            _state = Label(_panel, "", 0, 32, 360, 24);
            _pause = Add("Pause", 12, 62, 164, () => GameManager.Instance?.TogglePause(), true);
            _reload = Add("Reload", 184, 62, 164, () =>
                SceneLoader.Instance.Load(SceneManager.GetActiveScene().name));
            for (int i = 0; i < Speeds.Length; i++)
            {
                float speed = Speeds[i];
                _speed[i] = Add(speed.ToString(CultureInfo.InvariantCulture) + "x", 12 + 68*i, 98, 64,
                    () => { if (GameManager.Instance && GameManager.Instance.IsPlaying) Time.timeScale = speed; });
            }
            _clock = Label(_panel, "", 0, 132, 360, 24);
            for (int i = 0; i < Seconds.Length; i++)
            {
                int delta = Seconds[i];
                _seconds[i] = Add(delta.ToString("+0;-0") + "s", 12 + 85*i, 160, 81,
                    () => GameManager.Instance?.DebugTimer?.AddTime(delta));
            }
            _win = Add("Clear", 12, 196, 164, () => GameManager.Instance?.Finish(true), true);
            _lose = Add("Fail", 184, 196, 164, () => GameManager.Instance?.Finish(false));
            _prev = Add("<", 12, 234, 44, () => _page--);
            _next = Add(">", 304, 234, 44, () => _page++);
            _pageLabel = Label(_panel, "", 56, 234, 248, 30);
            for (int i = 0; i < Slots; i++)
            {
                int slot = i;
                _custom[i] = Add("Extra", 12, 270 + i*36, 336, () =>
                {
                    int index = _page * Slots + slot;
                    if ((uint)index < Commands.Count) Commands[index].Run();
                });
            }
        }

        private void OnEnable()
        {
            _instance = this;
            // 再コンパイルでは生成済みUIの参照が残っても、辞書やリスナーは復元されない。
            if (!_panel || _labels.Count != 0) return;
            bool open = _panel.gameObject.activeSelf;
            _panel.gameObject.SetActive(false);
            Destroy(_panel.gameObject);
            _panel = null;
            _dragging = _capture = false;
            if (open) Build();
        }

        private void Update()
        {
            if (Keyboard.current?.f1Key.wasPressedThisFrame == true)
            {
                if (!_panel) Build();
                else _panel.gameObject.SetActive(!_panel.gameObject.activeSelf);
                _dragging = false;
                _frames = 0;
                _elapsed = 0;
            }
            _capture = false;
            if (!_panel || !_panel.gameObject.activeSelf) return;
            _elapsed += Time.unscaledDeltaTime;
            _frames++;
            if (_elapsed >= .5f)
            {
                _fps = _frames / _elapsed;
                _frames = 0;
                _elapsed = 0;
            }
            Refresh();
            PositionPanel();
        }

        private void Refresh()
        {
            var game = GameManager.Instance;
            bool ready = !SceneLoader.IsTransitioning;
            bool paused = game && game.State == GameManager.GameState.Paused;
            bool active = ready && game && (game.IsPlaying || paused);
            string state = !ready ? "Loading" : game ? game.State.ToString() : SceneManager.GetActiveScene().name;
            if (Time.unscaledTime >= _nextRefresh)
            {
                _state.text = $"{state}    /    {_fps:0} FPS    /    {Time.timeScale:0.##}x";
                _clock.text = game && game.DebugTimer ? $"TIME   {game.DebugTimer.Remaining:0.0}s" : "TIMER OFF";
                _nextRefresh = Time.unscaledTime + .1f;
            }
            _pause.interactable = active;
            _labels[_pause].text = paused ? "Resume" : "Pause";
            _reload.interactable = ready && SceneLoader.Instance && (!game || game.State != GameManager.GameState.Finished);
            _win.interactable = _lose.interactable = active;
            foreach (var button in _speed) button.interactable = active && !paused;
            var timer = game ? game.DebugTimer : null;

            foreach (var button in _seconds) button.interactable = active && timer && timer.IsRunning;

            Commands.RemoveAll(c => c.Run.Target is UnityEngine.Object target && !target);
            int pages = (Commands.Count + Slots - 1) / Slots;
            _page = Mathf.Clamp(_page, 0, Mathf.Max(0, pages - 1));
            _prev.interactable = _page > 0;
            _next.interactable = _page + 1 < pages;
            _pageLabel.text = pages == 0 ? "No custom commands" : $"CUSTOM   {_page+1} / {pages}";
            int count = Mathf.Min(Slots, Commands.Count - _page * Slots);
            for (int i = 0; i < Slots; i++)
            {
                var button = _custom[i];
                button.gameObject.SetActive(i < count);
                if (i >= count) continue;
                button.interactable = ready;
                _labels[button].text = Commands[_page * Slots + i].Label;
            }
            _panel.sizeDelta = new Vector2(360, 274 + 36 * count);
            foreach (var pair in _labels)
                pair.Value.color = pair.Key.interactable ? Color.white : new Color(.57f, .61f, .68f);
        }

        private void PositionPanel()
        {
            // 中央のメニューを避けつつ、狭い画面では文字の読みやすさを優先する。
            float preferred = Mathf.Clamp(Screen.width * .38f / 376f, .88f, 1.4f);
            float scale = Mathf.Min(preferred, Mathf.Min(Screen.width / 370f, Screen.height / 390f));
            if (scale <= 0) return;
            _canvas.scaleFactor = scale;
            Vector2 bounds = new Vector2(Screen.width, Screen.height) / scale;
            Vector2 pos = _panel.anchoredPosition;
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 point = mouse.position.ReadValue() / scale - Vector2.up * bounds.y;
                _capture = _dragging || new Rect(pos.x, pos.y - _panel.sizeDelta.y, 360, _panel.sizeDelta.y).Contains(point);
                if (_capture && mouse.leftButton.wasPressedThisFrame && point.y >= pos.y - 32)
                {
                    _dragging = true;
                    _offset = point - pos;
                }
                if (!mouse.leftButton.isPressed) _dragging = false;
                if (_dragging) pos = point - _offset;
            }
            pos.x = Mathf.Clamp(pos.x, 0, bounds.x - 360);
            pos.y = Mathf.Clamp(pos.y, _panel.sizeDelta.y - bounds.y, 0);
            _panel.anchoredPosition = pos;
        }
    }
}
#endif