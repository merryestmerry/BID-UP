using JamTemplate.Core;
using TMPro;
using UnityEngine;

namespace JamTemplate.UI
{
    /// <summary>
    /// Resultシーンで、クリアしたかとスコアを表示する。
    /// </summary>
    public class ResultView : MonoBehaviour
    {
        [Tooltip("勝敗表示")]
        [SerializeField] private TMP_Text _resultLabel;
        [Tooltip("得点表示")]
        [SerializeField] private TMP_Text _scoreLabel;
        [Tooltip("成功時の表示")]
        [SerializeField] private string _clearText = "CLEAR!";
        [Tooltip("失敗時の表示")]
        [SerializeField] private string _failText = "GAME OVER";
        [Tooltip("得点の書式（{0}に数値が入る）")]
        [SerializeField] private string _scoreFormat = "SCORE {0}";

        private void Start()
        {
            if (_resultLabel != null)
            {
                _resultLabel.text = GameSession.IsCleared ? _clearText : _failText;
            }

            if (_scoreLabel != null)
            {
                _scoreLabel.enabled = GameSession.ScoreEnabled;
                _scoreLabel.text = string.Format(_scoreFormat, GameSession.Score);
            }
        }
    }
}
