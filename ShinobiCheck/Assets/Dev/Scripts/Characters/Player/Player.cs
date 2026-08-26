using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine;
using static Constants;

public class Player : Character
{
    private PlayerSO _data;

    [SerializeField] private Transform _centerBody;
    [SerializeField] private int _radarRadius;
    [SerializeField] private int _xpToNextLevel;
    [SerializeField] private MaskPositionUpdater _maskPositionUpdater;

    private bool      _isMoving;
    private Character _enemy;
    private List<PlayerXpPerLevel> _xps = new();

    public bool      IsMoving     => _isMoving;
    public PlayerSO  PlayerData   => _data;
    public Transform Center       => _centerBody;
    public int RadarRadius  { get => _radarRadius;        set => SetRadius(value); }
    public int CurrentLevel { get => _data.currentLevel;  set => _data.currentLevel = value; }
    public int CurrentXP    { get => _data.currentXP;     set => _data.currentXP = value; }
    public int SkillPoints  { get => _data.SkillPoints;   set => _data.SkillPoints = value; }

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
        ServiceLocator.Get<IPartyService>().Register(this);   // party decides who is active
        EventBus.Register(PLAYER_LEVELED_UP, SetData);     // signal subscription — same method used to unregister
        _maskPositionUpdater = GetComponent<MaskPositionUpdater>();
        // Camera and HUD now follow the party's active brother, not whoever
        // spawned last — PartyService.Register announces the first one.
        
    }

    private void Update()
    {
        HandleTurnInput();
    }

    private void HandleTurnInput()
    {
        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
        {
            RequestPassTurn();
        }
    }

    // Public gateway method for BOTH the button click and the keybind
    public void RequestPassTurn()
    {
        if (_isMoving)
        {
            Debug.LogWarning("[Player] Cannot pass turn while moving!");
            return;
        }

        Debug.Log("[Player] Manually passing turn...");

        PassTurn();
    }

    private void OnDestroy()
    {
        EventBus.Unregister(PLAYER_LEVELED_UP, SetData);   // removes the exact handler registered in Start
    }

    protected override void SetData()
    {
        _data = (PlayerSO)_characterData;
        if (!_data) return;
        _xps           = _data.XpPerLevels;
        _xpToNextLevel = _xps[CurrentLevel - 1].xp;
        _radarRadius   = _data.RadarRadius;
        base.SetData();
        foreach (var skill in _data.SkillsCollected)
            if (skill.effect) skill.effect.Apply(this);
    }

    public void AddXP(int amount)
    {
        CurrentXP += amount;
        if (CurrentXP >= _xpToNextLevel) LevelUp();
    }

    private void SetRadius(int range)
    {
        _radarRadius = range;
        _maskPositionUpdater.Radius = _radarRadius;
    }

    private void LevelUp()
    {
        CurrentLevel++;
        CurrentXP -= _xpToNextLevel;
        SkillPoints++;
        EventBus.Trigger(PLAYER_LEVELED_UP);
    }

    public void Rebuild() => SetData();
    public void PassTurn() => StartCoroutine(TurnDelay());

    public void ActivateMoveableSkils()
    {
        foreach (var skill in _data.SkillsCollected)
            if (skill.effect is MobilityEffectSO mobility)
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
        if (UseEnergy(-1))
        {
            _isMoving     = true;
            _currentTile  = tile;
            _characterPos = new Vector2Int(tile.TilePosition.X, tile.TilePosition.Y);
            RotateTowards();
            SetAnimation();
        }
        else
        {
            _isMoving = false;
            PassTurn();
        }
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
        if (!_currentTile) return false;
        if (_currentTile.CharacterTile is not BaseEnemy enemy) return false;
        if (!enemy.gameObject.activeInHierarchy) return false;   // already down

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

        if (_currentEnergy == 0) PassTurn();
        else ServiceLocator.Get<IMapService>().SetBoard();
    }

    protected override void SetCharacterPos(GridTile tile)
    {
        base.SetCharacterPos(tile);
        if (_data != null)
            ServiceLocator.Get<IMapService>().RefreshVisibility();
    }

    public void UpdateVisible()
    {
        if (!_currentTile) return;
        if (!ServiceLocator.TryGet<IMapService>(out var map)) return;
        map.RefreshVisibility();
    }

    protected override IEnumerator TurnDelay()
    {
        yield return new WaitForSeconds(_turnDelay);
        UseEnergy(1);

        // TurnService decides what happens next; a character no longer
        // drives the round loop from inside its own coroutine.
        ServiceLocator.Get<ITurnService>()?.EndPlayerPhase();
    }
}