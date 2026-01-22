using UnityEngine;

public class PlayerAnimationHandler : CharacterAnimationHandler
{
    Player _player;
    private float _duration;

    protected override void SetCharacter(Character character)
    {
        if (character is Player)
            _player = (Player)character;
    }
    public void MoveAnimation()
    {
        if (_player == null) return;
        _player.MoveToTile(_duration);
    }

    public void Roll()
    {
        _duration = (40/30) / _animator.speed;
    }

    public void JumpKill()
    {
        _duration = (40 / 30) / _animator.speed;
        MoveAnimation();
    }

    public void JumpOver()
    {
        _duration = (59/30)/_animator.speed;
        MoveAnimation();
    }

    public void Attack()
    {
        if (_player == null) return;
        _player.Attack();
    }
}
