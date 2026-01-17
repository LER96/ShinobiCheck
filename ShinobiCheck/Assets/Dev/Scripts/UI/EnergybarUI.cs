using DG.Tweening;
using System.Data;
using UnityEngine;
using UnityEngine.UI;

public class EnergybarUI : MonoBehaviour
{
    [SerializeField] Slider _energySlider;
    [SerializeField] private float _fillDuration;
    private float _currentFill;

    public void UpdateSlider(float ratio)
    {
        _currentFill = _energySlider.value;
        DOTween.To(() => _currentFill, x => _currentFill = x, ratio, _fillDuration).OnUpdate(() => { SetBarInfo(_currentFill); });
    }

    void SetBarInfo(float value)
    {
        _energySlider.value = value;
    }
}
