using SpartaDefense.Economy;
using SpartaDefense.Waves;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SpartaDefense.UI
{
    /// <summary>
    /// Coordinates all HUD elements: updates Money, Wave Number, and Wave Progress;
    /// mediates Pause functionality; and displays terminal Victory/Defeat overlay screens.
    /// Fully decoupled from gameplay logic using event-driven observers.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HUDController : MonoBehaviour
    {
        [Header("Gameplay References")]
        [SerializeField] private MoneyManager moneyManager;
        [SerializeField] private WaveManager waveManager;

        [Header("HUD Outputs")]
        [SerializeField] private TMP_Text moneyText;
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private Slider progressSlider;

        [Header("Pause Controls")]
        [SerializeField] private Button pauseButton;
        [SerializeField] private GameObject pauseOverlay;

        [Header("Terminal Overlays")]
        [SerializeField] private GameObject victoryOverlay;
        [SerializeField] private GameObject defeatOverlay;

        private bool _isPaused;

        private void Start()
        {
            // Bind to Economy
            if (moneyManager != null)
            {
                moneyManager.OnMoneyChanged += HandleMoneyChanged;
                HandleMoneyChanged(moneyManager.CurrentMoney);
            }

            // Bind to Wave progression
            if (waveManager != null)
            {
                waveManager.OnWaveChanged += HandleWaveChanged;
                waveManager.OnWaveProgressChanged += HandleProgressChanged;
                waveManager.OnLevelCompleted += HandleVictory;
                waveManager.OnLevelFailed += HandleDefeat;

                // Force initial UI states
                HandleWaveChanged(waveManager.CurrentWaveIndex + 1, waveManager.TotalWavesCount);
                HandleProgressChanged(0f);
            }

            // Bind Pause Button
            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(TogglePause);
            }

            // Ensure overlays start hidden
            if (pauseOverlay != null) pauseOverlay.SetActive(false);
            if (victoryOverlay != null) victoryOverlay.SetActive(false);
            if (defeatOverlay != null) defeatOverlay.SetActive(false);
        }

        private void OnDestroy()
        {
            if (moneyManager != null)
            {
                moneyManager.OnMoneyChanged -= HandleMoneyChanged;
            }

            if (waveManager != null)
            {
                waveManager.OnWaveChanged -= HandleWaveChanged;
                waveManager.OnWaveProgressChanged -= HandleProgressChanged;
                waveManager.OnLevelCompleted -= HandleVictory;
                waveManager.OnLevelFailed -= HandleDefeat;
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveListener(TogglePause);
            }
        }

        private void HandleMoneyChanged(int currentMoney)
        {
            if (moneyText != null)
            {
                moneyText.text = currentMoney.ToString();
            }
        }

        private void HandleWaveChanged(int currentWave, int totalWaves)
        {
            if (waveText != null)
            {
                // Format: "WAVE 1 / 2" or "OLEADA 1 / 2"
                waveText.text = $"WAVE {currentWave} / {totalWaves}";
            }
        }

        private void HandleProgressChanged(float progressPercentage)
        {
            if (progressSlider != null)
            {
                progressSlider.value = Mathf.Clamp01(progressPercentage);
            }
        }

        public void TogglePause()
        {
            _isPaused = !_isPaused;
            Time.timeScale = _isPaused ? 0f : 1f;

            if (pauseOverlay != null)
            {
                pauseOverlay.SetActive(_isPaused);
            }
        }

        private void HandleVictory()
        {
            if (victoryOverlay != null)
            {
                victoryOverlay.SetActive(true);
            }
            Time.timeScale = 0f; // Freeze game on victory
        }

        private void HandleDefeat()
        {
            if (defeatOverlay != null)
            {
                defeatOverlay.SetActive(true);
            }
            Time.timeScale = 0f; // Freeze game on defeat
        }
    }
}