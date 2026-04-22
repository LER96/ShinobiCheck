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

    public float Radius { get=> radius; set=>radius = value;}

    void Update()
    {
        Shader.SetGlobalVector("_GlobalMaskCenter", transform.position);
        Shader.SetGlobalFloat("_GlobalMaskRadius", radius+_radiusOffset);
        Shader.SetGlobalFloat("_GlobalMaskSoftness", softness);

        Shader.SetGlobalFloat("_WobbleStrength", _wobbleStrength);
        Shader.SetGlobalFloat("_WobbleSpeed", _wobbleSpeed);
        Shader.SetGlobalFloat("_WobbleScale", _wobbleSize);

        //    _WobbleStrength;
        //_WobbleSpeed;
        //_WobbleScale;
    }

}
