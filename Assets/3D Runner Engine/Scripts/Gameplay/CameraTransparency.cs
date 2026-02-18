using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class D3CameraTransparency : MonoBehaviour
{
    public Transform target; // 追跡するプレイヤー
    public LayerMask obstacleLayer; // 障害物として判定するレイヤー
    public float transparencyAlpha = 0.3f; // 透明化時のアルファ値
    public float fadeSpeed = 5f; // フェード速度
    public float sphereRadius = 0.5f; // 判定の太さ（半径）
    public Vector3 targetOffset = new Vector3(0, 1.0f, 0); // ターゲットの中心オフセット

    private Dictionary<Renderer, TransparentObject> _allTransparentObjects = new Dictionary<Renderer, TransparentObject>();

    [System.Serializable]
    public class TransparentObject
    {
        public Renderer renderer;
        public Material[] originalMaterials;
        public Material[] transparentMaterials;
        public float currentAlpha;
        public bool isObstructing;
        public bool usingTransparentMats;
        public float lastObstructedTime; // 最後に遮蔽判定された時間（チカチカ防止用）

        public TransparentObject(Renderer r)
        {
            renderer = r;
            originalMaterials = r.sharedMaterials;
            transparentMaterials = new Material[originalMaterials.Length];
            currentAlpha = 1.0f; // 最初は完全に不透明
            isObstructing = true;
            lastObstructedTime = Time.time;

            for (int i = 0; i < originalMaterials.Length; i++)
            {
                // マテリアルのコピーを作成
                Material mat = new Material(originalMaterials[i]);
                SetupMaterialForTransparency(mat);
                transparentMaterials[i] = mat;
            }
        }

        private void SetupMaterialForTransparency(Material mat)
        {
            // Unlit/Textureなどの場合、Standardシェーダーに変更して透明化を可能にする
            if (mat.shader.name == "Unlit/Texture")
            {
                mat.shader = Shader.Find("Standard");
            }

            // Standard ShaderをFadeモードに設定
            mat.SetFloat("_Mode", 2); // 2 is Fade
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
        }

        public void UpdateAlpha(float targetAlpha, float speed)
        {
            currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, speed * Time.deltaTime);
            
            // マテリアル切り替え（ヒステリシスを持たせても良いが、現状はアルファ値で判定）
            if (currentAlpha < 0.99f && !usingTransparentMats)
            {
                 renderer.sharedMaterials = transparentMaterials;
                 usingTransparentMats = true;
            }
            else if (currentAlpha >= 0.99f && usingTransparentMats)
            {
                 renderer.sharedMaterials = originalMaterials;
                 usingTransparentMats = false;
            }

            if (usingTransparentMats)
            {
                foreach (Material mat in transparentMaterials)
                {
                    if (mat.HasProperty("_Color"))
                    {
                        Color c = mat.color;
                        c.a = currentAlpha;
                        mat.color = c;
                    }
                }
            }
        }
    }

    void Start()
    {
        if (target == null && D3CameraFollow.Instance != null && D3CameraFollow.Instance.target != null)
        {
            target = D3CameraFollow.Instance.target;
        }

        if (obstacleLayer == 0)
        {
             // Player, Ignore Raycast, UIを除く全て
             obstacleLayer = ~(1 << LayerMask.NameToLayer("Player") | 1 << LayerMask.NameToLayer("Ignore Raycast") | 1 << LayerMask.NameToLayer("UI"));
        }
    }

    void LateUpdate()
    {
        if (!target)
        {
             if (D3CameraFollow.Instance != null) target = D3CameraFollow.Instance.target;
             if (!target) return;
        }

        // ターゲットの中心（足元＋オフセット）を狙う
        Vector3 targetPos = target.position;
        Vector3 direction = targetPos - transform.position;
        float distance = direction.magnitude;

        // SphereCastAllで太い判定を行う
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, sphereRadius, direction, distance, obstacleLayer);
        HashSet<Renderer> hitRenderers = new HashSet<Renderer>();

        // デバッグ用（シーンビューで確認可能）
        // Debug.DrawRay(transform.position, direction, Color.red);

        foreach (RaycastHit hit in hits)
        {
            Renderer r = hit.collider.GetComponent<Renderer>();
            if (r != null)
            {
                hitRenderers.Add(r);
                if (!_allTransparentObjects.ContainsKey(r))
                {
                    _allTransparentObjects.Add(r, new TransparentObject(r));
                }
                
                // 遮蔽判定されたら時間を更新
                var obj = _allTransparentObjects[r];
                obj.isObstructing = true;
                obj.lastObstructedTime = Time.time;
            }
        }

        List<Renderer> toRemove = new List<Renderer>();

        foreach (var kvp in _allTransparentObjects)
        {
            TransparentObject obj = kvp.Value;
            
            // 今回ヒットしなかった場合
            if (!hitRenderers.Contains(obj.renderer))
            {
                // ヒステリシス：最後に遮蔽されてから一定時間(0.2秒)経過するまでは「遮蔽中」とみなす（チカチカ防止）
                if (Time.time - obj.lastObstructedTime > 0.2f)
                {
                    obj.isObstructing = false;
                }
            }

            if (obj.renderer == null)
            {
                toRemove.Add(kvp.Key);
                continue;
            }

            if (obj.isObstructing)
            {
                obj.UpdateAlpha(transparencyAlpha, fadeSpeed);
            }
            else
            {
                obj.UpdateAlpha(1.0f, fadeSpeed);
                // 完全に透明でなくなったら管理から外す
                if (obj.currentAlpha >= 1.0f)
                {
                     toRemove.Add(kvp.Key);
                }
            }
        }

        foreach (Renderer r in toRemove)
        {
            _allTransparentObjects.Remove(r);
        }
    }
}
