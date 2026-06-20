using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static EnumHandler;

/// <summary>
/// Owns the combat turn order (initiative). Every character - the player included -
/// gets its own slot, sorted by Speed. Turns advance one entity at a time.
/// Bridges to the existing GameManager.PlayerTurn / NPCTurn events so TileMap still
/// enables/disables player input the way it does today.
/// </summary>
public class CombatManager : MonoBehaviour
{
    public static CombatManager Instance;

    // HUD / gameplay events
    public static Action<Character> OnTurnStarted;   // whose turn just began
    public static Action OnTurnOrderChanged;         // list contents/highlight changed
    public static Action<int> OnRoundChanged;        // a new round started
    public static Action OnCombatEnded;              // combat finished (win/lose/escape)

    [Header("Pacing")]
    [SerializeField] private float _enemyTurnDelay = 0.4f;

    [Header("Auto Start")]
    [Tooltip("Begin combat automatically once the player has joined. Turn off to call BeginCombat() yourself.")]
    [SerializeField] private bool _autoStart = true;

    private readonly List<Character> _turnOrder = new List<Character>();
    private int _currentIndex = -1;
    private int _round;
    private bool _inCombat;

    public IReadOnlyList<Character> TurnOrder => _turnOrder;
    public Character CurrentActor =>
        (_currentIndex >= 0 && _currentIndex < _turnOrder.Count) ? _turnOrder[_currentIndex] : null;
    public int Round => _round;
    public bool InCombat => _inCombat;

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        GameManager.OnCharacterJoin += HandleCharacterJoin;
        GameManager.OnCharacterDie += HandleCharacterDie;
    }

    private void OnDisable()
    {
        GameManager.OnCharacterJoin -= HandleCharacterJoin;
        GameManager.OnCharacterDie -= HandleCharacterDie;
    }

    private IEnumerator Start()
    {
        if (!_autoStart) yield break;

        // Wait until the player is registered and at least one character has joined.
        while (PlayerManager.Instance == null || PlayerManager.Instance.PlayerCharacter == null)
            yield return null;
        yield return null; // give enemies a frame to register via Start()

        BeginCombat();
    }

    #region Turn Order

    public void BeginCombat()
    {
        BuildTurnOrder();
        if (_turnOrder.Count == 0) return;

        _inCombat = true;
        _round = 0;
        _currentIndex = -1;
        AdvanceTurn();
    }

    private void BuildTurnOrder()
    {
        _turnOrder.Clear();
        foreach (Character c in GameManager.Instance.Characters)
        {
            if (c != null && c.gameObject.activeInHierarchy)
                _turnOrder.Add(c);
        }

        // Highest Speed acts first. List.Sort isn't stable, but ties are cosmetic here.
        _turnOrder.Sort((a, b) => b.Initiative.CompareTo(a.Initiative));
        OnTurnOrderChanged?.Invoke();
    }

    /// <summary>Called by the current actor when it has finished its turn.</summary>
    public void EndTurn()
    {
        if (!_inCombat) return;

        Character actor = CurrentActor;
        if (actor != null) actor.TickStatuses();

        AdvanceTurn();
    }

    private void AdvanceTurn()
    {
        if (!_inCombat) return;

        if (_turnOrder.Count == 0)
        {
            EndCombat(false);
            return;
        }

        _currentIndex++;
        if (_currentIndex >= _turnOrder.Count)
        {
            _currentIndex = 0;
            _round++;
            OnRoundChanged?.Invoke(_round);
        }

        Character actor = _turnOrder[_currentIndex];
        if (actor == null || !actor.gameObject.activeInHierarchy)
        {
            AdvanceTurn(); // skip dead / inactive
            return;
        }

        OnTurnStarted?.Invoke(actor);
        OnTurnOrderChanged?.Invoke();
        StartTurnFor(actor);
    }

    private void StartTurnFor(Character actor)
    {
        // A stunned actor loses its turn (status ticks down in EndTurn).
        if (actor.HasStatus(StatusType.Stun))
        {
            StartCoroutine(SkipTurn());
            return;
        }

        if (actor is Player)
        {
            GameManager.PlayerTurn?.Invoke();      // TileMap enables input
        }
        else if (actor is BaseEnemy enemy)
        {
            GameManager.NPCTurn?.Invoke();          // TileMap disables input
            StartCoroutine(RunEnemyTurn(enemy));
        }
    }

    private IEnumerator SkipTurn()
    {
        yield return new WaitForSeconds(_enemyTurnDelay);
        EndTurn();
    }

    private IEnumerator RunEnemyTurn(BaseEnemy enemy)
    {
        yield return new WaitForSeconds(_enemyTurnDelay);
        enemy.TakeTurn(); // enemy calls EndTurn() when its action resolves
    }

    #endregion

    #region Combat End

    /// <summary>End combat. <paramref name="playerEscaped"/> is true when the player fled.</summary>
    public void EndCombat(bool playerEscaped)
    {
        if (!_inCombat) return;
        _inCombat = false;
        _currentIndex = -1;

        OnCombatEnded?.Invoke();
        OnTurnOrderChanged?.Invoke();

        // Hand control back to the player (re-enables input via TileMap).
        if (playerEscaped)
            GameManager.PlayerTurn?.Invoke();
    }

    #endregion

    #region Character bookkeeping

    private void HandleCharacterJoin(Character c)
    {
        if (_inCombat && !_turnOrder.Contains(c))
            BuildTurnOrder();
    }

    private void HandleCharacterDie(Character c)
    {
        int idx = _turnOrder.IndexOf(c);
        if (idx >= 0)
        {
            _turnOrder.RemoveAt(idx);
            if (idx <= _currentIndex) _currentIndex--;
            OnTurnOrderChanged?.Invoke();
        }

        if (!_inCombat) return;

        // Win / lose detection.
        if (c is Player)
        {
            EndCombat(false);
            return;
        }

        bool anyEnemies = false;
        foreach (Character other in _turnOrder)
        {
            if (other is BaseEnemy) { anyEnemies = true; break; }
        }
        if (!anyEnemies) EndCombat(false);
    }

    #endregion
}
