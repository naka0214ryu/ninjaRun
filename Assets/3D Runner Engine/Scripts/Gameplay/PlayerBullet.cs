using UnityEngine;

public class PlayerBullet : MonoBehaviour
{
    // 追尾対象の敵
    private Transform target;
    // 弾の飛行速度
    private float speed = 45f; // 高速で飛ぶ

    // 初期化メソッド：PlayerShootからターゲットを受け取る
    public void Initialize(GameObject enemyTarget)
    {
        if (enemyTarget != null)
        {
            target = enemyTarget.transform;
        }
    }

    void Update()
    {
        // ターゲットが存在する場合、ターゲットに向かって移動
        if (target != null)
        {
            // ターゲットの方向を向く（足元ではなく中心を狙うためにYに0.5を加算）
            transform.LookAt(target.position + new Vector3(0, 0.5f, 0));
            // 前方に移動
            transform.Translate(Vector3.forward * speed * Time.deltaTime);
        }
        else
        {
            // ターゲットが消滅した場合（例：他の要因で破壊された）、そのまま直進するか、自身を破棄する
            // ここではそのまま直進させ、一定時間後に消えるようにするなどの処理が考えられるが、
            // シンプルに直進させる（あるいは即破棄でもよい）
            transform.Translate(Vector3.forward * speed * Time.deltaTime);
            
            // 画面外に出続けるのを防ぐため、ターゲットロスト後一定時間で消す処理などを入れても良い
            // 今回はとりあえずそのまま走らせる（またはDestroy(gameObject)してもよい）
            Destroy(gameObject, 2.0f); // ターゲットを見失ったら2秒後に消滅
        }
    }

    // 衝突判定
    void OnTriggerEnter(Collider other)
    {
        // タグがEnemyのオブジェクトに当たったら
        if (other.CompareTag("Enemy"))
        {
            // ここで敵にダメージを与える処理などを呼ぶことも可能
            // 例: other.GetComponent<EnemyScript>().TakeDamage();

            // 弾自身を消去
            Destroy(gameObject);
        }
    }
}
