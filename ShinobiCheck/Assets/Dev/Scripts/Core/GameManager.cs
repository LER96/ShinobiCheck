using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public GameState CurrentGameState { get; private set; }

    //Events
    public static Action OnPlayerLeveledUp;
    public static Action OnSkillChanged;
    public static Action PlayerTurn;
    public static Action NPCTurn;

    public static Action<Character> OnCharacterJoin;
    public static Action<Character> OnCharacterDie;

    public static event Action<GameState> OnGameStateChanged;


    [SerializeField] private List<Character> _characters = new List<Character>();
    [SerializeField] private TileMap _map;
    [SerializeField] private UIHandler _uiHandler;

    public UIHandler UI{get=> _uiHandler; set=> _uiHandler = value; }
    public TileMap Map { get=> _map; set=> _map = value; }
    public List<Character> Characters=> _characters;

    private void Awake()
    {
        Instance = this;
        OnCharacterJoin += AddCharacter;
        OnCharacterDie += RemoveCharacter;
        SetState(GameState.Start);
        _characters.Clear();
    }

    public void SetState(GameState state)
    {
        CurrentGameState = state;
        OnGameStateChanged?.Invoke(state);
    }


    private void AddCharacter(Character character)
    {
        if(_characters.Contains(character)) return;
        _characters.Add(character);
    }

    private void RemoveCharacter(Character character)
    {
        if (!_characters.Contains(character)) return;
        _characters.Remove(character);
        character.gameObject.SetActive(false);
    }

}
