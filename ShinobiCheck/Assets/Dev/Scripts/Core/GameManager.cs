using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public GameState CurrentGameState { get; private set; }

    public static event Action<GameState> OnGameStateChanged;

    private void Awake()
    {
        Instance = this;
        SetState(GameState.Start);
    }

    public void SetState(GameState state)
    {
        CurrentGameState = state;
        OnGameStateChanged?.Invoke(state);
    }
}
