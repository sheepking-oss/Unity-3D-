using UnityEngine;
using UnityEngine.UI;
using System;

public class UIManager : MonoBehaviour
{
    [Header("UI Elements")]
    public Text scoreText;
    public Text highScoreText;
    public Text timeText;
    public Text finalScoreText;
    public Text finalHighScoreText;

    [Header("Panels")]
    public GameObject gameOverPanel;
    public GameObject inGamePanel;

    [Header("Buttons")]
    public Button restartButton;

    void Start()
    {
        if (GameManager gameManager = GameManager.Instance;
        
        if (gameManager != null)
        {
            gameManager.OnScoreChanged += UpdateScoreUI;
            gameManager.OnTimeChanged += UpdateTimeUI;
            gameManager.OnGameEnd += ShowGameOver;
        }

        if (restartButton != null)
        {
            restartButton.onClick.AddListener(OnRestartClicked);
        }

        HideGameOver();
        UpdateHighScoreUI();
    }

    void UpdateScoreUI(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = "分数: " + score.ToString();
        }
        
        UpdateHighScoreUI();
    }

    void UpdateTimeUI(float time)
    {
        if (timeText != null)
        {
            int seconds = Mathf.CeilToInt(time);
            timeText.text = "时间: " + seconds.ToString();
            
            if (seconds <= 10)
            {
                timeText.color = Color.red;
            }
            else
            {
                timeText.color = Color.white;
            }
        }
    }

    void UpdateHighScoreUI()
    {
        if (highScoreText != null && GameManager.Instance != null)
        {
            highScoreText.text = "最高分: " + GameManager.Instance.HighScore.ToString();
        }
    }

    void ShowGameOver()
    {
        if (inGamePanel != null)
        {
            inGamePanel.SetActive(false);
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        if (finalScoreText != null && GameManager.Instance != null)
        {
            finalScoreText.text = "最终分数: " + GameManager.Instance.Score.ToString();
        }

        if (finalHighScoreText != null && GameManager.Instance != null)
        {
            finalHighScoreText.text = "最高分: " + GameManager.Instance.HighScore.ToString();
        }
    }

    void HideGameOver()
    {
        if (inGamePanel != null)
        {
            inGamePanel.SetActive(true);
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
    }

    void OnRestartClicked()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartGame();
        }
        
        HideGameOver();
        
        if (timeText != null)
        {
            timeText.color = Color.white;
        }
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnScoreChanged -= UpdateScoreUI;
            GameManager.Instance.OnTimeChanged -= UpdateTimeUI;
            GameManager.Instance.OnGameEnd -= ShowGameOver;
        }
    }
}
