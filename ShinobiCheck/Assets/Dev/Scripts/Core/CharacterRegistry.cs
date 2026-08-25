using System.Collections.Generic;
using UnityEngine;
using static Constants;

/// <summary>
/// Tracks every character on the board. Previously part of GameManager.
///
/// Note it does NOT deactivate GameObjects on death — that is the character's
/// own business. The registry only stops tracking.
/// </summary>
public class CharacterRegistry : MonoBehaviour, ICharacterService
{
    [SerializeField] private List<Character> _all = new();

    private readonly List<BaseEnemy> _enemies  = new();
    private readonly List<Player>    _brothers = new();

    public IReadOnlyList<Character> All      => _all;
    public IReadOnlyList<BaseEnemy> Enemies  => _enemies;
    public IReadOnlyList<Player>    Brothers => _brothers;

    public bool AnyEnemyAlive   => _enemies.Count  > 0;
    public bool AnyBrotherAlive => _brothers.Count > 0;

    private void Awake()
    {
        ServiceLocator.Register<ICharacterService>(this);
        _all.Clear();
        _enemies.Clear();
        _brothers.Clear();

        EventBus.Register<Character>(CHARACTER_JOIN, Add);
        EventBus.Register<Character>(CHARACTER_DIE,  Remove);
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<ICharacterService>();
        EventBus.Unregister<Character>(CHARACTER_JOIN, Add);
        EventBus.Unregister<Character>(CHARACTER_DIE,  Remove);
    }

    private void Add(Character character)
    {
        if (!character || _all.Contains(character)) return;
        _all.Add(character);

        if (character is BaseEnemy enemy)   _enemies.Add(enemy);
        else if (character is Player hero)  _brothers.Add(hero);
    }

    private void Remove(Character character)
    {
        if (!character || !_all.Remove(character)) return;

        if (character is BaseEnemy enemy)   _enemies.Remove(enemy);
        else if (character is Player hero)  _brothers.Remove(hero);
    }
}
