using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Constants;

/// <summary>
/// The skill tree: one branch for each kind of ability, growing downwards, with what the chosen
/// skill does and costs beside it.
/// </summary>
public class SkillTreePage : DojoPage
{
    [SerializeField] private BrotherHeader _header;
    [SerializeField] private RectTransform _tree;
    [SerializeField] private SkillNodeButton _node;
    [Tooltip("Copied over every branch.")]
    [SerializeField] private TMP_Text _branchTitle;
    [Tooltip("Copied for every line between two skills.")]
    [SerializeField] private Image _link;
    [SerializeField] private float _rowHeight = 196f;
    [SerializeField] private float _firstRow = 118f;
    [Tooltip("How far above a skill its line sits: between it and the name of the one before.")]
    [SerializeField] private float _linkAbove = 78f;

    [Header("Chosen skill")]
    [SerializeField] private Image _seal;
    [SerializeField] private TMP_Text _glyph, _name, _kind, _description, _numbers, _state;
    [SerializeField] private Button _learn;

    private struct Node { public SkillNodeButton button; public SkillNodeSO skill; public Image link; public string branch; }

    private readonly List<Node> _nodes = new();
    private readonly List<TMP_Text> _titles = new();
    private int _chosen;

    public override void Refresh(DojoScreen dojo)
    {
        if (_nodes.Count == 0) Build(dojo);

        PlayerProgress progress = dojo.Progress;
        ShinobiThemeSO.BrotherLook look = dojo.Look;
        _header.Refresh(dojo, "skill", p => p.skillPoints);
        foreach (TMP_Text title in _titles) title.color = look.muted;

        for (int i = 0; i < _nodes.Count; i++)
        {
            SkillNodeState state = progress.Evaluate(_nodes[i].skill);
            _nodes[i].button.Show(state, i == _chosen, dojo.Theme, look);
            if (_nodes[i].link) _nodes[i].link.color = state == SkillNodeState.Owned ? dojo.Theme.seal : look.rule;
        }
        ShowChosen(progress, dojo.Theme, look);
    }

    private void Build(DojoScreen dojo)
    {
        List<CampaignSO.SkillBranch> branches = dojo.Campaign.branches;
        float width = _tree.rect.width / branches.Count;
        _branchTitle.gameObject.SetActive(false);
        _link.gameObject.SetActive(false);

        for (int b = 0; b < branches.Count; b++)
        {
            float x = width * (b + 0.5f);
            _titles.Add(Place(_branchTitle, x, 26f));
            _titles[b].text = branches[b].title;

            for (int i = 0; i < branches[b].skills.Count; i++)
            {
                SkillNodeSO skill = branches[b].skills[i];
                float y  = _firstRow + i * _rowHeight;
                int   at = _nodes.Count;
                SkillNodeButton button = Place(_node, x, y);
                button.Bind(skill, () => { if (_chosen != at) { _chosen = at; dojo.Refresh(); } });

                // Only between a skill and the one it needs; skills that stand alone get no line.
                Image link = null;
                if (i > 0 && skill.parent == branches[b].skills[i - 1])
                {
                    link = Place(_link, x, y - _linkAbove);
                    link.transform.SetAsFirstSibling();
                }
                _nodes.Add(new Node { button = button, skill = skill, link = link, branch = branches[b].title });
            }
        }
        _learn.onClick.AddListener(() => { dojo.Progress.Learn(_nodes[_chosen].skill); dojo.Refresh(); });
    }

    // Everything on the tree hangs from its top left corner.
    private T Place<T>(T original, float x, float y) where T : Component
    {
        T copy = Instantiate(original, _tree);
        copy.gameObject.SetActive(true);
        ((RectTransform)copy.transform).anchoredPosition = new Vector2(x, -y);
        return copy;
    }

    private void ShowChosen(PlayerProgress progress, ShinobiThemeSO theme, ShinobiThemeSO.BrotherLook look)
    {
        SkillNodeSO skill = _nodes[_chosen].skill;
        SkillNodeState state = progress.Evaluate(skill);

        _seal.color = theme.seal;
        _glyph.text = skill.glyph;
        _name.text  = skill.skillName;
        _kind.text  = skill.isWeapon ? "Weapon for both brothers" : _nodes[_chosen].branch;
        _description.text = skill.description;
        _numbers.text = Numbers(skill);
        _name.color = _description.color = look.text;
        _kind.color = _numbers.color = look.muted;

        _state.text = state switch
        {
            SkillNodeState.Owned       => "Learned",
            SkillNodeState.NeedsParent => $"First learn {skill.parent.skillName}",
            SkillNodeState.NeedsLevel  => $"Needs level {skill.requiredLevel}",
            SkillNodeState.NeedsPoints => $"Costs {Points(skill.pointCost)}",
            _                          => ""
        };
        _state.color = look.muted;
        _learn.gameObject.SetActive(state == SkillNodeState.Available);
        _learn.GetComponentInChildren<TMP_Text>().text = $"Learn for {Points(skill.pointCost)}";
    }

    private static string Points(int cost) => $"{cost} point{(cost == 1 ? "" : "s")}";

    private static string Numbers(SkillNodeSO skill)
    {
        if (skill.tree != SkillType.Attack) return "";
        string text = $"Costs {skill.staminaCost} energy";
        if (skill.combatDamageModifier > 0f) text = $"{skill.combatDamageModifier:0.#} damage\n{text}";
        return text;
    }
}
