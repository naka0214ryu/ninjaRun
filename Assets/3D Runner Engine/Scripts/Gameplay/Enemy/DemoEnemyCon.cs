using UnityEngine;

public class DemoEnemyCon : MonoBehaviour
{
    public GameObject enemyBulletPrefab;
    public float shootInterval = 2.0f; // 発射間隔
    private float bulletSpacing = 1f; // 弾と弾の間隔
    private float shootTimer;
    EnemyController enemyController;

    void Start()
    {
        enemyController = GetComponent<EnemyController>();
        if (enemyController != null)
        {
            shootTimer = shootInterval; // 最初はすぐに撃てるようにする、あるいは待つなら0
        }
    }

    void Update()
    {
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
            // 敵の少し前から発射
            Vector3 basePos = transform.position + transform.forward * 1.0f + Vector3.up * 0.5f;
            Quaternion rot = transform.rotation * Quaternion.Euler(0, 180, 0);

            // 5発発射
            for (int i = 0; i < 5; i++)
            {
                // i=0:-2, i=1:-1, i=2:0, i=3:1, i=4:2 のオフセット
                float offset = (i - 2) * bulletSpacing;

                Vector3 spawnPos = basePos + transform.right * offset;
                Instantiate(enemyBulletPrefab, spawnPos, rot);
            }
        }
    }
}
