using UnityEngine;


namespace JamTemplate.Core
{
    /// <summary>
    /// Escキー（パッドはStartボタン）でポーズを切り替え、ポーズ画面の表示を合わせる。
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class PauseInput : MonoBehaviour
    {
        [Tooltip("ポーズ対象のゲーム管理")]
        [SerializeField] private GameManager _gameManager;
        [Tooltip("ポーズ時に表示するパネル")]
        [SerializeField] private GameObject _pausePanel;
        [SerializeField] private GameObject _resumeButton;

        private void OnEnable()
        {
            if (_gameManager != null)
            {
                _gameManager.OnStateChanged += HandleStateChanged;
            }
        }

        private void Update()
        {
            if (_gameManager == null || JamTemplate.UI.AudioSettingsPanel.IsOpen)
            {
                return;
            }
            if (InputManager.Instance == null || !InputManager.Instance.Pause.WasPressed)
            {
                return;
            }

            _gameManager.TogglePause();
        }

        private void OnDisable()
        {
            if (_gameManager != null)
            {
                _gameManager.OnStateChanged -= HandleStateChanged;
            }
        }

        private void HandleStateChanged(GameManager.GameState state)
        {
            if (_pausePanel == null)
            {
                return;
            }

            if (state != GameManager.GameState.Paused && JamTemplate.UI.AudioSettingsPanel.IsOpen)
                _pausePanel.GetComponentInChildren<JamTemplate.UI.AudioSettingsPanel>()?.Close();
            _pausePanel.SetActive(state == GameManager.GameState.Paused);
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (!events) return;
            if (state == GameManager.GameState.Paused && _resumeButton)
                events.SetSelectedGameObject(_resumeButton);
            else if (events.currentSelectedGameObject &&
                     events.currentSelectedGameObject.transform.IsChildOf(_pausePanel.transform))
                events.SetSelectedGameObject(null);
        }
    }
}
