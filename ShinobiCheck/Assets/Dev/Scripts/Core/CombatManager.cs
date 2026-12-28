// Inside Assets/Dev/Scripts/Core/CombatManager.cs
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using static Constants;

public class CombatManager : MonoBehaviour, ICombatService
{
    [Header("Presentation")]
    [SerializeField] private bool _faceOpponents = true;

    [Header("Defense")]
    [Tooltip("Seconds the player has to complete the deflect QTE (button sequence / quick button).")]
    [SerializeField] private float _defenseWindow = 3.0f;

    [Header("Escape (Stealth-based)")]
    [Tooltip("Base chance to escape with a plain run, before stealth.")]
    [SerializeField] [Range(0f, 1f)] private float _runBaseChance = 0.35f;
    [Tooltip("Extra escape chance per point of the player's Stealth stat.")]
    [SerializeField] private float _stealthEscapeScale = 0.05f;
    [Tooltip("Bonus escape chance added on top when a smoke bomb is thrown.")]
    [SerializeField] [Range(0f, 1f)] private float _smokeEscapeBonus = 0.4f;
    [SerializeField] [Range(0f, 1f)] private float _maxEscapeChance = 0.95f;

    [Header("Energy")]
    [Tooltip("Energy the fighting brother gets back at the start of each of his combat turns.")]
    [SerializeField] private int _energyPerCombatTurn = 1;

    private Player _player;
    [SerializeField] private List<BaseEnemy> _combatEnemies = new();
    private BaseEnemy _target;
    private bool _inCombat;
    private int  _round;                  // of this fight
    private bool _isPlayerTurn;
    private DefenseChoice _currentDefenseChoice;
    private bool _waitingForPlayerDefense;
    
    private bool _playerIsDodging;
    private bool _playerIsDeflecting;

    public List<BaseEnemy> CombatEnemies => _combatEnemies;
    public BaseEnemy Target => _target;
    public enum DefenseChoice { None, Block, DeflectSuccess, DeflectFailure }
    public bool InCombat => _inCombat;

    private void Awake()
    {
        ServiceLocator.Register<ICombatService>(this);
        EventBus.Register<Character>(CHARACTER_DIE, OnCharacterDied);
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<ICombatService>();
        EventBus.Unregister<Character>(CHARACTER_DIE, OnCharacterDied);
    }

    // The player can die inside the enemy phase or to an exploration ambush, so this
    // watches every death rather than only the ones combat deals out itself.
    private void OnCharacterDied(Character character)
    {
        // An enemy can die outside combat's own damage path — a counter, a
        // stealth strike, a second brother. Drop it from the roster either way.
        if (character is BaseEnemy)
        {
            if (!_inCombat) return;
            CleanDeadEnemies();
            if (_combatEnemies.Count == 0) EndCombat(CombatOutcome.EnemiesDefeated);
            return;
        }

        if (character is not Player fallen) return;

        // One brother can fall; the run ends only when both are down.
        //
        // Deliberately does NOT ask the party whether anyone is alive: PartyService
        // handles this same event, and Awake order between the two is undefined, so
        // the fallen brother may or may not have been removed yet. Excluding him
        // explicitly makes the answer the same either way.
        var party = ServiceLocator.Get<IPartyService>();
        bool anotherStanding = false;
        if (party != null)
        {
            foreach (Player brother in party.Brothers)
            {
                if (!brother || brother == fallen) continue;
                if (!brother.gameObject.activeInHierarchy) continue;
                anotherStanding = true;
                break;
            }
        }

        if (anotherStanding)
        {
            Debug.Log($"[Combat] {fallen.name} is down, but a brother is still standing.");
            if (_inCombat && fallen == _player) EndCombat(CombatOutcome.Escaped);
            return;
        }

        EndCombat(CombatOutcome.PlayerDefeated);
    }

