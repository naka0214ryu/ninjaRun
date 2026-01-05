using UnityEngine;

public class EnemyBulletController : MonoBehaviour
{
    public float speed = 10f;

    void Start()
    {
    }

    void Update()
    {
        // 前進 (基本的な動き)
        transform.Translate(Vector3.forward * speed * Time.deltaTime);

        // 破壊条件チェック
        // x座標が10以上か-10以下
        if (transform.position.x >= 10f || transform.position.x <= -10f) { 
            DestroySelf();
            return;
        }
    }

    // 安全に破棄するためのメソッド
    public void DestroySelf()
    {
        // 子要素のパーティクルシステムを取得し、親から切り離して自然消滅させる
        foreach (var p in GetComponentsInChildren<ParticleSystem>())
        {
            p.transform.parent = null; // 親子関係解除
            p.Stop(); // 放出停止
            
            // パーティクルの寿命に合わせて削除（念のため長めに設定するか、duration + lifetimeで計算）
            // mainモジュールへのアクセス
            var main = p.main;
            float destroyTime = main.duration + main.startLifetime.constantMax;
            
            Destroy(p.gameObject, destroyTime);
        }

        // 本体を削除
        Destroy(gameObject);
    }

    void OnTriggerExit(Collider other)
    {
        // EnemyStartUpタグのトリガーを出たら消える
        if (other.CompareTag("EnemyStartUp"))
        {
            DestroySelf();
        }
    }
}
