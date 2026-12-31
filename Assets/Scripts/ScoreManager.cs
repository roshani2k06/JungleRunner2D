using UnityEngine;

public sealed class ScoreManager : MonoBehaviour
{
    private const string SaveKey = "JungleRun2D.Polished.Best";
    public int Coins { get; private set; }
    public int Bonus { get; private set; }
    public int Best => PlayerPrefs.GetInt(SaveKey, 0);
    public bool HasKey { get; private set; }
    public int Total(float distance) => Mathf.FloorToInt(distance) + Coins * 10 + Bonus;
    public void ResetScore()
    {
        Coins = Bonus = 0;
        HasKey = false;
    }
    public void AddCoin() => Coins++;
    public void AddBonus(int value) => Bonus += value;
    public void AddKey() => HasKey = true;
    public bool OpenChest()
    {
        if (!HasKey) return false;
        HasKey = false;
        AddBonus(150);
        return true;
    }
    public void SaveBest(float distance)
    {
        int total = Total(distance);
        if (total <= Best) return;
        PlayerPrefs.SetInt(SaveKey, total);
        PlayerPrefs.Save();
    }
}