    public void StartCombat(Character initiator, Character target)
    {
        if (_inCombat) return;

        // An enemy can still be holding line of sight on the frame the run ends; don't let
        // it drag a finished game back into a fight.
        var gameState = ServiceLocator.Get<IGameStateService>();
        if (gameState.CurrentGameState is GameState.GameOver or GameState.Win) return;

        _inCombat = true;
        _round    = 0;
        _combatEnemies.Clear();

        // Use the brother actually involved. This used to read the globally
        // "current" player, so an enemy ambushing the inactive brother started a
        // fight with the wrong one.
        _player = (initiator as Player) ?? (target as Player);
        if (!_player)
        {
            Debug.LogError("[Combat] StartCombat called with no Player on either side.");
            _inCombat = false;
            return;
        }
        ServiceLocator.Get<IPartyService>()?.ForceActive(_player);
        gameState.SetState(GameState.Battle);

        if (initiator is Player)
        {
            var enemy = (BaseEnemy)target;
            _combatEnemies.Add(enemy);
            FrameEnemy(enemy);
            NotifyTurnOrderChanged();
            EventBus.Trigger(COMBAT_STARTED);
            StartPlayerTurn();
        }
        else
        {
            var enemy = (BaseEnemy)initiator;
            _combatEnemies.Add(enemy);
            FrameEnemy(enemy);
            NotifyTurnOrderChanged();
            EventBus.Trigger(COMBAT_STARTED);
            StartEnemyTurnPhase();
        }
    }

    // The combat HUD shows the player plus every active enemy, in this order.
    public List<Character> BuildTurnOrder()
    {
        var order = new List<Character>();
        if (_player != null) order.Add(_player);
        foreach (var enemy in _combatEnemies)
            if (enemy && enemy.gameObject.activeInHierarchy) order.Add(enemy);
        return order;
    }

    private void NotifyTurnOrderChanged() => EventBus.Trigger(COMBAT_TURN_ORDER_CHANGED);

    // ─── COMBAT FRAMING ───────────────────────────────────────────────────────
    private void FrameEnemy(BaseEnemy enemy)
    {
        if (!enemy) return;
        EventBus.Trigger(COMBAT_FRAME_TARGET, enemy.transform);
        if (_faceOpponents) FaceEachOther(_player, enemy);
    }

    private void FaceEachOther(Character a, Character b)
    {
        if (!a || !b) return;
        FaceTowards(a.Body ? a.Body.transform : a.transform, b.transform.position);
        FaceTowards(b.Body ? b.Body.transform : b.transform, a.transform.position);
    }

    private void FaceTowards(Transform body, Vector3 worldTarget)
    {
        Vector3 dir = worldTarget - body.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        body.DORotateQuaternion(Quaternion.LookRotation(dir.normalized, Vector3.up), 0.3f);
    }

    // ─── PLAYER TURN ──────────────────────────────────────────────────────────
    private void StartPlayerTurn()
    {
        if (!_inCombat) return;
        _isPlayerTurn = true;
        _playerIsDodging = false;
        _playerIsDeflecting = false;
        _player.UseEnergy(_energyPerCombatTurn);
        Debug.Log("[Battle] Player Turn!");
        EventBus.Trigger(COMBAT_ACTIVE_COMBATANT, (Character)_player);

        // Keep last turn's target if he is still in the fight, and bring the camera back to him.
        AimAt(_combatEnemies.Contains(_target) ? _target : _combatEnemies[0]);
        BattleUIHandler.Instance.SetupPlayerTurnMenu(_player);
    }

    public void AimAt(BaseEnemy enemy)
    {
        if (!_isPlayerTurn || !_combatEnemies.Contains(enemy)) return;
        _target = enemy;
        FrameEnemy(enemy);
    }

    public void BlockAttack() => SetPlayerDefenseChoice(DefenseChoice.Block);

    public void SetPlayerDefenseChoice(DefenseChoice choice)
    {
        _currentDefenseChoice = choice;
        _waitingForPlayerDefense = false;
    }

    // ─── PLAYER COMBAT ACTIONS ────────────────────────────────────────────────

