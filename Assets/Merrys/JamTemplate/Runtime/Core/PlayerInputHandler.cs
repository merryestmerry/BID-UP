using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Merrys.InputTools
{
    /// <summary>アクションの押下・保持・解放を1フレーム分保持する。</summary>
    public sealed class ActionState
    {
        private readonly InputAction _action;
        private bool _active;
        private bool _captured;
        internal bool Allowed { get; set; } = true;
        internal bool MapAllowed { get; set; } = true;
        internal string Map => _action.actionMap.name;

        public bool WasPressed { get; private set; }
        public bool IsHeld { get; private set; }
        public bool WasReleased { get; private set; }
        public event Action Pressed;
        public event Action Held;
        public event Action Released;

        internal ActionState(InputAction action)
        {
            _action = action;
        }

        /// <summary>対応する型で値を取得する。無効時は既定値を返す。</summary>
        public T ReadValue<T>() where T : struct
        {
            return _active ? _action.ReadValue<T>() : default;
        }

        internal void Sample(bool enabled, InputDevice blocked)
        {
            if (_action.WasPressedThisFrame())
            {
                _captured = false;
                if (blocked != null)
                {
                    foreach (InputControl control in _action.controls)
                    {
                        if (control.device == blocked &&
                            control is UnityEngine.InputSystem.Controls.ButtonControl button &&
                            button.wasPressedThisFrame)
                        {
                            _captured = true;
                        }
                    }
                }
            }
            _active = enabled && Allowed && MapAllowed && !_captured &&
                (blocked == null || _action.activeControl?.device != blocked);
            WasPressed = _active && _action.WasPressedThisFrame();
            IsHeld = _active && _action.IsPressed();
            WasReleased = _active && _action.WasReleasedThisFrame();
            if (!_action.IsPressed())
            {
                _captured = false;
            }
        }

        internal void Clear()
        {
            _active = WasPressed = IsHeld = WasReleased = false;
        }

        internal void Notify()
        {
            if (WasPressed) { Pressed?.Invoke(); }
            if (IsHeld) { Held?.Invoke(); }
            if (WasReleased) { Released?.Invoke(); }
        }
    }

    /// <summary>任意のInput Actionsを1人分として扱う。呼び出し側が寿命と更新を管理する。</summary>
    /// <remarks>接続: UpdateでTickを1回呼び、終了時にDisposeする。名前はMap/Actionで指定する。</remarks>
    public sealed class PlayerInputHandler : IDisposable
    {
        private readonly InputActionAsset _asset;
        private readonly Dictionary<string, ActionState> _states = new(StringComparer.OrdinalIgnoreCase);
        private bool _enabled = true;
        private bool _disposed;

        /// <summary>実行用コピーを作り、共有元の有効状態を変更しない。</summary>
        public PlayerInputHandler(InputActionAsset source)
        {
            if (!source) { throw new ArgumentNullException(nameof(source)); }
            _asset = UnityEngine.Object.Instantiate(source);
            try
            {
                foreach (InputActionMap map in _asset.actionMaps)
                {
                    foreach (InputAction action in map.actions)
                    {
                        _states.Add(map.name + "/" + action.name, new ActionState(action));
                    }
                }
                _asset.Enable();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public ActionState this[string path] => _states[path];

        /// <summary>任意の入力を名前で検索する。未登録ならfalse。</summary>
        public bool TryGet(string path, out ActionState state) => _states.TryGetValue(path, out state);

        /// <summary>全体の出力を切り替える。下位の設定は保持する。</summary>
        public void SetEnabled(bool enabled)
        {
            _enabled = enabled;
            if (!enabled) { Clear(); }
        }

        /// <summary>指定したマップだけを切り替える。</summary>
        public bool SetMapEnabled(string name, bool enabled)
        {
            bool found = false;
            foreach (ActionState state in _states.Values)
            {
                if (!string.Equals(state.Map, name, StringComparison.OrdinalIgnoreCase)) { continue; }
                found = true;
                state.MapAllowed = enabled;
                if (!enabled) { state.Clear(); }
            }
            return found;
        }

        /// <summary>指定したアクションだけを切り替える。</summary>
        public bool SetActionEnabled(string path, bool enabled)
        {
            if (!TryGet(path, out ActionState state)) { return false; }
            state.Allowed = enabled;
            if (!enabled) { state.Clear(); }
            return true;
        }

        /// <summary>全入力を読み取ってから通知する。外部の一時停止は設定値を上書きしない。</summary>
        public void Tick(bool active = true, InputDevice blocked = null)
        {
            if (_disposed) { return; }
            foreach (ActionState state in _states.Values) { state.Sample(active && _enabled, blocked); }
            foreach (ActionState state in _states.Values) { state.Notify(); }
        }

        /// <summary>直前の入力だけを破棄する。</summary>
        public void Clear()
        {
            foreach (ActionState state in _states.Values) { state.Clear(); }
        }

        /// <summary>実行用コピーを破棄する。</summary>
        public void Dispose()
        {
            if (_disposed) { return; }
            _disposed = true;
            Clear();
            if (_asset)
            {
                _asset.Disable();
                UnityEngine.Object.Destroy(_asset);
            }
        }
    }
}