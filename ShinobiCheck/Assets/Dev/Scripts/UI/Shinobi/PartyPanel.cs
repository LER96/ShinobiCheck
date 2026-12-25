using System.Collections.Generic;
using UnityEngine;
using static Constants;

/// <summary>Both brothers, on the map and in fights. The one in control is larger and at the bottom.</summary>
public class PartyPanel : MonoBehaviour
{
    [SerializeField] private ShinobiThemeSO _theme;
    [SerializeField] private List<BrotherCard> _cards;

    private void Awake()
    {
        foreach (BrotherCard card in _cards) card.gameObject.SetActive(false);
        EventBus.Register<Player>(PARTY_ACTIVE_CHANGED, OnActiveChanged);
        EventBus.Register<Character>(CHARACTER_STATS_CHANGED, OnStatsChanged);
        EventBus.Register<Character>(CHARACTER_DIE, OnStatsChanged);
    }

    private void OnDestroy()
    {
        EventBus.Unregister<Player>(PARTY_ACTIVE_CHANGED, OnActiveChanged);
        EventBus.Unregister<Character>(CHARACTER_STATS_CHANGED, OnStatsChanged);
        EventBus.Unregister<Character>(CHARACTER_DIE, OnStatsChanged);
    }

    private void OnActiveChanged(Player active)
    {
        foreach (BrotherCard card in _cards)
        {
            if (!card.Brother) continue;
            if (card.Brother == active) card.transform.SetAsLastSibling();
            card.Refresh(_theme, card.Brother == active);
        }
    }

    private void OnStatsChanged(Character character)
    {
        if (character is not Player brother) return;

        BrotherCard card = _cards.Find(c => c.Brother == brother) ?? _cards.Find(c => !c.Brother);
        if (!card) return;
        card.Bind(brother);
        card.gameObject.SetActive(true);

        Player active = ServiceLocator.Get<IPartyService>().Active;
        if (brother == active) card.transform.SetAsLastSibling();
        card.Refresh(_theme, brother == active);
    }
}
