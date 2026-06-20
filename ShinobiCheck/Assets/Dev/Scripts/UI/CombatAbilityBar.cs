using System.Collections.Generic;
using UnityEngine;
using static Constants;

/// <summary>
/// A persistent weapon/skill bar shown during the player's combat turn. Builds
/// buttons from the player's collected Attack skills, split into weapons vs skills.
/// Clicking an ability spends stamina and runs it through Core/CombatManager.
///
/// This is an OPTIONAL alternative to BattleUIHandler's Attack sub-menu - wire
/// whichever you prefer (or both). It's driven by EventBus so it has no hard
/// dependency on the combat logic.
/// </summary>
public class CombatAbilityBar : MonoBehaviour
{
    [SerializeField] private CombatAbilityButton _buttonPrefab;
    [SerializeField] private Transform _weaponContainer;
    [SerializeField] private Transform _skillContainer;
    [SerializeField] private GameObject _root;

    private readonly List<CombatAbilityButton> _buttons = new();
    private bool _built;

    private void OnEnable()
    {
        EventBus.Register(COMBAT_STARTED, OnCombatStarted);
        EventBus.Register(COMBAT_ENDED, OnCombatEnded);
        EventBus.Register<Character>(COMBAT_ACTIVE_COMBATANT, OnActiveChanged);
    }

    private void OnDisable()
    {
        EventBus.Unregister(COMBAT_STARTED, OnCombatStarted);
        EventBus.Unregister(COMBAT_ENDED, OnCombatEnded);
        EventBus.Unregister<Character>(COMBAT_ACTIVE_COMBATANT, OnActiveChanged);
    }

    private void Start()
    {
        if (_root != null) _root.SetActive(false);
    }

    private void OnCombatStarted() => Build();

    private void OnCombatEnded()
    {
        if (_root != null) _root.SetActive(false);
    }

    // Only show the bar while it's the player's turn.
    private void OnActiveChanged(Character active)
    {
        bool playerTurn = active is Player;
        if (_root != null) _root.SetActive(playerTurn);
        if (playerTurn) RefreshInteractable();
    }

    private void Build()
    {
        if (_built) return;
        if (!ServiceLocator.TryGet<IPlayerService>(out var ps) || ps.PlayerCharacter == null) return;
        if (_buttonPrefab == null) return;

        foreach (SkillNodeSO skill in ps.PlayerCharacter.PlayerData.SkillsCollected)
        {
            if (skill == null || skill.tree != SkillType.Attack) continue;

            Transform parent = skill.isWeapon ? _weaponContainer : _skillContainer;
            if (parent == null) parent = transform;

            CombatAbilityButton button = Instantiate(_buttonPrefab, parent);
            button.Bind(skill, UseAbility);
            _buttons.Add(button);
        }
        _built = true;
    }

    private void UseAbility(SkillNodeSO skill)
    {
        if (!ServiceLocator.TryGet<ICombatService>(out var combat)) return;
        if (!ServiceLocator.TryGet<IPlayerService>(out var ps)) return;

        Player player = ps.PlayerCharacter;
        if (player == null || combat.CombatEnemies.Count == 0) return;
        if (player.Data.Energy < skill.staminaCost) return; // not enough stamina

        // Target the first enemy in the fight (same as BattleUIHandler's sub-menu).
        BaseEnemy target = combat.CombatEnemies[0];
        player.UseEnergy(-skill.staminaCost);
        combat.ExecutePlayerCombatAction(skill, target);

        if (_root != null) _root.SetActive(false); // acting ends the player's turn
    }

    private void RefreshInteractable()
    {
        if (!ServiceLocator.TryGet<IPlayerService>(out var ps) || ps.PlayerCharacter == null) return;
        float energy = ps.PlayerCharacter.Data.Energy;
        foreach (CombatAbilityButton button in _buttons)
            button.SetInteractable(energy >= button.Cost);
    }
}
