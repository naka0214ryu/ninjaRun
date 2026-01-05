using UnityEngine;

public class DemoEnemyCon : MonoBehaviour
{
    public GameObject enemyBulletPrefab;
    private EnemyController enemyController;
    public float shootInterval = 2.0f; // 発射間隔
    private float bulletSpacing = 1f; // 弾と弾の間隔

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
            Vector3 basePos = transform.position + transform.forward * 1.0f + Vector3.up * 0.5f;
            Quaternion rot = transform.rotation * Quaternion.Euler(0, 180, 0);

            // 5発発射
            for (int i = 0; i < 5; i++)
            {
                // i=0:-2, i=1:-1, i=2:0, i=3:1, i=4:2 のオフセット
                float offset = (i - 2) * bulletSpacing;
                
                // 真横(transform.right)にずらす。敵がY軸反転してるかもしれないので要調整だが、
                // 基本的には transform.right でローカル座標系の右へずれる。
                // 弾は後ろ向き(180度回転)に飛ぶので、敵から見て右(Playerから見て左)はずらす方向として正しいか確認が必要だが、
                // とりあえず横一列になればOK。
                Vector3 spawnPos = basePos + transform.right * offset;

                Instantiate(enemyBulletPrefab, spawnPos, rot);
            }
        }
    }
}
