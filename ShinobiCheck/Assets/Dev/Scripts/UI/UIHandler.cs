using UnityEngine;
using UnityEngine.UI;

public class UIHandler : MonoBehaviour, IUIService
{
    [SerializeField] private Button _passTurnButton;
    [SerializeField] private EnergybarUI _energyBar;
    [SerializeField] private HPBarUI _hpBar;

    public EnergybarUI EnergyBar => _energyBar;
    public HPBarUI HPBar => _hpBar;

    private void Awake()
    {
        ServiceLocator.Register<IUIService>(this);
    }
    
    private void Start()
    {
        _passTurnButton.onClick.AddListener(OnPassTurnClicked);
    }

    private void OnPassTurnClicked()
    {
        var player = ServiceLocator.Get<IPlayerService>().PlayerCharacter;
        if (player != null)
        {
            player.RequestPassTurn();
        }
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<IUIService>();
        _passTurnButton.onClick.RemoveListener(OnPassTurnClicked);
    }
}