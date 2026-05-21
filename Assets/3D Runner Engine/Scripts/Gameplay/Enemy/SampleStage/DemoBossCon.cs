using UnityEngine;
using System.Collections;

public class DemoBossCon : MonoBehaviour
{
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private GameObject bulletPrefab2; // Added for Shoot2
    [SerializeField] private float shootInterval = 2f;  // 射撃間隔
    private Transform playerTransform;
    private BossController bossController;

    private int rotateDir = 1; // ← 追加（1 / -1 を交互）

    void Start()
    {
        bossController = GetComponent<BossController>();

        StartCoroutine(ShootingRoutine());
    }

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

    }

    IEnumerator ShootingRoutine()
    {
        while (true)
        {
            if (bossController.currentStep == 0)
            {
                yield return new WaitForSeconds(shootInterval);
                // ステップがまだ0であることを確認してから撃つ (フェーズ以降時の同時発射防止)
                if (bossController.currentStep == 0)
                {
                    Shoot();
                }
            }
            else
            {
                // Stepが0以外の時は Shoot2のシーケンスを実行
                yield return StartCoroutine(Shoot2Sequence());
            }
        }
    }

    // 新しいShoot2のシーケンス
    IEnumerator Shoot2Sequence()
    {
        // 1. 三角形の弾達は三回連続で出てきてその後１秒のインターバルがある。これを二回やった後に...
        for (int set = 0; set < 2; set++)
        {
            for (int i = 0; i < 3; i++)
            {
                FireTriangle();
                yield return new WaitForSeconds(0.3f); // 3回連続の間の短い間隔
            }
            
            // "三角攻撃を一波やるごとに動く" -> 3連射し終わったら動く
            if (bossController != null)
            {
                bossController.MoveRandom();
            }

            yield return new WaitForSeconds(1.0f); // 1秒のインターバル
        }

        // 2. 時計回りと逆時計回りの二方向に弾を出す（三回転）
        // 15度ずつ打っていく方向が変わる
        // 3回転 = 360 * 3 = 1080度
        float targetTotalAngle = 1080f;
        float currentAngle = 0f;
        float angleStep = 10f; 
        
        float fireRate = 0.025f; // 発射間隔
        float fireTimer = 0f;

        while (currentAngle < targetTotalAngle)
        {
            fireTimer += Time.deltaTime;

            if (fireTimer >= fireRate)
            {
                FireSpiral(currentAngle);
                
                // 打つたびに角度を変える
                currentAngle += angleStep;
                
                fireTimer = 0f;
            }
            yield return null;
        }
        
        // 終わったらループ（ShootingRoutineに戻るため、再びここが呼ばれる）
    }


    void Shoot()
    {
        if (bulletPrefab != null && playerTransform != null)
        {
            // 弾丸をボスよりやや前方/下方に出現させる
            Vector3 spawnPos = transform.position + Vector3.back * 2f;
            GameObject bullet = Instantiate(bulletPrefab, spawnPos, Quaternion.identity);

            // 弾丸の方向をプレイヤーに向けて設定
            bullet.transform.LookAt(playerTransform);

            // 子オブジェクトに付いている Rotate を取得
            Rotate rotate = bullet.GetComponentInChildren<Rotate>();
            if (rotate != null)
            {
                rotate.SetDirection(rotateDir);
            }

            rotateDir *= -1; // 次回は逆回転
        }
    }

    // 三角形攻撃の実装
    private void FireTriangle()
    {
        if (bulletPrefab2 != null)
        {
            // 高さ調整 (地面に埋まらないように +1.0f -> +0.5fに修正)
            Vector3 basePos = transform.position + Vector3.back * 2f + Vector3.up * 0.5f;
            
            // まっすぐの方向 (Vector3.back)
            Quaternion lookRot = Quaternion.LookRotation(Vector3.back);

            // V字フォーメーション (三角形の底面が無い形)
            Vector2[] offsets = new Vector2[]
            {
                new Vector2(0, 0),      // Tip
                new Vector2(-0.5f, -0.5f),  // Back Left 1
                new Vector2(0.5f, -0.5f),   // Back Right 1
                new Vector2(-1f, -1f),  // Back Left 2
                new Vector2(1f, -1f)    // Back Right 2
            };

            float spacing = 1.0f; // 間隔

            foreach (var offset in offsets)
            {
                Vector3 worldOffset = lookRot * new Vector3(offset.x * spacing, 0, offset.y * spacing);
                Vector3 spawnPos = basePos + worldOffset;
                Instantiate(bulletPrefab2, spawnPos, lookRot);
            }
        }
    }

    // スパイラル攻撃の実装
    private void FireSpiral(float currentAngle)
    {
        if (bulletPrefab2 != null) // Shoot2用のPrefabを使用
        {
            Vector3 basePos = transform.position + Vector3.back * 2f + Vector3.up * 0.5f;

            // 時計回り (CW)
            Quaternion rotCW = Quaternion.Euler(0, currentAngle, 0);
            GameObject bullet = Instantiate(bulletPrefab2, basePos, rotCW);
            bullet.GetComponent<EnemyBulletController>().speed = 20f; // 速度調整

            // 逆時計回り (CCW) - 角度を反転、あるいは位相をずらす
            Quaternion rotCCW = Quaternion.Euler(0, -currentAngle, 0);
            GameObject Rebullet = Instantiate(bulletPrefab2, basePos, rotCCW);
            Rebullet.GetComponent<EnemyBulletController>().speed = 20f; // 速度調整
        }
    }
}
