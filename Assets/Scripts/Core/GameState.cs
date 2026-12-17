using System;

[Serializable]
public class GameState
{
    public int currentWave = 1;
    public int maxNormalWaves = 10; // 暫定
    public bool isEndlessMode = false;

    public GamePhase currentPhase = GamePhase.Strategy;
    public double cash = 1000.0; // 仮の初期資金
    public float baseHp = 100f;  // 仮の初期HP
    public float baseMaxHp = 100f;

    public int nextId = 1;       // 一意のID発行用

    // 一意のIDを払い出す
    public int IssueNextId()
    {
        return nextId++;
    }
}