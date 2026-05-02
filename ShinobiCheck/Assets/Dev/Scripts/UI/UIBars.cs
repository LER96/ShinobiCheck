using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class UIBars : MonoBehaviour
{
    [SerializeField] protected List<Slider> _energySliders = new List<Slider>();
    [SerializeField] protected float _fillDuration = 0.5f;

    protected int _maxActive;
    protected float _targetVisualValue;

    public virtual void SetSlots(int max)
    {
        _maxActive = max;
        _targetVisualValue = max;

        for (int i = 0; i < _energySliders.Count; i++)
        {
            bool isActive = i < max;
            _energySliders[i].gameObject.SetActive(isActive);
            _energySliders[i].value = isActive ? 1f : 0f;
        }
    }

    public virtual void UpdateSlider(float ratio)
    {
        // Calculate target total fill (e.g., if ratio is 0.8 and max is 5, target is 4.0)
        float newTotalFill = ratio;

        // Tween the total value, then distribute it to the bars every frame
        DOTween.To(() => _targetVisualValue, x => _targetVisualValue = x, newTotalFill, _fillDuration)
            .OnUpdate(RedrawBars);
    }

    protected void RedrawBars()
    {
        for (int i = 0; i < _maxActive; i++)
        {
            float barFill = Mathf.Clamp(_targetVisualValue - i, 0f, 1f);
            _energySliders[i].value = barFill;
        }
    }
}
