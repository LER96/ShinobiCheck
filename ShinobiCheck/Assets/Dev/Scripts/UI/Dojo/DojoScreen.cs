using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Constants;

/// <summary>
/// Between levels: the skill tree, the stats and the world map, as tabs along the top. The pages do
/// the work; this keeps track of which one is open and whose turn it is to learn.
/// </summary>
public class DojoScreen : MonoBehaviour
{
    [Serializable]
    private struct Tab
    {
        public Button button;
        public Image stroke;
        public TMP_Text label;
        public DojoPage page;
    }

    [SerializeField] private CampaignSO _campaign;
    [SerializeField] private ShinobiThemeSO _theme;
    [Tooltip("Skill tree, stats, world map.")]
    [SerializeField] private Tab[] _tabs;
    [SerializeField] private Color _tabText = new(0.95f, 0.93f, 0.89f);
    [SerializeField] private ResultsPanel _results;
    [SerializeField] private BriefingPanel _briefing;

    private const int StatsTab = 1, MapTab = 2;
    private int _open;

    public CampaignSO Campaign  => _campaign;
    public ShinobiThemeSO Theme => _theme;
    /// <summary>Which brother the stats and skills are for.</summary>
    public int Brother { get; private set; }
    public PlayerProgress Progress => ProgressOf(Brother);
    public ShinobiThemeSO.BrotherLook Look => _theme.For((BrotherId)Brother);
    public PlayerProgress ProgressOf(int brother) => Service.ProgressOf(_campaign.brothers[brother]);
    public WeaponInventory Inventory => Service.Inventory;
    public bool IsDone(LevelSO level) => Service.IsCompleted(level);

    private static ICampaignService Service => ServiceLocator.Get<ICampaignService>();

    private void Start()
    {
        for (int i = 0; i < _tabs.Length; i++)
        {
            int at = i;
            _tabs[i].button.onClick.AddListener(() => Open(at));
        }

        MissionReport report = Service.TakeReport();
        if (report != null) _results.Show(report);
        else                _results.gameObject.SetActive(false);
        _briefing.gameObject.SetActive(false);

        bool toSpend = false;
        for (int i = 0; i < _campaign.brothers.Count; i++) toSpend |= ProgressOf(i).statPoints > 0;
        Open(toSpend ? StatsTab : MapTab);
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.tabKey.wasPressedThisFrame) return;
        if (_results.gameObject.activeSelf || _briefing.gameObject.activeSelf || _open == MapTab) return;
        Choose((Brother + 1) % _campaign.brothers.Count);
    }

    private void Open(int tab)
    {
        _open = tab;
        for (int i = 0; i < _tabs.Length; i++)
        {
            _tabs[i].page.gameObject.SetActive(i == tab);
            _tabs[i].stroke.enabled = i == tab;
            _tabs[i].label.color    = i == tab ? Color.white : _tabText;
        }
        Refresh();
    }

    public void Choose(int brother)
    {
        Brother = brother;
        Refresh();
    }

    public void Refresh() => _tabs[_open].page.Refresh(this);

    public void ShowBriefing(LevelSO level) => _briefing.Show(this, level);

    public void Begin(LevelSO level)
    {
        Service.SelectedLevel = level;
        SceneFlow.Load(level.scene);
    }
}
