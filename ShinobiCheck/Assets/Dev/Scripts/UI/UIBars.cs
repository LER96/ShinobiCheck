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
    
    private Tween _currentFillTween;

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
        _currentFillTween?.Kill();
        _currentFillTween = DOTween.To(() => _targetVisualValue, x => _targetVisualValue = x, ratio, _fillDuration)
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
