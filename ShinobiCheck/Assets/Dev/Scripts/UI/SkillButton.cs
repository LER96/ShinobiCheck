using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static Constants;

/// <summary>
/// A single hexagonal node in the skill tree. The icon sits on _btnImage; the
/// surrounding hex "ring" (_ringImage) is tinted by the node's state. Hovering or
/// selecting the node feeds the side preview panel via the SKILL_FOCUSED event.
/// </summary>
public class SkillButton : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private SkillNodeSO _skillData;
    [SerializeField] private Button _btn;
    [SerializeField] private Image  _btnImage;      // node icon
    [SerializeField] private Image  _ringImage;     // hex frame, tinted by state
    [SerializeField] private GameObject _selectedFrame; // optional focus highlight

    [Header("State Colours")]
    [SerializeField] private Color _ownedColor       = new Color(0.11f, 0.62f, 0.46f); // teal
    [SerializeField] private Color _availableColor   = new Color(0.21f, 0.54f, 0.87f); // blue
    [SerializeField] private Color _needsParentColor = new Color(0.64f, 0.18f, 0.18f); // red
    [SerializeField] private Color _needsLevelColor  = new Color(0.37f, 0.37f, 0.35f); // gray
    [SerializeField] private Color _needsPointsColor = new Color(0.73f, 0.49f, 0.04f); // amber

    public SkillNodeSO SkillData { get => _skillData; set => SetData(value); }

    private void OnEnable()
    {
        EventBus.Register(PLAYER_LEVELED_UP, Refresh);
        EventBus.Register(SKILL_UNLOCKED, Refresh);
        EventBus.Register<Player>(PARTY_ACTIVE_CHANGED, OnBrotherChanged);
        Refresh();
    }

    private void OnDisable()
    {
        EventBus.Unregister(PLAYER_LEVELED_UP, Refresh);
        EventBus.Unregister(SKILL_UNLOCKED, Refresh);
        EventBus.Unregister<Player>(PARTY_ACTIVE_CHANGED, OnBrotherChanged);
    }

    private void OnBrotherChanged(Player _) => Refresh();

    private void Start()
    {
        if (_btn != null) _btn.onClick.AddListener(OnClicked);
        Refresh();
    }

    private void OnDestroy()
    {
        if (_btn != null) _btn.onClick.RemoveListener(OnClicked);
    }

    private void SetData(SkillNodeSO data)
    {
        _skillData = data;
        if (_skillData != null && _btnImage != null) _btnImage.sprite = _skillData.icon;
        Refresh();
    }

    /// <summary>Recolour the ring and set interactability from the node's current state.</summary>
    public void Refresh()
    {
        if (_skillData == null) return;
        if (_btnImage != null && _skillData.icon != null) _btnImage.sprite = _skillData.icon;

        if (!ServiceLocator.TryGet<ISkillService>(out var skills)) return;
        SkillNodeState state = skills.Evaluate(_skillData);

        if (_ringImage != null) _ringImage.color = ColourFor(state);
        if (_btn != null) _btn.interactable = state == SkillNodeState.Available;
    }

    private Color ColourFor(SkillNodeState state) => state switch
    {
        SkillNodeState.Owned       => _ownedColor,
        SkillNodeState.Available   => _availableColor,
        SkillNodeState.NeedsParent => _needsParentColor,
        SkillNodeState.NeedsLevel  => _needsLevelColor,
        SkillNodeState.NeedsPoints => _needsPointsColor,
        _                          => _needsLevelColor,
    };

    private void OnClicked()
    {
        if (_skillData == null) return;
        Focus();
        // Manager broadcasts SKILL_UNLOCKED on success, which refreshes every node.
        ServiceLocator.Get<ISkillService>().TryUnlock(_skillData);
    }

    // Hover (mouse) and selection (gamepad) both drive the preview panel.
    public void OnPointerEnter(PointerEventData e) => Focus();
    public void OnSelect(BaseEventData e) => Focus();
    public void OnPointerExit(PointerEventData e) => Unfocus();
    public void OnDeselect(BaseEventData e) => Unfocus();

    private void Focus()
    {
        if (_skillData != null) EventBus.Trigger(SKILL_FOCUSED, _skillData);
        if (_selectedFrame != null) _selectedFrame.SetActive(true);
    }

    private void Unfocus()
    {
        if (_selectedFrame != null) _selectedFrame.SetActive(false);
    }
}
