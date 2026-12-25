using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;
using static Constants;

public class Player : Character
{
    private PlayerProgress _progress;

    [SerializeField] private BrotherId _brother;
    [SerializeField] private Transform _centerBody;
    [SerializeField] private int _radarRadius;
    [SerializeField] private MaskPositionUpdater _maskPositionUpdater;

    private bool      _isMoving;
    private bool      _hasStruck, _startedBattle;   // this move's strike, so it lands only once
    private Character _enemy;

    public bool      IsMoving     => _isMoving;
    public BrotherId Brother { get => _brother; set => _brother = value; }
    public PlayerProgress Progress => _progress;
    public Transform Center       => _centerBody;
    public int RadarRadius  { get => _radarRadius;        set => SetRadius(value); }

    protected override void Start()
    {
        if (_initialized) return;          // spawned by LevelLoader; Wire() already ran
        Wire();
        base.Start();
    }

    public override void Initialize(CharacterSO data, Vector2Int startCell)
    {
        Wire();                            // must precede SetData — it needs the mask updater
        base.Initialize(data, startCell);
    }

    // Scene-independent wiring, shared by the hand-placed and spawned paths.
    private void Wire()
    {
        _maskPositionUpdater = GetComponent<MaskPositionUpdater>();
        EventBus.Register<Player>(PARTY_ACTIVE_CHANGED, OnActiveBrotherChanged);

        // Camera and HUD follow the party's active brother, not whoever spawned
        // last. Registering the first brother announces him.
        var party = ServiceLocator.Get<IPartyService>();
        if (_maskPositionUpdater) _maskPositionUpdater.Center = party.Focus;
        party.Register(this);
        OnActiveBrotherChanged(party.Active);
    }

    // The fog hole is drawn from one global position, so only the brother in control may set it.
    private void OnActiveBrotherChanged(Player active)
    {
        if (_maskPositionUpdater) _maskPositionUpdater.enabled = active == this;
    }

    private void OnDestroy()
    {
        EventBus.Unregister<Player>(PARTY_ACTIVE_CHANGED, OnActiveBrotherChanged);
    }

    protected override void SetData()
    {
        if (_characterData is not PlayerSO start) return;
        _progress  ??= new PlayerProgress(start);
        _radarRadius = _progress.radarRadius;
        base.SetData();
        foreach (var skill in _progress.skills)
            if (skill.effect) skill.effect.Apply(this);
    }

    public void AddXP(int amount)
    {
        if (!_progress.AddXp(amount)) return;
        SetData();                              // only the brother who earned it
        EventBus.Trigger(PLAYER_LEVELED_UP);
    }

    private void SetRadius(int range)
    {
        _radarRadius = range;
        _maskPositionUpdater.Radius = _radarRadius;
    }

    public void Rebuild() => SetData();

    public void ActivateMoveableSkils()
    {
        if (!CanAfford(1)) return;         // out of energy: no tiles to offer

        // An empty effect slot is not a plain null in the editor and can pass the type test alone.
        foreach (var skill in _progress.skills)
            if (skill.effect && skill.effect is MobilityEffectSO mobility)
                mobility.Apply(this);
    }

    protected override void SetMoveable(List<GridTile> tiles)
    {
        _moveableTile.Clear();
        foreach (var tile in tiles)
        {
            _moveableTile.Add(tile);
            tile.SetMat(TileType.Active);
        }
    }

    public override void MoveTo(GridTile tile)
    {
        if (_isMoving || !UseEnergy(-1)) return;

        _isMoving     = true;
        _hasStruck    = _startedBattle = false;
        _currentTile  = tile;
        _characterPos = new Vector2Int(tile.TilePosition.X, tile.TilePosition.Y);
        RotateTowards();
        SetAnimation();
    }

    protected override void SetAnimation()
    {
        if (_currentTile.CharacterTile is BaseEnemy)
            _animationHandler.PlayAnimation("Attack");
        else if (_currentTile.JumpingOver)
            _animationHandler.PlayAnimation("JumpOver");
        else
            _animationHandler.PlayAnimation("Roll");
    }

    public void MoveToTile(float duration)
    {
        transform.DOMove(_currentTile.transform.position, duration)
            .OnComplete(ReachedDestination);
    }

    /// <returns>True when this attack started a battle and combat now owns the turn.</returns>
    public bool Attack()
    {
        // Called by the attack animation and again on landing: the second call only reports.
        if (_hasStruck) return _startedBattle;
        if (!_currentTile) return false;
        if (_currentTile.CharacterTile is not BaseEnemy enemy) return false;
        if (!enemy.gameObject.activeInHierarchy) return false;   // already down

        _hasStruck = true;

        // Ask BEFORE the blow lands: a dead enemy can no longer see anyone, and
        // the question is whether you were concealed when you struck.
        bool  spotted  = IsSpotted();
        float hpBefore = enemy.CurrentHP;
        ApplyDamage(enemy);

        Debug.Log($"[Attack] {enemy.name}: HP {hpBefore} -> {enemy.CurrentHP} (dmg {_damage}) | " +
                  $"active={enemy.gameObject.activeInHierarchy} spotted={spotted}");

        if (!enemy.gameObject.activeInHierarchy)
        {
            Debug.Log("[Attack] Killed — nobody left to raise the alarm.");
            return false;
        }

        if (!spotted)
        {
            // Struck from concealment and he lived: he is hurt, you are still
            // hidden. He will notice on his own next CheckSight and come for you.
            Debug.Log($"[Attack] Struck {enemy.name} unseen — no battle yet.");
            return false;
        }

        Debug.Log("[Attack] Seen and he survived — entering battle.");
        _startedBattle = true;
        ServiceLocator.Get<ICombatService>().StartCombat(this, enemy);
        return true;
    }

    /// <summary>True when any living enemy currently has eyes on this brother.</summary>
    public bool IsSpotted()
    {
        if (!ServiceLocator.TryGet<ICharacterService>(out var characters)) return true;

        foreach (BaseEnemy enemy in characters.Enemies)
        {
            if (!enemy || !enemy.gameObject.activeInHierarchy) continue;
            if (enemy.Sees(this)) return true;
        }
        return false;
    }

    public override void ApplyDamage(Character character)
    {
        if (!character) return;
        character.TakeDamage(_damage);
    }

    public override void TakeDamage(float damage)
    {
        _currentHp -= damage;
        SetUIRatio();
        if (_currentHp <= 0) { _currentHp = 0; Death(); }
    }

    private void ReachedDestination()
    {
        _isMoving = false;

        // Attack() used to call back into this method, and this method calls
        // Attack() — mutual recursion. On a kill the tile still referenced the
        // dead enemy, so the second pass hit him again, killed him again, and
        // recursed until the stack gave out.
        if (Attack()) return;                       // combat owns the turn now

        ServiceLocator.Get<IMapService>().SetBoard();
        ServiceLocator.Get<ITurnService>().EndPlayerPhaseIfExhausted();
    }

    protected override void SetCharacterPos(GridTile tile)
    {
        base.SetCharacterPos(tile);
        if (_progress != null)
            ServiceLocator.Get<IMapService>().RefreshVisibility();
    }

    public void UpdateVisible()
    {
        if (!_currentTile) return;
        if (!ServiceLocator.TryGet<IMapService>(out var map)) return;
        map.RefreshVisibility();
    }
}