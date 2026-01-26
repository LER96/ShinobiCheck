using UnityEngine;

[ExecuteInEditMode]
public class MaskPositionUpdater : MonoBehaviour
{
    [SerializeField] private float radius = 5f;
    [SerializeField] private float softness = 1.5f;

    public float Radius { get=> radius; set=>radius = value;}

    void Update()
    {
        Shader.SetGlobalFloat("_GlobalMaskHeightCutoff", transform.position.y + 2.0f);
        // This links the HLSL variables to your Player's position
        Shader.SetGlobalVector("_GlobalMaskCenter", transform.position);
        Shader.SetGlobalFloat("_GlobalMaskRadius", radius);
        Shader.SetGlobalFloat("_GlobalMaskSoftness", softness);
    }

}