    public void ExecutePlayerCombatAction(SkillNodeSO skill, BaseEnemy targetEnemy)
    {
        if (!_isPlayerTurn || !targetEnemy) return;
        if (!_player.UseEnergy(-skill.staminaCost)) return;   // the only place an attack is paid for

        FrameEnemy(targetEnemy);
        Debug.Log($"[Battle] Player uses {skill.skillName} on {targetEnemy.name}");

        if (skill.effect != null)
            skill.effect.Apply(_player);

        // Per-weapon/skill damage: base damage scaled by the action's modifier.
        float damage = _player.Damage * Mathf.Max(0f, skill.combatDamageModifier);
        if (damage > 0f) BattleUIHandler.Instance.ShowHit(targetEnemy, damage);
        List<BaseEnemy> alsoHit = _combatEnemies.FindAll(e => e != targetEnemy);
        targetEnemy.TakeDamage(damage);
        for (int i = 0; i < skill.extraTargets && i < alsoHit.Count; i++) alsoHit[i].TakeDamage(damage);
        Debug.Log($"[Battle] {skill.skillName} dealt {damage} (x{skill.combatDamageModifier}).");
        CleanDeadEnemies();

        // Crowd-control skills (Sand Blind, Flash Bang) hit every surviving enemy, a weapon only its target.
        if (skill.appliesStatus != StatusType.None && skill.statusTurns > 0)
        {
            foreach (BaseEnemy enemy in _combatEnemies)
                if (!enemy.IsDead && (skill.HitsEveryone || enemy == targetEnemy))
                    enemy.ApplyStatus(skill.appliesStatus, skill.statusTurns);
            Debug.Log($"[Battle] {skill.skillName} inflicted {skill.appliesStatus} ({skill.statusTurns} turns).");
        }

        if (_combatEnemies.Count == 0)
            EndCombat(CombatOutcome.EnemiesDefeated);
        else if (damage > 0f && Random.value < _player.Stats.SecondStrike)
            StartCoroutine(StrikeAgain(targetEnemy, damage));
        else
            AdvanceToEnemyPhase();
    }

    // Tempo. If the first blow killed him, the second goes to whoever is next.
    private IEnumerator StrikeAgain(BaseEnemy target, float damage)
    {
        _isPlayerTurn = false;
        yield return new WaitForSeconds(0.5f);
        if (!_inCombat) yield break;

        if (!_combatEnemies.Contains(target)) target = _combatEnemies[0];
        FrameEnemy(target);
        BattleUIHandler.Instance.ShowFeedback("Second strike.");
        BattleUIHandler.Instance.ShowHit(target, damage);
        target.TakeDamage(damage);
        if (_inCombat) AdvanceToEnemyPhase();
    }

    public void ExecutePlayerPass()
    {
        if (_isPlayerTurn) AdvanceToEnemyPhase();
    }

    // Player spends their turn in a full dodge stance — next enemy phase all attacks miss.
    public void ExecutePlayerDodge()
    {
        if (!_isPlayerTurn) return;
        _isPlayerTurn = false;
        _playerIsDodging = true;
        Debug.Log("[Battle] Player is dodging — all attacks this round will miss!");
        AdvanceToEnemyPhase();
    }

    // Result of the player's deflect arrow-QTE. Success -> auto-counter every attack this phase.
    public void ExecutePlayerDeflect(bool success)
    {
        if (!_isPlayerTurn) return;
        _isPlayerTurn = false;
        _playerIsDeflecting = success;
        Debug.Log(success
            ? "[Battle] Deflect ready — incoming attacks will be countered!"
            : "[Battle] Deflect failed — no counter this round.");
        AdvanceToEnemyPhase();
    }

    // Escape chance for the current player, optionally boosted by throwing a smoke bomb.
    public float EscapeChance(bool withSmoke)
    {
        float stealth = _player ? _player.Progress.stealth * _stealthEscapeScale + _player.Stats.ExtraEscape : 0f;
        float chance = _runBaseChance + stealth + (withSmoke ? _smokeEscapeBonus : 0f);
        return Mathf.Clamp(chance, 0f, _maxEscapeChance);
    }

