using UnityEngine;

public class CharacterAnimationHandler : MonoBehaviour
{
    [SerializeField] protected Animator _animator;
    [SerializeField] protected Character _character;
    public Character Character { get => _character; set=> SetCharacter(value); }


    public virtual void PlayAnimation(string name)
    {
        _animator.Play(name);
    }

    protected virtual void SetCharacter(Character character)
    {
        if(character is Player)
            _character = (Player)character;
        else
            _character= (BaseEnemy) character;
    }

    public virtual void StartAnimation()
    {
        
    }

    public  virtual void EndAnimation()
    {

    }
}
