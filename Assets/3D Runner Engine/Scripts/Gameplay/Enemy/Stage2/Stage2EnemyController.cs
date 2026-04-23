using UnityEngine;

public class Stage2EnemyController : MonoBehaviour
{
    public GameObject enemyBulletPrefab;
    public float shootInterval = 1.0f; // 発射間隔
    private float bulletRot = 15f; // 弾と弾の間隔
    private float shootTimer;
    EnemyController enemyController;
    private Transform player;

    void Start()
    {
        enemyController = GetComponent<EnemyController>();
        if (enemyController != null)
        {
            shootTimer = shootInterval; // 最初はすぐに撃てるようにする、あるいは待つなら0
        }

        player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void Update()
    {
        // playerがまだ見つかっていない場合
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
            return;
        }

        // 発射ロジック
        if (!enemyController.isTriggered) return;
        if (enemyController.isTooClose) return;
        if (enemyController.hp <= 0) return;

        shootTimer += Time.deltaTime;
        if (shootTimer >= shootInterval)
        {
            Shoot();
            shootTimer = 0;
        }
    }

    void Shoot()
    {
        if (enemyBulletPrefab != null)
        {
            // 発射位置
            Vector3 basePos = transform.position + Vector3.up * 0.5f;

            // プレイヤー方向
            Vector3 dir = (player.position - basePos).normalized;

            // プレイヤーを向く回転
            Quaternion baseRot = Quaternion.LookRotation(dir);

            // 5発発射
            for (int i = 0; i < 5; i++)
            {
                // -2 ～ +2 の角度オフセット
                Quaternion offset = Quaternion.Euler(0, (i - 2) * bulletRot, 0);

                Instantiate(enemyBulletPrefab, basePos, baseRot * offset);
            }
        }
    }
}

