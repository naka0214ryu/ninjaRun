using UnityEngine;

public class EnemyBulletController : MonoBehaviour
{
    public float speed = 10f;

    void Start()
    {
    }

    void Update()
    {
        // 前進 (基本的な動き)
        transform.Translate(Vector3.forward * speed * Time.deltaTime);

        // 破壊条件チェック
        // x座標が10以上か-10以下
        if (transform.position.x >= 10f || transform.position.x <= -10f)
        {
            Destroy(gameObject);
            return;
        }
    }

    void OnTriggerExit(Collider other)
    {
        // EnemyStartUpタグのトリガーを出たら消える
        if (other.CompareTag("EnemyStartUp"))
        {
            Destroy(gameObject);
        }
    }
}
