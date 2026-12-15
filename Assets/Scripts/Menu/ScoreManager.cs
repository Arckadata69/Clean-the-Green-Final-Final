using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct LeaderboardEntry
{
    public string label;
    public int totalScore;
    public int pickupScore;
    public int sortingScore;
    public int multiplierBonus;
    public int wrongDisposalPenalty;
    public string timestamp;
}

[Serializable]
public struct RunSummary
{
    public int totalScore;
    public int pickupScore;
    public int sortingScore;
    public int multiplierBonus;
    public int wrongDisposalPenalty;
    public int bestScore;
    public bool isNewBest;
}

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    public static event Action OnScoreChanged;

    const string BestScoreKey = "ScoreManager_BestScore";
    const string LeaderboardJsonKey = "ScoreManager_Leaderboard_V1";

    [Header("Point Values")]
    [SerializeField] int basePickupPoints = 10;
    [SerializeField] int collectiblePickupPoints = 50;
    [SerializeField] int baseSortingPoints = 25;
    [SerializeField] int wrongDisposalPenaltyPoints = 15;
    [SerializeField] int bonusPerMultiplierStep = 10;

    [Header("Multiplier")]
    [Min(1f)]
    [SerializeField] float currentMultiplier = 1f;

    [Header("Leaderboard")]
    [Min(1)]
    [SerializeField] int maxLeaderboardEntries = 10;

    public int PickupScore { get; private set; }
    public int SortingScore { get; private set; }
    public int MultiplierBonus { get; private set; }
    public int WrongDisposalPenalty { get; private set; }
    public float CurrentMultiplier => currentMultiplier;

    public int TotalScore => Mathf.Max(0, PickupScore + SortingScore + MultiplierBonus - WrongDisposalPenalty);
    public int BestScore => PlayerPrefs.GetInt(BestScoreKey, 0);

    readonly List<LeaderboardEntry> leaderboard = new List<LeaderboardEntry>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadLeaderboard();
    }

    public void StartNewRun(float startingMultiplier = 1f)
    {
        PickupScore = 0;
        SortingScore = 0;
        MultiplierBonus = 0;
        WrongDisposalPenalty = 0;
        currentMultiplier = Mathf.Max(1f, startingMultiplier);
        OnScoreChanged?.Invoke();
    }

    public void SetMultiplier(float multiplier)
    {
        currentMultiplier = Mathf.Max(1f, multiplier);
        OnScoreChanged?.Invoke();
    }

    public void AddPickupScore(bool isCollectible = false, int customBasePoints = -1)
    {
        int rawBase = customBasePoints >= 0
            ? customBasePoints
            : (isCollectible ? collectiblePickupPoints : basePickupPoints);

        int scaledPoints = Mathf.RoundToInt(rawBase * currentMultiplier);
        int bonusOnly = Mathf.Max(0, scaledPoints - rawBase);

        PickupScore += scaledPoints;
        MultiplierBonus += bonusOnly;
        OnScoreChanged?.Invoke();
    }

    public void AddSortingScore(int customBasePoints = -1)
    {
        int rawBase = customBasePoints >= 0 ? customBasePoints : baseSortingPoints;
        int scaledPoints = Mathf.RoundToInt(rawBase * currentMultiplier);
        int bonusOnly = Mathf.Max(0, scaledPoints - rawBase);

        SortingScore += scaledPoints;
        MultiplierBonus += bonusOnly;
        OnScoreChanged?.Invoke();
    }

    public void AddMultiplierBonus(int flatBonusPoints)
    {
        if (flatBonusPoints <= 0) return;
        MultiplierBonus += flatBonusPoints;
        OnScoreChanged?.Invoke();
    }

    public void AwardMultiplierStepBonus(int steps = 1)
    {
        if (steps <= 0) return;
        MultiplierBonus += steps * bonusPerMultiplierStep;
        OnScoreChanged?.Invoke();
    }

    public void RecordWrongDisposal(int customPenalty = -1)
    {
        int penalty = customPenalty >= 0 ? Mathf.Abs(customPenalty) : Mathf.Abs(wrongDisposalPenaltyPoints);
        WrongDisposalPenalty += penalty;
        OnScoreChanged?.Invoke();
    }

    public RunSummary GetCurrentSummary()
    {
        int total = TotalScore;
        int prevBest = BestScore;
        return new RunSummary
        {
            totalScore = total,
            pickupScore = PickupScore,
            sortingScore = SortingScore,
            multiplierBonus = MultiplierBonus,
            wrongDisposalPenalty = WrongDisposalPenalty,
            bestScore = Mathf.Max(prevBest, total),
            isNewBest = total > prevBest
        };
    }

    public RunSummary FinishGameAndRecord(string playerOrRunLabel = "Player")
    {
        int finalTotal = TotalScore;
        int previousBest = BestScore;
        bool isNewBest = finalTotal > previousBest;

        if (isNewBest)
        {
            PlayerPrefs.SetInt(BestScoreKey, finalTotal);
        }

        var entry = new LeaderboardEntry
        {
            label = string.IsNullOrWhiteSpace(playerOrRunLabel) ? "Player" : playerOrRunLabel,
            totalScore = finalTotal,
            pickupScore = PickupScore,
            sortingScore = SortingScore,
            multiplierBonus = MultiplierBonus,
            wrongDisposalPenalty = WrongDisposalPenalty,
            timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
        };

        leaderboard.Add(entry);
        leaderboard.Sort((a, b) => b.totalScore.CompareTo(a.totalScore));
        if (leaderboard.Count > maxLeaderboardEntries)
        {
            leaderboard.RemoveRange(maxLeaderboardEntries, leaderboard.Count - maxLeaderboardEntries);
        }

        SaveLeaderboard();
        PlayerPrefs.Save();

        return new RunSummary
        {
            totalScore = finalTotal,
            pickupScore = PickupScore,
            sortingScore = SortingScore,
            multiplierBonus = MultiplierBonus,
            wrongDisposalPenalty = WrongDisposalPenalty,
            bestScore = BestScore,
            isNewBest = isNewBest
        };
    }

    public List<LeaderboardEntry> GetLeaderboardTopScores()
    {
        leaderboard.Sort((a, b) => b.totalScore.CompareTo(a.totalScore));
        return new List<LeaderboardEntry>(leaderboard);
    }

    public LeaderboardEntry GetBestEntry()
    {
        if (leaderboard.Count == 0)
            return default;

        leaderboard.Sort((a, b) => b.totalScore.CompareTo(a.totalScore));
        return leaderboard[0];
    }

    public void ClearLeaderboard()
    {
        leaderboard.Clear();
        PlayerPrefs.DeleteKey(LeaderboardJsonKey);
        PlayerPrefs.DeleteKey(BestScoreKey);
        PlayerPrefs.Save();
        OnScoreChanged?.Invoke();
    }

    void SaveLeaderboard()
    {
        var wrapper = new LeaderboardWrapper { entries = leaderboard };
        string json = JsonUtility.ToJson(wrapper);
        PlayerPrefs.SetString(LeaderboardJsonKey, json);
    }

    void LoadLeaderboard()
    {
        leaderboard.Clear();
        string json = PlayerPrefs.GetString(LeaderboardJsonKey, string.Empty);
        if (string.IsNullOrEmpty(json)) return;

        try
        {
            var wrapper = JsonUtility.FromJson<LeaderboardWrapper>(json);
            if (wrapper != null && wrapper.entries != null)
            {
                leaderboard.AddRange(wrapper.entries);
                leaderboard.Sort((a, b) => b.totalScore.CompareTo(a.totalScore));
            }
        }
        catch
        {
            leaderboard.Clear();
        }
    }

    [Serializable]
    class LeaderboardWrapper
    {
        public List<LeaderboardEntry> entries = new List<LeaderboardEntry>();
    }
}