using JamTemplate.Audio;
using JamTemplate.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JamTemplate.UI
{
    /// <summary>タイトルとポーズで共通の音量を編集する。</summary>
    /// <remarks>接続: 生成したメニューからOpenを呼ぶ。閉じる際に元のメニューへ戻す。</remarks>
    public sealed class AudioSettingsPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _menu;
        [SerializeField] private Slider _master, _bgm, _se;
        [SerializeField] private TMP_Text _masterText, _bgmText, _seText;
        private GameObject _previousSelection;
        internal static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsOpen = false;

        /// <summary>保存済み音量を表示する。</summary>
        public void Open()
        {
            if (SceneLoader.IsTransitioning || !PlayerAudioSettings.Instance || IsOpen) return;
            if (EventSystem.current) _previousSelection = EventSystem.current.currentSelectedGameObject;
            _menu.SetActive(false);
            gameObject.SetActive(true);
            _master.Select();
        }

        private void OnEnable()
        {
            IsOpen = true;
            Refresh();
            _master.onValueChanged.AddListener(Changed);
            _bgm.onValueChanged.AddListener(Changed);
            _se.onValueChanged.AddListener(Changed);
        }

        private void OnDisable()
        {
            IsOpen = false;
            _master.onValueChanged.RemoveListener(Changed);
            _bgm.onValueChanged.RemoveListener(Changed);
            _se.onValueChanged.RemoveListener(Changed);
            if (PlayerAudioSettings.Instance) PlayerAudioSettings.Instance.Flush();
        }

        private void Update()
        {
            var input = JamTemplate.Core.InputManager.Instance;
            if (input && (input.Cancel.WasPressed || input.Pause.WasPressed)) Close();
        }

        /// <summary>設定を閉じる。ポーズ中はゲームを停止したままにする。</summary>
        public void Close()
        {
            gameObject.SetActive(false);
            _menu.SetActive(true);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(_previousSelection);
        }

        /// <summary>マスター80%、BGM・SE各100%に戻す。</summary>
        public void RestoreDefaults()
        {
            PlayerAudioSettings.Instance.RestoreDefaults();
            Refresh();
        }

        private void Changed(float value)
        {
            PlayerAudioSettings.Instance.Change((int)_master.value, (int)_bgm.value, (int)_se.value);
            UpdateLabels();
        }

        private void Refresh()
        {
            var settings = PlayerAudioSettings.Instance;
            if (!settings) return;
            _master.SetValueWithoutNotify(settings.Master);
            _bgm.SetValueWithoutNotify(settings.Bgm);
            _se.SetValueWithoutNotify(settings.Se);
            UpdateLabels();
        }

        private void UpdateLabels()
        {
            _masterText.text = $"{_master.value:0}%";
            _bgmText.text = $"{_bgm.value:0}%";
            _seText.text = $"{_se.value:0}%";
        }
    }
}