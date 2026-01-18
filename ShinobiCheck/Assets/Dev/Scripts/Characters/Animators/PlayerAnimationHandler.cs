using UnityEngine;

public class PlayerAnimationHandler : CharacterAnimationHandler
{
    Player _player;
    private float _duration;
    public void MoveAnimation()
    {
        _player = (Player)_character;
        if (_player == null) return;
        _player.MoveToTile(_duration);
    }

    public void Roll()
    {
        _duration = 1.5f;
    }

    public void Attack()
    {
        _duration = 40 / 30;
        if (_player == null) return;
        _player.Attack();
    }
}
