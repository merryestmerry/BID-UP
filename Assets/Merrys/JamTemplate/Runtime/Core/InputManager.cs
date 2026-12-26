using System;
using System.Collections.Generic;
using Merrys.InputTools;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace JamTemplate.Core
{
    /// <summary>作品の入力とテンプレート共通のメニュー操作を振り分ける。</summary>
    /// <remarks>接続: SystemsのPlayersにプレイヤー順でアセットを指定する。</remarks>
    [DefaultExecutionOrder(-500)]
    public sealed class InputManager : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _controls;
        [SerializeField] private InputActionAsset[] _players;
        private readonly List<PlayerInputHandler> _handlers = new();
        private InputActionAsset _runtime;
        private InputActionReference _submit;
        private InputActionReference _cancel;
        private EventSystem _events;
        private bool _navigation;
        private InputSystemUIInputModule _module;
        private InputActionReference _previousSubmit;
        private InputActionReference _previousCancel;
        public static InputManager Instance { get; private set; }
        public IReadOnlyList<PlayerInputHandler> Players => _handlers;
        public ActionState Pause { get; private set; }
        public ActionState Confirm { get; private set; }
        public ActionState Cancel { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void OnEnable()
        {
            if (Instance && Instance != this)
            {
                Debug.LogError("[InputManager] Duplicate manager.", this);
                enabled = false;
                return;
            }
            try
            {
                if (!_controls) { throw new InvalidOperationException("Common asset missing"); }
                if (!_runtime) { _runtime = Instantiate(_controls); }
                InputActionMap common = _runtime.FindActionMap("Common", true);
                if (Pause == null)
                {
                    Pause = new ActionState(common.FindAction("Pause", true));
                    Confirm = new ActionState(common.FindAction("Confirm", true));
                    Cancel = new ActionState(common.FindAction("Cancel", true));
                    if (!_submit) { _submit = InputActionReference.Create(common["Confirm"]); }
                    if (!_cancel) { _cancel = InputActionReference.Create(common["Cancel"]); }
                    foreach (InputActionAsset player in _players)
                    {
                        if (!player) { throw new InvalidOperationException("Players has an empty slot"); }
                        _handlers.Add(new PlayerInputHandler(player));
                    }
                }
                common.Enable();
                Instance = this;
            }
            catch (Exception error)
            {
                Debug.LogError("[InputManager] " + error.Message, this);
                Release();
                enabled = false;
            }
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            bool transition = SceneLoader.IsTransitioning;
            bool paused = game && game.State == GameManager.GameState.Paused;
            Pause.Sample(!transition && game && (game.IsPlaying || paused), null);
            bool playing = game && game.IsPlaying && !Pause.WasPressed;
            bool menu = !transition && (!game || paused) && !Pause.WasPressed;
            Confirm.Sample(menu, null);
            Cancel.Sample(menu, null);
            RouteNavigation(menu);
            Pause.Notify();
            Confirm.Notify();
            Cancel.Notify();
            InputDevice blocked = null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (JamDebugPanel.CapturesMouse) { blocked = Mouse.current; }
#endif
            foreach (PlayerInputHandler handler in _handlers)
            {
                handler.Tick(playing, blocked);
            }
        }
        private void RouteNavigation(bool menu)
        {
            if (_events != EventSystem.current)
            {
                RestoreNavigation();
                _events = EventSystem.current;
                if (!_events) return;
                _navigation = _events.sendNavigationEvents;
                if (_events.TryGetComponent<InputSystemUIInputModule>(out var module))
                {
                    _module = module;
                    _previousSubmit = module.submit;
                    _previousCancel = module.cancel;
                    module.submit = _submit;
                    module.cancel = _cancel;
                }
            }
            if (_events) _events.sendNavigationEvents = menu && _navigation;
        }

        private void RestoreNavigation()
        {
            if (_events) _events.sendNavigationEvents = _navigation;
            if (_module)
            {
                if (_module.submit == _submit) _module.submit = _previousSubmit;
                if (_module.cancel == _cancel) _module.cancel = _previousCancel;
            }
            _module = null;
            _events = null;
        }

        private void OnDisable()
        {
            if (Instance == this) { Instance = null; }
            RestoreNavigation();
            if (_runtime) { _runtime.Disable(); }
            foreach (PlayerInputHandler player in _handlers) { player.Clear(); }
            Pause?.Clear();
            Confirm?.Clear();
            Cancel?.Clear();
        }

        private void Release()
        {
            foreach (PlayerInputHandler player in _handlers) { player.Dispose(); }
            _handlers.Clear();
            if (_runtime)
            {
                _runtime.Disable();
                Destroy(_runtime);
            }
            if (_submit) { Destroy(_submit); }
            if (_cancel) { Destroy(_cancel); }
            _runtime = null;
            _submit = null;
            _cancel = null;
            Pause = Confirm = Cancel = null;
        }

        private void OnDestroy() => Release();
    }
}