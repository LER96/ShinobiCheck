using UnityEngine;

public class CharacterAnimationHandler : MonoBehaviour
{
    [SerializeField] protected Animator _animator;
    [SerializeField] protected Character _character;
    public Character Character { get => _character; set=> _character= value; }


    public virtual void PlayAnimation(string name)
    {
        _animator.Play(name);
    }

    public virtual void StartAnimation()
    {
        
    }

    public  virtual void EndAnimation()
    {

    }
}
