using UnityEngine;

[ExecuteInEditMode]
public class MaskPositionUpdater : MonoBehaviour
{
    [Header("Mask")]
    [SerializeField] private float radius;
    [SerializeField] private float _radiusOffset;
    [SerializeField] private float softness;

    [Header("Fog")]
    [SerializeField] private float _wobbleStrength;
    [SerializeField] private float _wobbleSpeed;
    [SerializeField] private float _wobbleSize;
    
    private static readonly int GlobalMaskCenterId = Shader.PropertyToID("_GlobalMaskCenter");
    private static readonly int GlobalMaskRadiusId = Shader.PropertyToID("_GlobalMaskRadius");
    private static readonly int GlobalMaskSoftnessId = Shader.PropertyToID("_GlobalMaskSoftness");                   
    private static readonly int WobbleStrengthId = Shader.PropertyToID("_WobbleStrength");
    private static readonly int WobbleSpeedId = Shader.PropertyToID("_WobbleSpeed");
    private static readonly int WobbleScaleId = Shader.PropertyToID("_WobbleScale");
    

    public float Radius { get=> radius; set=>radius = value;}

    // What the fog hole is centred on. Falls back to this object, e.g. in edit mode.
    public Transform Center { get; set; }

    // Nobody left to light the level, so show all of it again (see GlobalRadiusMask).
    private void OnDestroy() => Shader.SetGlobalFloat(GlobalMaskRadiusId, 0f);

    void Update()
    {
        Shader.SetGlobalVector(GlobalMaskCenterId, Center ? Center.position : transform.position);
        Shader.SetGlobalFloat(GlobalMaskRadiusId, radius+_radiusOffset);
        Shader.SetGlobalFloat(GlobalMaskSoftnessId, softness);

        Shader.SetGlobalFloat(WobbleStrengthId, _wobbleStrength);
        Shader.SetGlobalFloat(WobbleSpeedId, _wobbleSpeed);
        Shader.SetGlobalFloat(WobbleScaleId, _wobbleSize);
        
        /*Shader.SetGlobalVector("_GlobalMaskCenter", transform.position);
        Shader.SetGlobalFloat("_GlobalMaskRadius", radius+_radiusOffset);
        Shader.SetGlobalFloat("_GlobalMaskSoftness", softness);

        Shader.SetGlobalFloat("_WobbleStrength", _wobbleStrength);
        Shader.SetGlobalFloat("_WobbleSpeed", _wobbleSpeed);
        Shader.SetGlobalFloat("_WobbleScale", _wobbleSize);*/
        
    }

}
