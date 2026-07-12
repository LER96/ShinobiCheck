using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Category tabs (Stealth / Mobility / Combat ...). Each tab toggles one tree panel.
/// Build each category as its own SlotSkillTree panel and list them here.
/// </summary>
public class SkillTreeTabs : MonoBehaviour
{
    [System.Serializable]
    public struct Tab
    {
        public Button button;
        public GameObject panel;   // the SlotSkillTree GameObject for this category
    }

    [SerializeField] private Tab[] _tabs;

    private void Start()
    {
        for (int i = 0; i < _tabs.Length; i++)
        {
            int index = i; // capture
            if (_tabs[i].button != null)
                _tabs[i].button.onClick.AddListener(() => Show(index));
        }
        if (_tabs.Length > 0) Show(0);
    }

    public void Show(int index)
    {
        for (int i = 0; i < _tabs.Length; i++)
            if (_tabs[i].panel != null) _tabs[i].panel.SetActive(i == index);
    }
}
