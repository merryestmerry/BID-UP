using System.Collections;
using UnityEngine;
using Yamamoto.AudioTools;

namespace Auction
{
    /// <summary>競売の演出ごとにAudioToolsのグループを割り当てる。空欄は無音。</summary>
    public sealed class AuctionAudio : ScriptableObject
    {
        private const string RESOURCE_NAME = "AuctionAudio";
        private const string FADE_ID = "Auction.NormalBgm";

        [Header("BGM")]
        [SerializeField] private AudioGroup _titleBgm;
        [SerializeField] private AudioGroup _openingBgm;
        [SerializeField] private AudioGroup _winEndingBgm;
        [SerializeField] private AudioGroup _loseEndingBgm;
        [SerializeField] private AudioGroup _winResultBgm;
        [SerializeField] private AudioGroup _loseResultBgm;
        [SerializeField] private AudioGroup _normalBgm;
        [SerializeField] private AudioGroup _finalBgm;
        [SerializeField, Min(0f)] private float _fadeOutSeconds = 0.65f;

        [Header("操作・通常競売 SE")]
        [SerializeField] private AudioGroup _ui;
        [SerializeField] private AudioGroup _playerBid;
        [SerializeField] private AudioGroup _countBid;
        [SerializeField] private AudioGroup _hammer;
        [SerializeField] private AudioGroup _sold;
        [SerializeField] private AudioGroup _fanfare;

        [Header("最終競売 SE")]
        [SerializeField] private AudioGroup _finale;
        [SerializeField] private AudioGroup _small;
        [SerializeField] private AudioGroup _medium;
        [SerializeField] private AudioGroup _large;
        [SerializeField] private AudioGroup _counter;
        [SerializeField] private AudioGroup _damage;

        private static AuctionAudio _settings;
        private static GroupAudioPlayer _player;
        private static bool _ownsMusic;
        private static Coroutine _fade;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            _settings = Resources.Load<AuctionAudio>(RESOURCE_NAME);
            _player = null;
            _ownsMusic = false;
            _fade = null;
        }

        /// <summary>設定済みの音だけを各シーンの既存プレイヤー経由で再生する。</summary>
        public static void Play(string cue)
        {
            if (!_settings || !Application.isPlaying) return;
            if (!_player) _player = FindFirstObjectByType<GroupAudioPlayer>();
            if (!_player) return;

            if (cue == "FadeOut")
            {
                if (!_ownsMusic || _fade != null || _settings._normalBgm == _settings._finalBgm) return;
                if (_settings._fadeOutSeconds <= 0f) StopMusic();
                else _fade = _player.StartCoroutine(FadeMusic(_settings._fadeOutSeconds));
                return;
            }
            if (cue.EndsWith("Bgm", System.StringComparison.Ordinal))
            {
                var music = cue switch
                {
                    "TitleBgm" => _settings._titleBgm,
                    "OpeningBgm" => _settings._openingBgm,
                    "NormalBgm" => _settings._normalBgm,
                    "FinalBgm" => _settings._finalBgm,
                    "WinEndingBgm" => _settings._winEndingBgm,
                    "LoseEndingBgm" => _settings._loseEndingBgm,
                    "WinResultBgm" => _settings._winResultBgm,
                    "LoseResultBgm" => _settings._loseResultBgm,
                    _ => null
                };
                if (_fade != null) StopMusic();
                if (!music || music.Count == 0) { StopMusic(); return; }
                // GroupPlaybackは同じグループなら再生位置を維持する。
                _ownsMusic = _player.CurrentMusic && _settings._fadeOutSeconds > 0f
                    ? _player.CrossfadeBgm(music, _settings._fadeOutSeconds)
                    : _player.PlayBgm(music);
                return;
            }
            var effect = cue switch
            {
                "UI" => _settings._ui,
                "PlayerBid" => _settings._playerBid,
                "CountBid" => _settings._countBid,
                "Hammer" => _settings._hammer,
                "Sold" => _settings._sold,
                "Fanfare" => _settings._fanfare,
                "Small" => _settings._small,
                "Medium" => _settings._medium,
                "Large" => _settings._large,
                "Counter" => _settings._counter,
                "Damage" => _settings._damage,
                "Finale" => _settings._finale,
                _ => null
            };
            if (effect && effect.Count > 0) _player.PlaySe(effect);
        }

        // DSP時刻での補間はポーズ中も進むため、演出と同じゲーム内時間を使う。
        private static IEnumerator FadeMusic(float seconds)
        {
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.deltaTime)
            {
                _player.SetDuck(FADE_ID, 1f - elapsed / seconds, 1f);
                yield return null;
            }
            _fade = null;
            StopMusic();
        }

        /// <summary>競売が開始した曲と一時減衰のみを解除する。</summary>
        public static void StopMusic()
        {
            if (!_ownsMusic || !_player) return;
            if (_fade != null) _player.StopCoroutine(_fade);
            _fade = null;
            _player.StopBgm();
            _player.RemoveDuck(FADE_ID);
            _ownsMusic = false;
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Jam/Auction/Audio Settings")]
        private static void SelectSettings()
        {
            const string path = "Assets/_Project/Resources/" + RESOURCE_NAME + ".asset";
            var settings = UnityEditor.AssetDatabase.LoadAssetAtPath<AuctionAudio>(path);
            if (!settings)
            {
                if (System.IO.File.Exists(path))
                {
                    Debug.LogError($"既存ファイルを上書きできません。{path}");
                    return;
                }
                settings = CreateInstance<AuctionAudio>();
                UnityEditor.AssetDatabase.CreateAsset(settings, path);
            }
            UnityEditor.Selection.activeObject = settings;
            UnityEditor.EditorGUIUtility.PingObject(settings);
        }
#endif
    }
}

