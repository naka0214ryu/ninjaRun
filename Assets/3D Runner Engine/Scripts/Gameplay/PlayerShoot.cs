using UnityEngine;

public class PlayerShoot : MonoBehaviour
{
    // 弾のプレハブ
    public GameObject playerBulletPrefab;

    // クールタイム（秒）
    private float cooldownTime = 0.4f;
    // クールタイム計測用タイマー
    private float currentCooldown = 0f;

    // 索敵範囲の設定
    // プレイヤーの前方、Z軸方向に35メートル、X軸はプレイヤーとほぼ同じ範囲（少し余裕を持たせる）
    // Physics.OverlapBoxは中心点とハーフサイズを指定するため、中心は前方17.5m、ハーフサイズはZ=17.5
    private Vector3 detectionCenter = new Vector3(0, 0, 17.5f);
    private Vector3 detectionHalfSize = new Vector3(0.5f, 5f, 17.5f); // X幅は適宜調整、高さもカバー

    void Update()
    {
        // クールタイムの更新
        if (currentCooldown > 0)
        {
            currentCooldown -= Time.deltaTime;
        }

        // クールタイムが明けている場合、索敵と発射を行う
        if (currentCooldown <= 0)
        {
            DetectAndShoot();
        }
    }

    void DetectAndShoot()
    {
        // プレイヤーの前方を中心とした位置と回転
        Vector3 center = transform.TransformPoint(detectionCenter);
        
        // 指定範囲内のコライダーを取得（Triggerも検出するように設定）
        // 第4引数はレイヤーマスク（全て）、第5引数でTriggerも検出するように指定
        Collider[] hitColliders = Physics.OverlapBox(center, detectionHalfSize, transform.rotation, Physics.AllLayers, QueryTriggerInteraction.Collide);

        GameObject nearestEnemy = null;
        float minDistance = float.MaxValue;

        foreach (var hitCollider in hitColliders)
        {
            // タグがEnemyのものだけを対象にする
            if (hitCollider.CompareTag("Enemy"))
            {
                float distance = Vector3.Distance(transform.position, hitCollider.transform.position);
                // 最も近い敵を探す
                if (distance < minDistance)
                {
                    minDistance = distance;
                    nearestEnemy = hitCollider.gameObject;
                }
            }
        }

        // 敵が見つかった場合、弾を発射する
        if (nearestEnemy != null)
        {
            Shoot(nearestEnemy);
        }
    }

    void Shoot(GameObject target)
    {
        if (playerBulletPrefab == null)
        {
            return; // プレハブが設定されていない場合は何もしない
        }

        // 弾を生成（足元ではなく少し上から出現させるためにYに0.5を加算）
        GameObject bullet = Instantiate(playerBulletPrefab, transform.position + new Vector3(0, 0.5f, 0), transform.rotation);
        
        // PlayerBulletスクリプトを取得し、ターゲットを渡す
        PlayerBullet bulletScript = bullet.GetComponent<PlayerBullet>();
        if (bulletScript != null)
        {
            bulletScript.Initialize(target);
        }

        // クールタイムを設定
        currentCooldown = cooldownTime;
    }

    // デバッグ用：シーンビューで索敵範囲を表示
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Matrix4x4 rotationMatrix = Matrix4x4.TRS(transform.TransformPoint(detectionCenter), transform.rotation, transform.lossyScale);
        Gizmos.matrix = rotationMatrix;
        Gizmos.DrawWireCube(Vector3.zero, detectionHalfSize * 2);
    }
}
