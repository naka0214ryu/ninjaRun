using UnityEngine;
using System.Collections;

public class DemoBossCon : MonoBehaviour
{

    public GameObject bulletPrefab;
    public float shootInterval = 1.5f;  // 射撃間隔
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
            yield return new WaitForSeconds(shootInterval);
            switch(bossController.currentStep)
            {
                case 0:
                    Shoot();
                    break;

                default:
                    Shoot2();
                    break;
            }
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

            rotateDir *= -1; // 次回は逆回転
        }
    }

    private void Shoot2()
    {

    }
}
