using UnityEngine;
using UnityEngine.UI;
using static Constants;

/// <summary>
/// A glowing line between a skill node and its parent. Tints itself by the child
/// node's state (owned path lit, locked path dim) and can optionally stretch/rotate
/// itself to span the two nodes.
/// Put this on a thin UI Image and assign the child node (+ the parent's RectTransform
/// for auto-layout).
/// </summary>
[RequireComponent(typeof(Image))]
public class SkillConnector : MonoBehaviour
{
    [Header("Endpoints")]
    [SerializeField] private SkillButton _child;       // downstream node (state source)
    [SerializeField] private RectTransform _parentNode; // upstream node's transform

    [Header("Auto Layout (optional)")]
    [SerializeField] private bool _autoLayout = true;
    [SerializeField] private float _thickness = 4f;

    [Header("Colours")]
    [SerializeField] private Color _ownedColor     = new Color(0.11f, 0.62f, 0.46f);
    [SerializeField] private Color _availableColor = new Color(0.21f, 0.54f, 0.87f);
    [SerializeField] private Color _lockedColor    = new Color(0.30f, 0.30f, 0.28f);

    private Image _line;

    private void Awake() => _line = GetComponent<Image>();

    private void OnEnable()
    {
        EventBus.Register(PLAYER_LEVELED_UP, Refresh);
        EventBus.Register(SKILL_UNLOCKED, Refresh);
        EventBus.Register<Player>(PARTY_ACTIVE_CHANGED, OnBrotherChanged);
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
        if (_autoLayout) Layout();
        Refresh();
    }

    // Spans this Image between the parent node and the child node.
    private void Layout()
    {
        if (_parentNode == null || _child == null) return;

        RectTransform rt = (RectTransform)transform;
        Vector3 a = _parentNode.position;
        Vector3 b = _child.transform.position;

        rt.position = (a + b) * 0.5f;
        Vector3 dir = b - a;
        rt.sizeDelta = new Vector2(dir.magnitude, _thickness);
        rt.rotation  = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
    }

    private void Refresh()
    {
        if (_line == null) _line = GetComponent<Image>();
        if (_line == null) return;

        SkillNodeSO skill = _child != null ? _child.SkillData : null;
        if (skill == null || !ServiceLocator.TryGet<ISkillService>(out var skills))
        {
            _line.color = _lockedColor;
            return;
        }

        _line.color = skills.Evaluate(skill) switch
        {
            SkillNodeState.Owned     => _ownedColor,
            SkillNodeState.Available => _availableColor,
            _                        => _lockedColor,
        };
    }
}
