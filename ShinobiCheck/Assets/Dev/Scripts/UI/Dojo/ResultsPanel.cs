using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>What the last mission paid. Covers the dojo until it is closed.</summary>
public class ResultsPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text _title;
    [Tooltip("Copied for every line. Its child holds the XP.")]
    [SerializeField] private TMP_Text _line;
    [SerializeField] private TMP_Text[] _brothers;
    [SerializeField] private Button _continue;
    [SerializeField] private Color _earned = new(0.11f, 0.09f, 0.09f);
    [SerializeField] private Color _missed = new(0.11f, 0.09f, 0.09f, 0.4f);

    private void Awake() => _continue.onClick.AddListener(() => gameObject.SetActive(false));

    public void Show(MissionReport report)
    {
        gameObject.SetActive(true);
        _title.text = report.level.displayName;
        _line.gameObject.SetActive(false);

        foreach (MissionReport.Line line in report.lines)
            AddLine(line.earned ? line.text : $"<s>{line.text}</s>", line.earned ? $"+{line.xp} XP" : "missed", line.earned);

        List<MissionReport.BrotherResult> brothers = report.brothers;
        for (int i = 0; i < _brothers.Length; i++)
        {
            _brothers[i].gameObject.SetActive(i < brothers.Count);
            if (i >= brothers.Count) continue;
            MissionReport.BrotherResult b = brothers[i];
            int levels = b.levelAfter - b.levelBefore;
            _brothers[i].text = $"{b.brother.DisplayName}  +{b.totalXp} XP" + (b.killXp > 0 ? $"  ({b.killXp} from kills)" : "") +
                                (levels > 0 ? $"\n<color=#C8281E>Level {b.levelAfter}: {levels} stat and {levels} skill point{(levels > 1 ? "s" : "")}</color>" : $"\nLevel {b.levelAfter}");
        }
    }

    private void AddLine(string text, string xp, bool earned)
    {
        TMP_Text line = Instantiate(_line, _line.transform.parent);
        line.gameObject.SetActive(true);
        TMP_Text amount = line.transform.GetChild(0).GetComponent<TMP_Text>();
        line.text   = text;
        amount.text = xp;
        line.color  = amount.color = earned ? _earned : _missed;
    }
}
