using System;
using System.Collections.Generic;
using UnityEngine;
using static Constants;

public class GameManager : MonoBehaviour, IGameStateService
{
    public TileMap Map { get; set; }
    public TileMap TileMap { get; set; }
    public GameState CurrentGameState { get; private set; }
    public UIHandler UI { get => _uiHandler; set => _uiHandler = value; }
    public List<Character> Characters => _characters;

    [SerializeField] private List<Character> _characters = new();
    [SerializeField] private UIHandler _uiHandler;


    private void Awake()
    {
        ServiceLocator.Register<IGameStateService>(this);
        _characters.Clear();
        EventBus.Register<Character>(CHARACTER_JOIN, AddCharacter);
        EventBus.Register<Character>(CHARACTER_DIE, RemoveCharacter);
        EventBus.Register(MAP_READY, OnMapReady);
        SetState(GameState.Start);
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<IGameStateService>();
        EventBus.Unregister<Character>(CHARACTER_JOIN, AddCharacter);
        EventBus.Unregister<Character>(CHARACTER_DIE, RemoveCharacter);
        EventBus.Unregister(MAP_READY, OnMapReady);
    }

    public void SetState(GameState state)
    {
        CurrentGameState = state;
        EventBus.Trigger(GAME_STATE_CHANGED, state);
    }
    
    private void OnMapReady()
    {
        SetState(GameState.Play);
        EventBus.Trigger(GAME_PLAYER_TURN); 
    }

    private void AddCharacter(Character character)
    {
        if (!_characters.Contains(character))
            _characters.Add(character);
    }

    private void RemoveCharacter(Character character)
    {
        if (!_characters.Contains(character)) return;
        _characters.Remove(character);
        character.gameObject.SetActive(false);
    }
}