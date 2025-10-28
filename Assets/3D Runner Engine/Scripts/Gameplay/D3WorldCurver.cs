using UnityEngine;

[ExecuteAlways]
[System.Serializable]
public class D3WorldCurver : MonoBehaviour
{
    [HideInInspector] public Vector3 Curvature = new Vector3(0, 5f, 0);
    [HideInInspector] public float Distance = 1;
    [HideInInspector] public float CurvatureScaleUnit = 1000f;

    int CurvatureID;
    int DistanceID;

    public static D3WorldCurver WorldCurver;

    void OnEnable()
    {
        WorldCurver = this;
        CurvatureID = Shader.PropertyToID("_Curvature");
        DistanceID = Shader.PropertyToID("_Distance");
        PushGlobals();
    }

    void Update()
    {
        PushGlobals();
    }

    void PushGlobals()
    {
        Vector3 curvature = CurvatureScaleUnit == 0 ? Curvature : Curvature / CurvatureScaleUnit;
        Shader.SetGlobalVector(CurvatureID, curvature);
        Shader.SetGlobalFloat(DistanceID, Distance);
    }
}
