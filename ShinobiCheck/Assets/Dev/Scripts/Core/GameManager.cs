using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.VisualScripting;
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
        SetState(GameState.Start);
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<IGameStateService>();
        //EventBus.Unregister<Character>(CHARACTER_JOIN, AddCharacter);
        //EventBus.Unregister<Character>(CHARACTER_DIE, RemoveCharacter);
    }

    public void SetState(GameState state)
    {
        CurrentGameState = state;
        EventBus.Trigger(GAME_STATE_CHANGED, state);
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
