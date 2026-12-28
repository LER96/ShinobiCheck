using UnityEngine;

public class CharacterAnimationHandler : MonoBehaviour
{
    [SerializeField] protected Animator _animator;
    [SerializeField] protected Character _character;
    public float Speed { set => _animator.speed = value; }
    public Character Character { get => _character; set=> SetCharacter(value); }


    public virtual void PlayAnimation(string name)
    {
        _animator.Play(name, 0, 0f);      // from the start: a repeat of the clip still playing is otherwise ignored, and its events with it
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
