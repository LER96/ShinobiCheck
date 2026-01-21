using UnityEngine;

public abstract class VisionEffectSO : SkillEffectSO
{
    // Instead of modifying player stats, this "Injects" behavior into the enemies
    public abstract void ApplyVisionLogic(BaseEnemy enemy);
}
