using UnityEngine;

public class UIHandler : MonoBehaviour
{
    [SerializeField] private EnergybarUI _energyBar;
    [SerializeField] private HPBarUI _hpBar;

    public EnergybarUI EnergyBar => _energyBar;
    public HPBarUI HPBar => _hpBar;

    private void Start()
    { 
        GameManager.Instance.UI = this;
    }


}
