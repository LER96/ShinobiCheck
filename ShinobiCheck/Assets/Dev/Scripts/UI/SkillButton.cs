using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class SkillButton : MonoBehaviour
{
    [SerializeField] SkillNodeSO _skillData;
    [SerializeField] Button _btn;
    [SerializeField] Image _btnImage;

    private bool collected;

    public SkillNodeSO SkillData { get => _skillData; set => SetData(value); }

    void Start()
    {
        GameManager.OnPlayerLeveledUp += ActivateBtn;
        _btn.onClick.AddListener(OnClicked);
    }

    void SetData(SkillNodeSO data)
    {
        _skillData = data;
        if (_skillData == null) return;
        _btnImage.sprite = _skillData.icon;
    }

    void OnClicked()
    {
        if (_skillData == null) return;
        bool success = SkillManager.Instance.TryUnlock(_skillData);
        if (success)
        {
            collected = true;
            _btn.interactable = false;
            _btnImage.sprite = _skillData.icon;
        }
    }

    void ActivateBtn()
    {
        if (collected || _skillData==null) return;

        if(_skillData.requiredLevel >= PlayerManager.Instance.PlayerCharacter.CurrentLevel)
        {
            _btn.interactable = true;
            return;
        }
        _btn.interactable = false;

    }
}
