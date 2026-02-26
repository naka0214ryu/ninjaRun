using UnityEngine;

public class EnemyController : MonoBehaviour
{
    [Tooltip("敵の体力。0になると消滅します。")]
    public int hp = 3;

    private int maxHp;

    private Vector3 lastPosition;

    public bool isTriggered = false; // Trigger範囲内か
    public bool isTooClose = false;  // プレイヤーに近すぎるか

    [Tooltip("ドロップするアイテムのプレハブをここに設定します")]
    public GameObject[] dropItems;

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
        isTriggered = false;
        isTooClose = false;
        if (EnemyDistanceManager.instance != null) 
            EnemyDistanceManager.instance.UnregisterEnemy(this);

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

    public void SetTooClose(bool tooClose)
    {
        isTooClose = tooClose;
    }

    // 敵を削除する
    private void DeleteEnemy()
    {
        // アイテムドロップ処理
        DropItem();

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

    // アイテムドロップ処理
    private void DropItem()
    {
        // アイテムドロップ処理 (1/3の確率)
        if (dropItems != null && dropItems.Length > 0 && Random.Range(0, 3) == 0)
        {
            Debug.Log("drop");
            int index = Random.Range(0, dropItems.Length);
            GameObject droppedItem = Instantiate(dropItems[index], transform.position, Quaternion.identity);

            // ドロップしたアイテムをアクティブにする
            D3Item itemScript = droppedItem.GetComponent<D3Item>();
            if (itemScript != null)
            {
                itemScript.itemActive = true;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("EnemyStartUp"))
        {
            isTriggered = true;
            if (EnemyDistanceManager.instance != null) 
                EnemyDistanceManager.instance.RegisterEnemy(this);
        }

        if (other.CompareTag("PlayerBullet"))
        {
            hp--;

            // 弾を削除
            Destroy(other.gameObject);

            // 敵HP0
            if (hp <= 0)
            {
                DeleteEnemy();
            }
        }
        else if (other.CompareTag("Player"))
        {
            hp = 0;

            // プレイヤーが直接ぶつかってきた場合
            // D3Item.ItemGet(NormalEnemy)で処理されるが、ここでAttackアニメーションを再生する
            if (D3Controller.instace != null)
            {
                var animManager = D3Controller.instace.GetComponent<D3AnimationManager>();
                if (animManager != null && animManager.m_Animator != null)
                {
                    animManager.m_Animator.PlayInFixedTime("Attack");
                }
            }

            DeleteEnemy();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("EnemyStartUp"))
        {
            isTriggered = false;
            if (EnemyDistanceManager.instance != null) 
                EnemyDistanceManager.instance.UnregisterEnemy(this);
        }
    }
}
