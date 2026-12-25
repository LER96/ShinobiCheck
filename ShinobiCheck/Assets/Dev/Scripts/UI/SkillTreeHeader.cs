using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static Constants;

/// <summary>
/// Top-right header: available skill points + XP progress to the next point.
/// Refreshes on level-up and on every unlock.
/// </summary>
public class SkillTreeHeader : MonoBehaviour
{
    [SerializeField] private TMP_Text _pointsLabel;
    [SerializeField] private TMP_Text _xpLabel;
    [SerializeField] private Image _xpFill;   // Image with Type = Filled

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

    private void Refresh()
    {
        if (!ServiceLocator.TryGet<IPartyService>(out var ps) || ps.Active == null) return;
        PlayerProgress progress = ps.Active.Progress;

        if (_pointsLabel != null) _pointsLabel.text = progress.skillPoints.ToString();

        int needed = progress.XpForNextLevel;
        if (_xpFill != null)  _xpFill.fillAmount = needed > 0 ? (float)progress.xp / needed : 0f;
        if (_xpLabel != null) _xpLabel.text = needed > 0
            ? $"{Mathf.Max(0, needed - progress.xp)} XP to next point"
            : "";
    }
}
