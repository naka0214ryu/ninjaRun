using UnityEngine;

public class DemoEnemyCon : MonoBehaviour
{
    public GameObject enemyBulletPrefab;
    private EnemyController enemyController;
    public float shootInterval = 2.0f; // 発射間隔
    private float shootTimer;
    private bool canShoot = false;

    void Start()
    {
        shootTimer = shootInterval;

        enemyController = GetComponent<EnemyController>();
    }

    void Update()
    {
        // 発射可能な状態なら弾を打ちタイマーを進める
        if (canShoot)
        {
            shootTimer += Time.deltaTime;
            if (shootTimer >= shootInterval)
            {
                Shoot();
                shootTimer = 0;
            }
        }

        // 敵のHPが0以下になったら発射を停止
        if (enemyController.hp <= 0)
        {
            canShoot = false; // 敵が倒れたら発射を停止
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("EnemyStartUp"))
        {
            canShoot = true; // 敵が有効範囲に入ったら発射を開始
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("EnemyStartUp"))
        {
            canShoot = false; // 敵が有効範囲から出たら発射を停止
        }
    }

    void Shoot()
    {
        if (enemyBulletPrefab != null)
        {
            // 敵の少し前から発射
            Vector3 spawnPos = transform.position + transform.forward * 1.0f + Vector3.up * 1.0f; 
            // Y軸180度回転をつけて生成
            Instantiate(enemyBulletPrefab, spawnPos, transform.rotation * Quaternion.Euler(0, 180, 0));
        }
    }
}
