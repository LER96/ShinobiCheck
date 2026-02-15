using UnityEngine;

[ExecuteInEditMode]
public class MaskPositionUpdater : MonoBehaviour
{
    [SerializeField] private float radius;
    [SerializeField] private float _radiusOffset;
    [SerializeField] private float softness;

    public float Radius { get=> radius; set=>radius = value;}

    void Update()
    {
        Shader.SetGlobalVector("_GlobalMaskCenter", transform.position);
        Shader.SetGlobalFloat("_GlobalMaskRadius", radius+_radiusOffset);
        Shader.SetGlobalFloat("_GlobalMaskSoftness", softness);
    }

}
