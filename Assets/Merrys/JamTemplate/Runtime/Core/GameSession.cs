using System;
using UnityEngine;

namespace JamTemplate.Core
{
    /// <summary>
    /// 1回のプレイの結果（スコア・クリアしたか）を持つ。
    /// GameシーンからResultシーンへ値を渡すため、シーンをまたいで残るstaticにしている。
    /// </summary>
    public static class GameSession
    {
        /// <summary>得点が確定する前に値が変わった、または初期化されたときに発行する。</summary>
        public static event Action<int> OnScoreChanged;

        /// <summary>スコア制を使用するか。Result側も参照する。</summary>
        public static bool ScoreEnabled { get; private set; }

        /// <summary>確定した結果は次のゲームまで変更しない。</summary>
        public static bool IsFinalized { get; private set; }

        /// <summary>現在または確定後の得点。</summary>
        public static int Score { get; private set; }
        /// <summary>クリア結果。</summary>
        public static bool IsCleared { get; private set; }

        /// <summary>
        /// プレイ開始時に結果を空にする。
        /// 表示側が古いスコアのまま残らないよう、リセット時にも通知を出す。
        /// </summary>
        public static void Reset() => Reset(true);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnScoreChanged = null;
            Reset(false);
        }

        internal static void Reset(bool scoreEnabled)
        {
            IsFinalized = false;
            ScoreEnabled = scoreEnabled;
            Score = 0;
            IsCleared = false;
            OnScoreChanged?.Invoke(Score);
        }

        /// <summary>
        /// スコアを足す。どこからでも呼べるようにstaticにしている（例：GameSession.AddScore(10)）。
        /// </summary>
        public static void AddScore(int amount)
        {
            if (!ScoreEnabled || IsFinalized ||
                (GameManager.Instance != null && !GameManager.Instance.IsPlaying))
            {
                return;
            }

            Score += amount;
            OnScoreChanged?.Invoke(Score);
        }

        /// <summary>
        /// クリアしたかどうかを記録する。Resultシーンの表示の切り替えに使う。
        /// </summary>
        public static void SetResult(bool isCleared)
        {
            if (IsFinalized)
            {
                return;
            }

            IsFinalized = true;
            IsCleared = isCleared;
        }
    }
}
