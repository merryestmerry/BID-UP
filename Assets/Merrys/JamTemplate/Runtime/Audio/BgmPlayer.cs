using UnityEngine;
using Yamamoto.AudioTools;

namespace JamTemplate.Audio
{
    /// <summary>シーン開始時に指定したBGMグループへ切り替える。</summary>
    /// <remarks>接続: GroupAudioPlayerと同じオブジェクトに置き、InspectorでBGMを選ぶ。未指定なら直前の演奏を維持する。</remarks>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GroupAudioPlayer))]
    public sealed class BgmPlayer : MonoBehaviour
    {
        private enum Transition
        {
            Immediate,
            Fade,
            Crossfade
        }

        #region 設定値
        [SerializeField, Tooltip("シーン開始時のBGM。空欄は現在の演奏を維持。")]
        private AudioGroup _bgm;

        [SerializeField, Tooltip("即時・順次フェード・クロスフェードから選択。")]
        private Transition _transition;

        [SerializeField, Min(0f), Tooltip("切り替えに使う秒数。0なら即時。")]
        private float _transitionSeconds = 1f;
        #endregion

        #region Unityイベント
        private void Start()
        {
            if (_bgm == null)
            {
                return;
            }

            if (!TryGetComponent(out GroupAudioPlayer player))
            {
                Debug.LogError("[BgmPlayer] GroupAudioPlayer が必要です。", this);
                return;
            }

            bool accepted = _transition switch
            {
                Transition.Fade when _transitionSeconds > 0f => player.FadeSwitchBgm(_bgm, _transitionSeconds),
                Transition.Crossfade when _transitionSeconds > 0f => player.CrossfadeBgm(_bgm, _transitionSeconds),
                _ => player.PlayBgm(_bgm)
            };
            if (!accepted)
            {
                Debug.LogError($"[BgmPlayer] {_bgm.name} を再生できません。種別・音源・Mixer設定を確認してください。", this);
            }
        }
        #endregion
    }
}
