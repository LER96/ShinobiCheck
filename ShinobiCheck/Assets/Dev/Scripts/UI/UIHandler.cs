using UnityEngine;

public class UIHandler : MonoBehaviour
{
    [SerializeField] private EnergybarUI _energyBar;
    [SerializeField] private CombatHUD _combatHUD;
    [SerializeField] private AbilityBarUI _abilityBar;

    public EnergybarUI EnergyBar => _energyBar;
    public CombatHUD CombatHUD => _combatHUD;
    public AbilityBarUI AbilityBar => _abilityBar;

    private void Start()
    { 
        GameManager.Instance.UI = this;
    }


}
