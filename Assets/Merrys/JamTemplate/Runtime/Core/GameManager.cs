using System;
using System.Collections;
using UnityEngine;

namespace JamTemplate.Core
{
    /// <summary>
    /// Gameシーンの状態（開始前・プレイ中・ポーズ・終了）をまとめて管理する。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public enum GameState
        {
            Ready,
            Playing,
            Paused,
            Finished
        }

        private const float NORMAL_TIME_SCALE = 1f;
        private const float PAUSED_TIME_SCALE = 0f;

        [Tooltip("スコア加算とGame・Resultのスコア表示を有効にする。開始前に設定する。")]
        [SerializeField] private bool _useScore;
        [Tooltip("制限時間と残り時間表示を有効にする。開始前に設定する。")]
        [SerializeField] private bool _useTimer;
        [Tooltip("制限時間を管理するコンポーネント")]
        [SerializeField] private CountdownTimer _timer;
        [Tooltip("明転が終わり次第プレイを開始する")]
        [SerializeField] private bool _isAutoStart = true;
        [Tooltip("時間切れをクリア扱いにする")]
        [SerializeField] private bool _isClearOnTimeUp = true;
        [Tooltip("結果への遷移までの待機時間（秒）")]
        [SerializeField] private float _resultDelay = 1f;

        private float _resumeTimeScale = 1f;
        private bool _startRequested;
        private GameState _state = GameState.Ready;

        /// <summary>状態の確定後に発行する。ポーズ表示などで購読する。</summary>
        public event Action<GameState> OnStateChanged;

        /// <summary>現在のゲーム進行管理。</summary>
        public static GameManager Instance { get; private set; }
        /// <summary>現在の状態。</summary>
        public GameState State => _state;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal CountdownTimer DebugTimer => _useTimer ? _timer : null;
#endif
        /// <summary>移動・攻撃・入力などはこの値がtrueの間だけ処理する。</summary>
        public bool IsPlaying => _state == GameState.Playing && !SceneLoader.IsTransitioning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("[GameManager] 重複した管理コンポーネントを無効化しました。", this);
                enabled = false;
                return;
            }
            Instance = this;
            GameSession.Reset(_useScore);
            if (_timer != null)
            {
                _timer.SetLabelVisible(_useTimer);
            }
        }

        private void OnEnable()
        {
            if (Instance != null && Instance != this) { enabled = false; return; }
            Instance = this;
            if (_useTimer && _timer != null)
            {
                _timer.OnTimeUp += HandleTimeUp;
            }
        }

        private void Start()
        {
            if (_isAutoStart)
            {
                StartGame();
            }
        }

        private void OnDisable()
        {
            if (_useTimer && _timer != null)
            {
                _timer.OnTimeUp -= HandleTimeUp;
            }
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            // ポーズ中にシーンを抜けても、次のシーンが止まったままにならないようにする
            Time.timeScale = NORMAL_TIME_SCALE;
            Instance = null;
        }

        /// <summary>
        /// プレイを始める。開始前に「3, 2, 1」などの演出を入れたいときは
        /// _isAutoStartを切って、演出の最後でこれを呼ぶ。
        /// </summary>
        public void StartGame()
        {
            if (Instance != this || _state != GameState.Ready || _startRequested)
            {
                return;
            }

            if (_useTimer && _timer == null)
            {
                Debug.LogError("[GameManager] 制限時間が有効ですがTimerが未設定です。", this);
                return;
            }

            if (SceneLoader.IsTransitioning)
            {
                _startRequested = true;
                StartCoroutine(StartAfterFade());
                return;
            }

            if (_useTimer)
            {
                _timer.StartTimer();
            }

            ChangeState(GameState.Playing);
        }

        private IEnumerator StartAfterFade()
        {
            while (SceneLoader.IsTransitioning)
            {
                yield return null;
            }

            _startRequested = false;
            StartGame();
        }

        /// <summary>
        /// ポーズする。プレイ中のときだけ効く。
        /// </summary>
        public void Pause()
        {
            if (!IsPlaying)
            {
                return;
            }

            _resumeTimeScale = Time.timeScale;

            Time.timeScale = PAUSED_TIME_SCALE;
            ChangeState(GameState.Paused);
        }

        /// <summary>
        /// ポーズを解除する。ポーズ中のときだけ効く。
        /// </summary>
        public void Resume()
        {
            if (_state != GameState.Paused || SceneLoader.IsTransitioning)
            {
                return;
            }

            Time.timeScale = _resumeTimeScale;
            ChangeState(GameState.Playing);
        }

        /// <summary>
        /// ポーズ ⇔ プレイ中 を切り替える。ポーズボタン1つで済むようにするため。
        /// </summary>
        public void TogglePause()
        {
            if (_state == GameState.Playing)
            {
                Pause();
            }
            else if (_state == GameState.Paused)
            {
                Resume();
            }
        }

        /// <summary>
        /// ゲームを終えてResultシーンへ進む。
        /// 終わった瞬間に切り替わると何が起きたか分からないので、少し待ってから進む。
        /// </summary>
        public void Finish(bool isCleared)
        {
            if (Instance != this || _state == GameState.Finished || SceneLoader.IsTransitioning)
            {
                return;
            }

            Time.timeScale = NORMAL_TIME_SCALE;
            if (_timer != null)
            {
                _timer.Stop();
            }

            GameSession.SetResult(isCleared);
            ChangeState(GameState.Finished);
            StartCoroutine(GoToResultRoutine());
        }

        private void HandleTimeUp()
        {
            Finish(_isClearOnTimeUp);
        }

        private void ChangeState(GameState state)
        {
            _state = state;
            OnStateChanged?.Invoke(_state);
        }

        private IEnumerator GoToResultRoutine()
        {
            yield return new WaitForSecondsRealtime(_resultDelay);

            if (SceneLoader.Instance == null)
            {
                Debug.LogError("[GameManager] SceneLoaderがないため、Resultシーンへ進めません。", this);
                yield break;
            }

            SceneLoader.Instance.Load(SceneNames.Result);
        }
    }
}
