using UnityEngine;
using System;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public int Score { get; private set; }
    public int HighScore { get; private set; }
    public float GameTime { get; private set; }
    public bool IsGameActive { get; private set; }

    public float gameDuration = 60f;
    public event Action<int> OnScoreChanged;
    public event Action<float> OnTimeChanged;
    public event Action OnGameEnd;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        LoadHighScore();
    }

    void Start()
    {
        StartGame();
    }

    void Update()
    {
        if (IsGameActive)
        {
            GameTime -= Time.deltaTime;
            
            if (GameTime <= 0)
            {
                GameTime = 0;
                EndGame();
            }
            
            OnTimeChanged?.Invoke(GameTime);
        }
    }

    public void StartGame()
    {
        Score = 0;
        GameTime = gameDuration;
        IsGameActive = true;
        
        OnScoreChanged?.Invoke(Score);
        OnTimeChanged?.Invoke(GameTime);
    }

    public void EndGame()
    {
        IsGameActive = false;
        
        if (Score > HighScore)
        {
            HighScore = Score;
            SaveHighScore();
        }
        
        OnGameEnd?.Invoke();
    }

    public void AddScore(int points)
    {
        if (!IsGameActive) return;
        
        Score += points;
        OnScoreChanged?.Invoke(Score);
    }

    public void ResetScore()
    {
        Score = 0;
        OnScoreChanged?.Invoke(Score);
    }

    void SaveHighScore()
    {
        PlayerPrefs.SetInt("HighScore", HighScore);
        PlayerPrefs.Save();
    }

    void LoadHighScore()
    {
        if (PlayerPrefs.HasKey("HighScore"))
        {
            HighScore = PlayerPrefs.GetInt("HighScore");
        }
        else
        {
            HighScore = 0;
        }
    }

    public void RestartGame()
    {
        StartGame();
    }
}
