using UnityEngine;

public class UIHandler : MonoBehaviour, IUIService
{
    [SerializeField] private EnergybarUI _energyBar;
    [SerializeField] private HPBarUI _hpBar;

    public EnergybarUI EnergyBar => _energyBar;
    public HPBarUI HPBar => _hpBar;

    private void Awake()
    {
        ServiceLocator.Register<IUIService>(this);
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<IUIService>();
    }
}