using UnityEngine;
using UnityEngine.Audio;
using Yamamoto.AudioTools;

namespace JamTemplate.Audio
{
    /// <summary>プレイヤーの音量を保存する。音源ごとのゲインは変更しない。</summary>
    /// <remarks>接続: Systemsに配置し、音声ツールと同じMixerを割り当てる。</remarks>
    [DefaultExecutionOrder(-450)]
    public sealed class PlayerAudioSettings : MonoBehaviour
    {
        private const string Prefix = "Merrys.Jam.Audio.";
        [SerializeField] private AudioMixer _mixer;
        private float _previousMaster;
        private bool _initialized;
        private bool _dirty;
        public static PlayerAudioSettings Instance { get; private set; }
        public int Master { get; private set; }
        public int Bgm { get; private set; }
        public int Se { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void OnEnable() => Instance = this;

        private void Start()
        {
            _previousMaster = AudioListener.volume;
            _initialized = true;
            Set(PlayerPrefs.GetInt(Prefix + "Master", 80), PlayerPrefs.GetInt(Prefix + "Bgm", 100),
                PlayerPrefs.GetInt(Prefix + "Se", 100), false);
        }

        /// <summary>各値を0～100に制限して即時反映する。</summary>
        public void Change(int master, int bgm, int se) => Set(master, bgm, se, true);

        /// <summary>初期音量を復元する。</summary>
        public void RestoreDefaults() => Change(80, 100, 100);

        private void Set(int master, int bgm, int se, bool save)
        {
            Master = Mathf.Clamp(master, 0, 100);
            Bgm = Mathf.Clamp(bgm, 0, 100);
            Se = Mathf.Clamp(se, 0, 100);
            AudioListener.volume = Master * .01f;
            GroupPlayback.SetVolumes(_mixer, Bgm, Se);
            if (!save) return;
            PlayerPrefs.SetInt(Prefix + "Master", Master);
            PlayerPrefs.SetInt(Prefix + "Bgm", Bgm);
            PlayerPrefs.SetInt(Prefix + "Se", Se);
            _dirty = true;
        }

        /// <summary>スライダー操作中の連続書き込みを避け、設定を閉じたときに保存する。</summary>
        public void Flush()
        {
            if (!_dirty) return;
            PlayerPrefs.Save();
            _dirty = false;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Flush();
        }

        private void OnApplicationQuit() => Flush();

        private void OnDestroy()
        {
            if (Instance != this) return;
            Flush();
            if (_initialized) AudioListener.volume = _previousMaster;
            Instance = null;
        }
    }
}