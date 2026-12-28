using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Before a level: what waits there, what it pays, and the weapons each brother takes. Choose one of
/// his three slots, then any weapon from the inventory they share.
/// </summary>
public class BriefingPanel : MonoBehaviour
{
    [Serializable]
    private struct Pack
    {
        public Image portrait;
        public TMP_Text name;
        public WeaponSlot[] slots;
    }

    [SerializeField] private TMP_Text _title, _place, _story, _goals;
    [SerializeField] private Image _emblem;
    [SerializeField] private Button _begin, _back;

    [Header("Weapons")]
    [SerializeField] private Pack[] _packs;
    [SerializeField] private Transform _inventory;
    [SerializeField] private WeaponCard _card;
    [SerializeField] private TMP_Text _help;

    private readonly List<(WeaponCard card, SkillNodeSO weapon)> _cards = new();
    private DojoScreen _dojo;
    private LevelSO _level;
    private int _brother, _slot;

    private void Awake()
    {
        _begin.onClick.AddListener(() => _dojo.Begin(_level));
        _back.onClick.AddListener(() => gameObject.SetActive(false));
        for (int b = 0; b < _packs.Length; b++)
            for (int s = 0; s < _packs[b].slots.Length; s++)
            {
                int brother = b, slot = s;
                _packs[b].slots[s].Bind(() => Choose(brother, slot),
                                        () => { _dojo.ProgressOf(brother).PutBack(slot); Choose(brother, slot); },
                                        () => Describe(_dojo.ProgressOf(brother).carried[slot]));
            }
    }

    public void Show(DojoScreen dojo, LevelSO level)
    {
        _dojo  = dojo;
        _level = level;
        gameObject.SetActive(true);

        CampaignSO.Region region = dojo.Campaign.regions.First(r => r.levels.Contains(level) || r.bosses.Contains(level));
        _title.text = level.displayName;
        _place.text = region.title;
        _story.text = level.briefing;
        _emblem.sprite = level.bossEmblem ? level.bossEmblem : region.emblem;
        _goals.text = $"Defeat every enemy<pos=76%>+{level.missionXp} XP\n" +
                      string.Join("\n", level.objectives.Select(o => $"{o.Text}<pos=76%>+{o.xp} XP"));

        for (int i = 0; i < _packs.Length; i++)
        {
            _packs[i].portrait.sprite = dojo.Campaign.brothers[i].Portrait;
            _packs[i].name.text = dojo.Campaign.brothers[i].DisplayName;
            if (level.maxWeaponsCarried < PlayerProgress.WeaponSlots) dojo.ProgressOf(i).CarryAtMost(level.maxWeaponsCarried);
            for (int s = 0; s < _packs[i].slots.Length; s++) _packs[i].slots[s].gameObject.SetActive(s < level.maxWeaponsCarried);
        }
        FillInventory();
        ChooseFirstFree();
    }

    private void FillInventory()
    {
        foreach (var (card, _) in _cards) Destroy(card.gameObject);
        _cards.Clear();

        Sprite[] portraits = _dojo.Campaign.brothers.Select(b => b.Portrait).ToArray();
        foreach (SkillNodeSO weapon in _dojo.Inventory.Weapons)
        {
            WeaponCard card = Instantiate(_card, _inventory);
            card.Bind(weapon, portraits, () => Take(weapon), () => Describe(weapon));
            _cards.Add((card, weapon));
        }
    }

    private void Choose(int brother, int slot)
    {
        _brother = brother;
        _slot    = slot;
        Refresh();
        Describe(_dojo.ProgressOf(brother).carried[slot]);
    }

    // Moves on to his next empty slot, so filling all three takes three clicks.
    private void Take(SkillNodeSO weapon)
    {
        PlayerProgress progress = _dojo.ProgressOf(_brother);
        progress.Carry(_slot, weapon);
        int free = FreeSlot(_brother);
        if (free >= 0) _slot = free;
        Refresh();
        Describe(weapon);
    }

    private int FreeSlot(int brother) => Array.FindIndex(_dojo.ProgressOf(brother).carried, 0, Slots, w => !w);
    private int Slots => Mathf.Min(_level.maxWeaponsCarried, PlayerProgress.WeaponSlots);

    private void ChooseFirstFree()
    {
        for (int i = 0; i < _packs.Length; i++)
            if (FreeSlot(i) >= 0) { Choose(i, FreeSlot(i)); return; }
        Choose(0, 0);
    }

    private void Refresh()
    {
        Color seal = _dojo.Theme.seal;
        for (int b = 0; b < _packs.Length; b++)
        {
            SkillNodeSO[] carried = _dojo.ProgressOf(b).carried;
            bool spare = carried.Count(w => w) > 1;
            for (int s = 0; s < _packs[b].slots.Length; s++)
                _packs[b].slots[s].Show(carried[s], b == _brother && s == _slot, spare, seal);
        }
        foreach (var (card, weapon) in _cards)
        {
            bool[] by = Enumerable.Range(0, _packs.Length).Select(b => _dojo.ProgressOf(b).carried.Contains(weapon)).ToArray();
            card.Show(by[_brother], by, seal);
        }
    }

    private void Describe(SkillNodeSO weapon) =>
        _help.text = weapon ? weapon.description : $"Pick a weapon for {_dojo.Campaign.brothers[_brother].DisplayName}.";
}