    // Stealth-scaled escape. On failure the player loses their turn.
    public void ExecutePlayerRun()
    {
        if (!_isPlayerTurn) return;
        _isPlayerTurn = false;

        float chance = EscapeChance(false);
        if (Random.value <= chance)
        {
            Debug.Log($"[Battle] Escape successful! (chance {chance:P0})");
            EndCombat(CombatOutcome.Escaped);
        }
        else
        {
            Debug.Log($"[Battle] Escape failed (chance {chance:P0}) — enemy phase begins.");
            AdvanceToEnemyPhase();
        }
    }

    // Throw a smoke bomb to escape. Consumes a bomb; evade chance scales with Stealth.
    public void ExecutePlayerSmokeBomb()
    {
        if (!_isPlayerTurn) return;
        if (_player.Progress.smokeBombs <= 0)
        {
            Debug.Log("[Battle] No smoke bombs left!");
            return;
        }
        _isPlayerTurn = false;
        _player.Progress.smokeBombs--;

        float chance = EscapeChance(true);
        if (Random.value <= chance)
        {
            Debug.Log($"[Battle] Smoke bomb escape! (chance {chance:P0}, {_player.Progress.smokeBombs} left)");
            EndCombat(CombatOutcome.Escaped);
        }
        else
        {
            Debug.Log($"[Battle] Smoke bomb failed (chance {chance:P0}) — enemy phase begins.");
            AdvanceToEnemyPhase();
        }
    }

    private void AdvanceToEnemyPhase()
    {
        _isPlayerTurn = false;
        StartEnemyTurnPhase();
    }

    // ─── ENEMY TURN SEQUENCE (1vX) ────────────────────────────────────────────
    private void StartEnemyTurnPhase()
    {
        StartCoroutine(EnemyPhaseRoutine());
    }

    private IEnumerator EnemyPhaseRoutine()
    {
        yield return ProcessMapReinforcements();
        yield return ExecuteEnemyTurnsSequential();
    }

    private IEnumerator ExecuteEnemyTurnsSequential()
    {
        Debug.Log($"[Battle] Enemy Turn Phase! {_combatEnemies.Count} threats ready.");

        // Snapshot so joining enemies mid-phase don't attack this round.
        var attackers = new List<BaseEnemy>(_combatEnemies);

        for (int i = 0; i < attackers.Count; i++)
        {
            // The player may have died to an earlier attacker, or the last enemy may have
            // fallen to a counter — either way the fight is over and nobody else swings.
            if (!_inCombat) yield break;
            if (_combatEnemies.Count == 0) break;

            BaseEnemy currentEnemy = attackers[i];
            if (!currentEnemy || !currentEnemy.gameObject.activeInHierarchy) continue;

            FrameEnemy(currentEnemy);
            EventBus.Trigger(COMBAT_ACTIVE_COMBATANT, (Character)currentEnemy);

            // Crowd control: a stunned enemy loses its turn; a blinded one whiffs.
            if (currentEnemy.HasStatus(StatusType.Stun))
            {
                Debug.Log($"[Battle] {currentEnemy.name} is stunned and loses its turn!");
                BattleUIHandler.Instance.ShowFeedback("Stunned. He can't move.");
                currentEnemy.TickStatuses();
                yield return new WaitForSeconds(0.8f);
                continue;
            }
            if (currentEnemy.HasStatus(StatusType.Blind))
            {
                Debug.Log($"[Battle] {currentEnemy.name} is blinded — its attack misses!");
                BattleUIHandler.Instance.ShowFeedback("Blinded. The attack misses.");
                currentEnemy.TickStatuses();
                yield return new WaitForSeconds(0.8f);
                continue;
            }

            if (_playerIsDodging)
            {
                Debug.Log($"[Battle] {currentEnemy.name} attacks but the player dodges!");
                BattleUIHandler.Instance.ShowFeedback("Dodged.");
                yield return new WaitForSeconds(0.8f);
                continue;
            }

            if (_playerIsDeflecting)
            {
                Debug.Log($"[Battle] {currentEnemy.name} attacks — DEFLECT! Counter-striking.");
                currentEnemy.TakeDamage(_player.Damage * 0.5f);
                BattleUIHandler.Instance.ShowFeedback("Deflected. You strike back.");
                CleanDeadEnemies();
                yield return new WaitForSeconds(0.8f);
                continue;
            }

            // Normal QTE defense window.
            _waitingForPlayerDefense = true;
            _currentDefenseChoice = DefenseChoice.None;
            BattleUIHandler.Instance.ShowDefensePrompt(currentEnemy);

            float window = _defenseWindow + _player.Stats.ExtraSeconds;
            float timer  = window;
            while (_waitingForPlayerDefense && timer > 0 && _inCombat)
            {
                timer -= Time.deltaTime;
                BattleUIHandler.Instance.UpdateQTETimer(timer / window);
                yield return null;
            }

            BattleUIHandler.Instance.HideDefensePrompt();
            ResolveEnemyAttack(currentEnemy, _currentDefenseChoice);
            yield return new WaitForSeconds(0.8f);
        }

        if (!_inCombat) yield break;                       // resolved mid-phase (player down)

        if (_combatEnemies.Count == 0)
        {
            EndCombat(CombatOutcome.EnemiesDefeated);      // last enemy fell to a counter
            yield break;
        }

        StartPlayerTurn();
    }

