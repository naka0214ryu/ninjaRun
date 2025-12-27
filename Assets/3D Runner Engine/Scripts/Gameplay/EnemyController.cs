using UnityEngine;

public class EnemyController : MonoBehaviour
{
    [Tooltip("敵の体力。0になると消滅します。")]
    public int hp = 3;

    private int maxHp;

    private Vector3 lastPosition;

    void Start()
    {
        lastPosition = transform.position;
        maxHp = hp;
    }

    void Update()
    {
        // オブジェクトプールでの移動検知（長距離移動したらリセットとみなす）
        if (Vector3.Distance(transform.position, lastPosition) > 50f)
        {
            ResetEnemy();
        }
        lastPosition = transform.position;
    }

    // 敵の状態を初期化する
    public void ResetEnemy()
    {
        hp = maxHp > 0 ? maxHp : 3; // maxHpが不正なら3にする

        var col = GetComponent<Collider>();
        if (col != null) col.enabled = true;

        var renderers = GetComponentsInChildren<Renderer>(true);
        foreach (var r in renderers)
        {
            r.enabled = true;
        }
    }

    void OnEnable()
    {
        // OnEnableでも一応呼んでおく
        ResetEnemy();
    }

    private void OnTriggerEnter(Collider other)
    {

        if (other.CompareTag("PlayerBullet"))
        {
            hp--;

            // 弾を削除
            Destroy(other.gameObject);

            if (hp <= 0)
            {
                // コライダーを無効化（当たり判定を消す）
                var col = GetComponent<Collider>();
                if (col != null) col.enabled = false;

                // 全ての子要素のレンダラーを無効化（見た目を消す）
                var renderers = GetComponentsInChildren<Renderer>();
                foreach (var r in renderers)
                {
                    r.enabled = false;
                }
            }
        }
    }
}
