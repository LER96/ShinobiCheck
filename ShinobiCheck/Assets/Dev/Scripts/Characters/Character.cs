using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Constants;

public class Character : MonoBehaviour, IDamageable, IKillable, IMoveable
{
    [Header("Character Data")]
    [SerializeField] protected CharacterSO _characterData;
    [SerializeField] protected float _turnDelay;

    [Header("Character Visual")]
    [SerializeField] protected CharacterAnimationHandler _animationHandler;
    [SerializeField] protected GameObject _characterBody;

    protected Vector2Int _characterPos, _startPos;
    [SerializeField] protected float _currentHp, _maxHP;
    protected float _damage, _currentEnergy, _maxEnergy;

    protected List<Vector2Int> _moveableSteps = new();
    protected List<GridTile>   _moveableTile  = new();
    protected GridTile         _currentTile;

    public float   MaxEnergy  { get => _maxEnergy; set => SetEnergy(value); }
    public float   MaxHP      { get => _maxHP;     set { _maxHP = value; SetUIRatio(); } }
    public float   CurrentHP     => _currentHp;
    public float   CurrentEnergy => _currentEnergy;
    public float   HealthRatio => _maxHP > 0f ? _currentHp / _maxHP : 0f;
    public CharacterAnimationHandler AnimationHandler => _animationHandler;
    public GameObject  Body          => _characterBody;
    public CharacterSO Data          => _characterData;
    public string      DisplayName   => _characterData && !string.IsNullOrEmpty(_characterData.DisplayName) ? _characterData.DisplayName : name;
    public Vector2Int  StartPosition { get => _startPos;      set => SetStart(value); }
    public Vector2Int  CharacterPosition => _characterPos;
    public List<Vector2Int> MoveableSteps => _moveableSteps;
    public List<GridTile>   MoveTiles { get => _moveableTile; set => SetMoveable(value); }
    public GridTile CharacterTile     { get => _currentTile;  set => SetCharacterPos(value); }
    public Position PlayerPos => _currentTile.TilePosition;

    protected virtual void OnEnable()  { }
    protected virtual void OnDisable() { }

    // True once LevelLoader has injected this character's data. Hand-placed
    // characters left in a scene still self-register from Start(); spawned
    // ones are already configured by then and must not do it twice.
    protected bool _initialized;

    public bool IsInitialized => _initialized;

    /// <summary>
    /// Spawn-time entry point. LevelLoader calls this immediately after
    /// Instantiate — before Start() runs — so the character is fully
    /// configured and on the grid the moment it joins the game.
    /// </summary>
    public virtual void Initialize(CharacterSO data, Vector2Int startCell)
    {
        _characterData = data;
        _initialized   = true;
        SetStart(startCell);
        SetData();
        EventBus.Trigger(CHARACTER_JOIN, this);
    }

    protected virtual void Start()
    {
        if (_initialized) return;          // LevelLoader already did this
        EventBus.Trigger(CHARACTER_JOIN, this);
        SetData();
    }

    protected void SetStart(Vector2Int pos)
    {
        _startPos     = pos;
        _characterPos = pos;
    }

    protected void SetEnergy(float value)
    {
        _maxEnergy     = value;
        _currentEnergy = _maxEnergy;
        SetUIRatio();
    }

    // Announce, don't push. This used to write straight into the single shared
    // HP/energy bar from the BASE class, so every enemy that took damage
    // redrew the player's HUD. The HUD now listens and ignores anyone it is
    // not bound to.
    protected virtual void SetUIRatio() => EventBus.Trigger(CHARACTER_STATS_CHANGED, this);

    protected virtual void SetData()
    {
        if (_animationHandler) _animationHandler.Character = this;

        _maxHP         = _characterData.Stats.HP; 
        _currentHp     = _maxHP;
        _maxEnergy     = _characterData.Stats.Energy;
        _currentEnergy = _maxEnergy;
        _damage        = _characterData.Stats.BaseDamage;

        Debug.Log($"[Init] {name}: HP {_maxHP}, Energy {_maxEnergy}, Damage {_damage} " +
                  $"(data='{_characterData.name}', stats='{_characterData.Stats?.name}')");

        _moveableSteps.Clear();
        foreach (var pos in _characterData.MoveablePositions)
            _moveableSteps.Add(pos);

        SetUIRatio();
    }

    protected virtual void SetCharacterPos(GridTile tile)
    {
        tile.CharacterTile = this;
        _currentTile       = tile;
        _currentTile.SetMat(TileType.Occupied);
        transform.position = _currentTile.transform.position;
    }

    protected virtual void SetAnimation()  { }
    protected virtual void SetMoveable(List<GridTile> tiles) { }

    protected virtual void RotateTowards()
    {
        Vector3 dir = _currentTile.transform.position - transform.position;
        float angle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        _characterBody.transform.DORotateQuaternion(Quaternion.Euler(0, angle, 0), 0.3f);
    }

    public bool IsDead => _isDead;
    private bool _isDead;

    public virtual void Death()
    {
        if (_isDead) return;              // a corpse cannot die twice
        _isDead = true;

        // Deactivate BEFORE broadcasting. Handlers of CHARACTER_DIE now include
        // TurnService, which can start a whole new player phase — SetBoard,
        // vision refresh, tile reassignment — re-entrantly from inside this call.
        // Broadcasting first meant all of that ran while the dead character still
        // reported activeInHierarchy == true, and every downstream check keys off
        // exactly that. The old GameManager deactivated during the dispatch, so
        // this window did not exist before the roster moved out of it.
        gameObject.SetActive(false);
        EventBus.Trigger(CHARACTER_DIE, this);
    }

    public bool CanAfford(float cost) => _currentEnergy >= cost;

    // Negative spends, positive restores.
    public virtual bool UseEnergy(float energy)
    {
        if (_currentEnergy + energy < 0) return false;   // can't afford it: nothing is spent
        _currentEnergy = Mathf.Min(_currentEnergy + energy, _maxEnergy);
        SetUIRatio();
        return true;
    }

    public virtual void TakeDamage(float damage)
    {
        if (_isDead) return;
        _currentHp -= damage;
        if (_currentHp <= 0) { _currentHp = 0; Death(); }
    }

    public virtual void MoveTo(GridTile tile) { }
    public virtual void ApplyDamage(Character character) => character.TakeDamage(_damage);
    protected virtual IEnumerator TurnDelay() { yield return new WaitForSeconds(_turnDelay); }

    #region Status Effects
    private readonly Dictionary<StatusType, int> _statuses = new();

    // Apply (or refresh) a status for a number of turns; longest duration wins.
    public void ApplyStatus(StatusType status, int turns)
    {
        if (status == StatusType.None || turns <= 0) return;
        if (_statuses.TryGetValue(status, out int current)) _statuses[status] = Mathf.Max(current, turns);
        else _statuses.Add(status, turns);
    }

    public bool HasStatus(StatusType status) => _statuses.TryGetValue(status, out int turns) && turns > 0;

    // Count every active status down by one (call once per the character's turn).
    public void TickStatuses()
    {
        if (_statuses.Count == 0) return;
        List<StatusType> keys = new(_statuses.Keys);
        foreach (StatusType key in keys)
        {
            _statuses[key]--;
            if (_statuses[key] <= 0) _statuses.Remove(key);
        }
    }
    #endregion
}