    private void ResolveEnemyAttack(BaseEnemy enemy, DefenseChoice defense)
    {
        float baseDamage = enemy.Data.Damage;

        switch (defense)
        {
            case DefenseChoice.Block:
                Debug.Log("[Combat] Attack Blocked! Reduced damage taken.");
                BattleUIHandler.Instance.ShowFeedback("Blocked.");
                _player.TakeDamage(baseDamage * _player.Stats.ThroughBlock);
                break;

            case DefenseChoice.DeflectSuccess:
                Debug.Log("[Combat] PERFECT DEFLECT! Counter-striking enemy.");
                enemy.TakeDamage(_player.Damage * 0.5f);
                CleanDeadEnemies();
                break;

            default:
                Debug.Log("[Combat] Defense failed or timed out! Full damage taken.");
                BattleUIHandler.Instance.ShowFeedback($"Hit for {baseDamage:0.#}.");
                _player.TakeDamage(baseDamage);
                break;
        }
    }

    // ─── REINFORCEMENTS & CLEANUP ─────────────────────────────────────────────
    // The longer a fight goes on, the further it is heard, and whoever hears it runs over and joins.
    private IEnumerator ProcessMapReinforcements()
    {
        var detection = ServiceLocator.Get<IDetectionService>();
        List<BaseEnemy> drawnIn = detection.HearFight(_player, ++_round);
        if (drawnIn.Count > 0)
            BattleUIHandler.Instance.ShowFeedback(drawnIn.Count == 1 ? $"{drawnIn[0].DisplayName} hears the fight."
                                                                     : $"{drawnIn.Count} enemies hear the fight.");

        List<BaseEnemy> coming = OnTheirWay();
        for (int step = 0; step <= detection.Rules.RunToFight; step++)
        {
            for (int i = coming.Count - 1; i >= 0; i--)
            {
                if (!InReach(coming[i])) continue;
                JoinCombat(coming[i]);
                BattleUIHandler.Instance.ShowFeedback($"{coming[i].DisplayName} joins the fight.");
                coming.RemoveAt(i);
            }
            if (coming.Count == 0 || step == detection.Rules.RunToFight) break;

            // They all move at once, so a crowd doesn't hold up the fight.
            int moving = coming.Count;
            foreach (BaseEnemy enemy in coming) enemy.ApproachInCombat(_player.CharacterPosition, () => moving--);
            yield return new WaitUntil(() => moving == 0);
            if (!_inCombat) yield break;
        }
    }

