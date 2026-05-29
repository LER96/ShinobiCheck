using UnityEngine;
using UnityEngine.UI;
using static Constants;
using Unity.VisualScripting;

public class SkillButton : MonoBehaviour
{
    [SerializeField] private SkillNodeSO _skillData;
    [SerializeField] private Button _btn;
    [SerializeField] private Image  _btnImage;

    private bool _collected;

    public SkillNodeSO SkillData { get => _skillData; set => SetData(value); }

    private System.Action<EmptyEventArgs> _onPlayerLeveledUp;

    private void Start()
    {
        _onPlayerLeveledUp = _ => ActivateBtn();
        EventBus.Register(PLAYER_LEVELED_UP, _onPlayerLeveledUp);
        _btn.onClick.AddListener(OnClicked);
    }

    private void OnDestroy()
    {
        EventBus.Unregister(PLAYER_LEVELED_UP, _onPlayerLeveledUp);
        _btn.onClick.RemoveListener(OnClicked); // Clean up button references too!
    }

    private void SetData(SkillNodeSO data)
    {
        _skillData = data;
        if (_skillData) _btnImage.sprite = _skillData.icon;
    }

    private void OnClicked()
    {
        if (!_skillData) return;
        if (ServiceLocator.Get<ISkillService>().TryUnlock(_skillData))
        {
            _collected        = true;
            _btn.interactable = false;
            _btnImage.sprite  = _skillData.icon;
        }
    }

    private void ActivateBtn()
    {
        if (_collected || !_skillData) return;
        int level = ServiceLocator.Get<IPlayerService>().PlayerCharacter.CurrentLevel;
        _btn.interactable = _skillData.requiredLevel <= level;
    }
}