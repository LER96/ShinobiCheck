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
        _duration = 1.5f;
    }

    public void JumpKill()
    {
        _duration = 53 / 30;
        MoveAnimation();
    }

    public void Attack()
    {
        if (_player == null) return;
        _player.Attack();
    }
}
