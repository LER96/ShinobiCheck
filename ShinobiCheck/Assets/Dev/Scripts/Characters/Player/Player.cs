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
    private int       _lastMovedRound;
    private float     _light;                       // radius of his circle of light, before Senses
    private int       _freeSteps;                   // left this round, from Swiftness
    private BaseEnemy _victim;                      // the enemy this move leaps over
    private List<DetectionForecast> _step;          // what this move does to every meter

    public bool      IsMoving     => _isMoving;
    public bool      MovedThisRound => _lastMovedRound == ServiceLocator.Get<ITurnService>().Round;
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
        if (_maskPositionUpdater) _light = _maskPositionUpdater.Radius;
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
        _progress  ??= ServiceLocator.Get<ICampaignService>().ProgressOf(start);
        _radarRadius = _progress.radarRadius;
        base.SetData();
        foreach (var skill in _progress.skills)
            if (skill.effect) skill.effect.Apply(this);

        // Stats come on top of whatever the skills set.
        _maxHP      += Stats.ExtraHealth;
        _currentHp   = _maxHP;
        MaxEnergy   += Stats.ExtraEnergy;
        if (_maskPositionUpdater) _maskPositionUpdater.Radius = _light + Stats.ExtraLight;
        _freeSteps   = Stats.FreeSteps;
        _animationHandler.Speed = Stats.SpeedFactor;
    }

    public BrotherStats Stats => _progress.stats;
    public float Damage => Data.Damage * Stats.DamageFactor;
    public int   FreeSteps => _freeSteps;
    /// <summary>Has he anything left to do on the map this round?</summary>
    public bool  CanAct => CanAfford(1) || _freeSteps > 0;

    public void BeginRound(int energy)
    {
        _freeSteps = Stats.FreeSteps;
        UseEnergy(energy + Stats.ExtraRecovery);
    }

    private void SetRadius(int range)
    {
        _radarRadius = range;
        _light = _radarRadius;
    }

    /// <summary>How much of an enemy's sight his Vision skills let him read.</summary>
    public SightLevel Sight
    {
        get
        {
            var best = SightLevel.None;
            foreach (var skill in _progress.skills)
                if (skill.effect && skill.effect is VisionEffectSO vision && vision.Level > best) best = vision.Level;
            return best;
        }
    }

    public void Rebuild() => SetData();

    public void ActivateMoveableSkils()
    {
        if (!CanAct) return;               // out of energy: no tiles to offer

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
        if (_isMoving) return;
        bool isStep = !tile.JumpTarget && tile.CharacterTile is not BaseEnemy;
        if (isStep && _freeSteps > 0) { _freeSteps--; SetUIRatio(); }
        else if (!UseEnergy(-1)) return;

        _step = ServiceLocator.Get<IDetectionService>().Forecast(this, tile);
        _lastMovedRound = ServiceLocator.Get<ITurnService>().Round;
        if (tile.CharacterTile is BaseEnemy opponent)
        {
            Challenge(opponent);
            return;
        }

        _isMoving     = true;
        _victim       = tile.JumpTarget;
        _currentTile  = tile;
        _characterPos = new Vector2Int(tile.TilePosition.X, tile.TilePosition.Y);
        RotateTowards();
        SetAnimation();
    }

    protected override void SetAnimation()
    {
        if (_victim)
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

    /// <summary>
    /// He can kill an enemy beside him who doesn't see him right now, even one who caught him
    /// earlier. One who just lost him in a fight is on his guard.
    /// </summary>
    public bool CanAssassinate(BaseEnemy enemy) =>
        !enemy.LostSight && !enemy.Sees(this);

    public bool IsCaughtBy(BaseEnemy enemy) => enemy.Awareness.Of(_brother) >= DetectionRulesSO.Caught;

    // The blade lands during the leap, on the attack animation's event. Landing calls it again in case that was missed.
    public void Attack()
    {
        if (!_victim) return;
        BaseEnemy victim = _victim;
        _victim = null;

        Debug.Log($"[Assassination] {name} -> {victim.name}");
        victim.TakeDamage(victim.IsStrong ? ServiceLocator.Get<IDetectionService>().Rules.DamageToStrong * Stats.DamageFactor : victim.CurrentHP);
    }

    // He has been seen, so there is no surprise left: the fight starts, and he strikes first.
    private void Challenge(BaseEnemy enemy)
    {
        ServiceLocator.Get<IDetectionService>().Apply(this, _step);
        ServiceLocator.Get<ICombatService>().StartCombat(this, enemy);
        ServiceLocator.Get<IMapService>().SetBoard();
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
        Attack();
        ServiceLocator.Get<IDetectionService>().Apply(this, _step);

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