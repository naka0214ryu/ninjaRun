using UnityEngine;
using System.Collections;
using UnityEngine.UIElements;

public class D3BossController : MonoBehaviour
{
    public int maxHp = 3;
    private int hp;

    public float heightOffset = 0f;  // 浮き
    public float smoothTime = 0.1f;  // スムーズ時間
    public float sideRange = 2f;  // 移動幅 
    public float moveInterval = 2f;  // 移動インターバル

    public float shootInterval = 1.5f;  // 射撃間隔
    public GameObject bulletPrefab;

    private Transform playerTransform;
    private float targetX;
    private float moveTimer;
    private float slowSpeed;  // 減速速度

    private int rotateDir = 1; // ← 追加（1 / -1 を交互）

    void Start()
    {
        if (D3GameController.instace && D3GameController.instace.Player)
        {
            playerTransform = D3GameController.instace.Player.transform;
        }

        if (D3Controller.instace)
        {
            slowSpeed = D3Controller.instace.slowMotionSpeed; // プレイヤーの半分の速度で減速
        }

        hp = maxHp;

        StartCoroutine(ShootingRoutine());
    }

    public float MinDistance = 20f;  // 最短距離間
    public float MaxDistance = 40f;  // 最長距離間
    public float BaseSpeedRatio = 0.9f;  // 距離内での速度比率

    void Update()
    {
        if (playerTransform == null)
        {
            if (D3GameController.instace && D3GameController.instace.Player)
            {
                playerTransform = D3GameController.instace.Player.transform;
            }
            return;
        }

        float playerSpeed = D3GameAttribute.gameAttribute.speed;  // プレイヤーの速度
        float currentDistance = transform.position.z - playerTransform.position.z;  // 現在の距離
        float bossSpeed = playerSpeed;  // ボスの速度

        if (currentDistance <= MinDistance)
        {
            // 近すぎ！加速
            bossSpeed = playerSpeed;
        }
        else if (currentDistance >= MaxDistance)
        {
            // 離れすぎ！減速
            bossSpeed = slowSpeed; 
        }
        else
        {
            // 通常時
            bossSpeed = playerSpeed * BaseSpeedRatio;
        }

        // 後進
        Vector3 moveDir = Vector3.forward * bossSpeed * Time.deltaTime;
        transform.Translate(moveDir);

        // 縦位置調整
        moveTimer -= Time.deltaTime;
        if (moveTimer <= 0)
        {
            moveTimer = moveInterval;
            targetX = Random.Range(-sideRange, sideRange);
        }
        
        // 横移動
        Vector3 currentPos = transform.position;
        float newX = Mathf.Lerp(currentPos.x, targetX, 5f * Time.deltaTime);
        transform.position = new Vector3(newX, transform.position.y, transform.position.z);
    }

    IEnumerator ShootingRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(shootInterval);
            Shoot();
        }
    }

    void Shoot()
    {
        if (bulletPrefab != null)
        {
            // 弾丸をボスよりやや前方/下方に出現させる
            Vector3 spawnPos = transform.position + Vector3.back * 2f;
            GameObject bullet = Instantiate(bulletPrefab, spawnPos, Quaternion.identity);

            // 弾丸の方向をプレイヤーに向けて設定
            Vector3 direction = (playerTransform.position - spawnPos).normalized;

            // EnemyBulletControllerを再利用するか、簡易版を作成すると仮定
            // EnemyBulletControllerが単純な「前方移動」の場合、プレイヤーを見るように回転させる必要がある
            bullet.transform.LookAt(playerTransform);

            // 子オブジェクトに付いている Rotate を取得
            Rotate rotate = bullet.GetComponentInChildren<Rotate>();
            if (rotate != null)
            {
                rotate.SetDirection(rotateDir);
            }

            // 既存のEnemyBulletControllerを使用する場合、そのロジックを確認する。
            // 既存のロジックは: transform.Translate(Vector3.forward * speed * Time.deltaTime);
            // したがってLookAtは完璧に機能する。

            rotateDir *= -1; // ← 次回は逆回転
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // プレイヤーの弾に当たった場合
        if (other.CompareTag("PlayerBullet"))
        {
            hp--;

            // 弾を削除
            Destroy(other.gameObject);

            if (hp <= 0)
            {
                // Trigger Game Clear / Win
                if (D3GUIManager.instance)
                {
                    D3GUIManager.instance.WinGame();
                }

                // Stop the game (background logic)
                if (D3GameAttribute.gameAttribute)
                {
                    D3GameAttribute.gameAttribute.isPlaying = false;
                    D3GameAttribute.gameAttribute.bossTurn = false; // Optional cleanup
                }

                Destroy(gameObject);
            }
        }
    }
}
