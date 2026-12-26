using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JamTemplate.Core
{
    /// <summary>
    /// フェード付きでシーンを切り替える。Systemsプレハブに付いていて、シーンをまたいで残る。
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        private const float TRANSPARENT_ALPHA = 0f;
        private const float OPAQUE_ALPHA = 1f;
        private const float NORMAL_TIME_SCALE = 1f;

        [Tooltip("フェード用UI")]
        [SerializeField] private CanvasGroup _fadeGroup;
        [Tooltip("片道のフェード時間（秒）")]
        [SerializeField] private float _fadeDuration = 0.3f;

        private bool _isLoading;

        /// <summary>遷移終了を通知する。引数は遷移先のシーン名。</summary>
        public event System.Action<string> TransitionCompleted;

        /// <summary>フェード開始から明転完了までの状態。</summary>
        public bool IsLoading => _isLoading;

        /// <summary>ゲーム入力を処理する前に確認する。</summary>
        public static bool IsTransitioning => Instance != null && Instance.IsLoading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        /// <summary>全シーン共通の遷移先窓口。</summary>
        public static SceneLoader Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            SetFadeAlpha(TRANSPARENT_ALPHA);
        }

        private void OnEnable()
        {
            if (!Instance) Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// フェードアウト → シーン読み込み → フェードインの順で切り替える。
        /// 読み込み中に連打されても二重に読み込まないよう、読み込み中は無視する。
        /// </summary>
        public void Load(string sceneName)
        {
            if (_isLoading)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[SceneLoader] 遷移先が未登録です。Build Settingsを確認してください。{sceneName}", this);
                return;
            }

            StartCoroutine(LoadRoutine(sceneName));
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            _isLoading = true;
            yield return Fade(TRANSPARENT_ALPHA, OPAQUE_ALPHA);

            // ポーズ中に切り替えても、次のシーンが止まったままにならないようにする
            AsyncOperation operation = null;
            try
            {
                operation = SceneManager.LoadSceneAsync(sceneName);
            }
            catch (System.Exception error)
            {
                Debug.LogException(error, this);
            }

            if (operation == null)
            {
                Debug.LogError($"[SceneLoader] {sceneName} の読み込み開始に失敗しました。", this);
                SetFadeAlpha(TRANSPARENT_ALPHA);
                _isLoading = false;
                yield break;
            }

            yield return operation;
            Time.timeScale = NORMAL_TIME_SCALE;

            yield return Fade(OPAQUE_ALPHA, TRANSPARENT_ALPHA);
            _isLoading = false;
            TransitionCompleted?.Invoke(sceneName);
        }

        private IEnumerator Fade(float from, float to)
        {
            if (_fadeGroup == null)
            {
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < _fadeDuration)
            {
                // ポーズ中（timeScale = 0）でもフェードが進むよう、unscaledを使う
                elapsed += Time.unscaledDeltaTime;
                SetFadeAlpha(Mathf.Lerp(from, to, elapsed / _fadeDuration));
                yield return null;
            }

            SetFadeAlpha(to);
        }

        private void SetFadeAlpha(float alpha)
        {
            if (_fadeGroup == null)
            {
                return;
            }

            _fadeGroup.alpha = alpha;
            _fadeGroup.blocksRaycasts = alpha > TRANSPARENT_ALPHA;
        }
    }
}
