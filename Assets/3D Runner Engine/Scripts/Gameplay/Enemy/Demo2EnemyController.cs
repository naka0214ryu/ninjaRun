using UnityEngine;

public class Demo2EnemyController : MonoBehaviour
{
    public GameObject enemyBulletPrefab;
    public float shootInterval = 2.0f;

    private float shootTimer;
    private EnemyController enemyController;

    void Start()
    {
        enemyController = GetComponent<EnemyController>();
        shootTimer = shootInterval;
    }

    void Update()
    {
        if (!enemyController.isTriggered) return;
        if (enemyController.isTooClose) return;
        if (enemyController.hp <= 0) return;

        shootTimer += Time.deltaTime;
        if (shootTimer >= shootInterval)
        {
            Shoot();
            shootTimer = 0f;
        }
    }

    void Shoot()
    {
        if (enemyBulletPrefab == null) return;

        Vector3 basePos =
            transform.position +
            transform.forward * 1.0f +
            Vector3.up * 0.5f;

        Quaternion rot =
            transform.rotation * Quaternion.Euler(0, 180, 0);

        Instantiate(enemyBulletPrefab, basePos, rot);
    }
}