using UnityEngine;

public class UIHandler : MonoBehaviour
{
    [SerializeField] private EnergybarUI _energyBar;

    public EnergybarUI EnergyBar => _energyBar;

    private void Start()
    { 
        GameManager.Instance.UI = this;
    }


}
