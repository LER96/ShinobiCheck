using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class UIBars : MonoBehaviour
{
    [SerializeField] protected Image _backGroundImg;
    [SerializeField] protected Image _fillImg;
    [SerializeField] protected Slider _energySlider;
    [SerializeField] protected float _fillDuration;
    protected float _currentFill;

    public virtual void SetBackGround(Sprite bg)
    {
        _backGroundImg.sprite = bg;
        _fillImg.sprite = bg;
    }

    public virtual void UpdateSlider(float ratio)
    {
        _currentFill = _energySlider.value;
        DOTween.To(() => _currentFill, x => _currentFill = x, ratio, _fillDuration).OnUpdate(() => { SetBarInfo(_currentFill); });
    }

    protected virtual void SetBarInfo(float value)
    {
        _energySlider.value = value;
    }
}