    private List<BaseEnemy> OnTheirWay()
    {
        var coming = new List<BaseEnemy>();
        foreach (BaseEnemy enemy in ServiceLocator.Get<ICharacterService>().Enemies)
            if (!enemy.IsDead && !_combatEnemies.Contains(enemy) && enemy.BT.CurrentState != EnemyState.Patrol) coming.Add(enemy);
        return coming;
    }

    private bool InReach(BaseEnemy enemy) =>
        ServiceLocator.Get<IMapService>().GetDistance(enemy.CharacterPosition, _player.CharacterPosition) <= enemy.AttackRange;

    public (BaseEnemy enemy, int rounds)? NextArrival()
    {
        (BaseEnemy enemy, int rounds)? next = null;
        float perRound = ServiceLocator.Get<IDetectionService>().Rules.RunToFight;
        foreach (BaseEnemy enemy in OnTheirWay())
        {
            int steps = enemy.StepsUntilInReach(_player.CharacterPosition);
            if (steps < 0) continue;                                   // no way to get here
            int rounds = Mathf.Max(1, Mathf.CeilToInt(steps / perRound));
            if (next == null || rounds < next.Value.rounds) next = (enemy, rounds);
        }
        return next;
    }

    public void JoinCombat(BaseEnemy enemy)
    {
        if (_combatEnemies.Contains(enemy)) return;
        _combatEnemies.Add(enemy);
        enemy.Notice(_player, DetectionRulesSO.Caught, true);
        FrameEnemy(enemy);  // face the player immediately on joining
        Debug.Log($"[Battle Reinforcements] {enemy.gameObject.name} joined the fight!");
        NotifyTurnOrderChanged();
    }

    private void CleanDeadEnemies()
    {
        bool removed = false;
        for (int i = _combatEnemies.Count - 1; i >= 0; i--)
        {
            if (!_combatEnemies[i] || !_combatEnemies[i].gameObject.activeInHierarchy)
            {
                _combatEnemies.RemoveAt(i);
                removed = true;
            }
        }
        if (removed) NotifyTurnOrderChanged();
    }

    // ICombatService entry point — an outside caller breaking off the fight reads as an escape.
    public void EndCombat() => EndCombat(CombatOutcome.Escaped);

    /// <summary>
    /// The single exit from combat. Decides where the game goes next: a defeat ends the
    /// run, anything else hands control back to exploration. That includes killing the last
    /// enemy: the brothers stay free to walk until the level has a goal of its own.
    /// </summary>
    public void EndCombat(CombatOutcome outcome)
    {
        // A death still has to be reported when it happens outside a fight (exploration
        // ambush), but any other outcome is meaningless if no fight is running.
        if (!_inCombat && outcome != CombatOutcome.PlayerDefeated) return;

        _inCombat = false;
        _isPlayerTurn = false;
        _playerIsDodging = false;
        _playerIsDeflecting = false;
        _waitingForPlayerDefense = false;
        if (outcome == CombatOutcome.Escaped)
            foreach (BaseEnemy enemy in _combatEnemies) enemy.LoseSightOf(_player);
        _combatEnemies.Clear();

        EventBus.Trigger(COMBAT_ENDED);
        EventBus.Trigger(COMBAT_RESULT, outcome);

        var gameState = ServiceLocator.Get<IGameStateService>();

        if (outcome == CombatOutcome.PlayerDefeated)
        {
            Debug.Log("[Battle Resolved] Both brothers are down — game over.");
            gameState.SetState(GameState.GameOver);
            return;                                   // no turn hand-back: the run is over
        }

        Debug.Log("[Battle Resolved] Returning to map movement.");
        gameState.SetState(GameState.Play);
        ServiceLocator.Get<ITurnService>()?.ResumePlayerPhase(_player);
    }
}
