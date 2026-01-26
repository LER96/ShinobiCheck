using UnityEngine;

public interface IDamageable
{
    public void ApplyDamage(Character character);
    public void TakeDamage(float takeDamage);
}
