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
        Refresh();
    }

    private void OnDisable()
    {
        EventBus.Unregister(PLAYER_LEVELED_UP, Refresh);
        EventBus.Unregister(SKILL_UNLOCKED, Refresh);
    }

    private void Refresh()
    {
        if (!ServiceLocator.TryGet<IPlayerService>(out var ps) || ps.PlayerCharacter == null) return;
        Player player = ps.PlayerCharacter;

        if (_pointsLabel != null) _pointsLabel.text = player.SkillPoints.ToString();

        var levels = player.PlayerData.XpPerLevels;
        int needed = 0;
        if (levels != null && levels.Count > 0)
        {
            int idx = Mathf.Clamp(player.CurrentLevel - 1, 0, levels.Count - 1);
            needed = levels[idx].xp;
        }

        if (_xpFill != null)  _xpFill.fillAmount = needed > 0 ? (float)player.CurrentXP / needed : 0f;
        if (_xpLabel != null) _xpLabel.text = needed > 0
            ? $"{Mathf.Max(0, needed - player.CurrentXP)} XP to next point"
            : "";
    }
}
