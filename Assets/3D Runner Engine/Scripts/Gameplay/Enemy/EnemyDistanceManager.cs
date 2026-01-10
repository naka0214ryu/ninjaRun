using UnityEngine;
using System.Collections.Generic;

public class EnemyDistanceManager : MonoBehaviour
{
    public static EnemyDistanceManager instance { get; private set; }

    [Tooltip("この距離よりプレイヤーに近いと攻撃をやめる")]
    public float stopShootingDistance = 8f;

    private float stopShootingDistanceSqr;
    private readonly List<EnemyController> activeEnemies = new();

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        stopShootingDistanceSqr =
            stopShootingDistance * stopShootingDistance;
    }

    public void RegisterEnemy(EnemyController enemy)
    {
        if (!activeEnemies.Contains(enemy))
        {
            activeEnemies.Add(enemy);
            enemy.SetTooClose(true);
        }
    }

    public void UnregisterEnemy(EnemyController enemy)
    {
        activeEnemies.Remove(enemy);
    }

    void Update()
    {
        if (D3Controller.instace == null) return;

        Vector3 playerPos =
            D3Controller.instace.transform.position;

        for (int i = activeEnemies.Count - 1; i >= 0; i--)
        {
            var enemy = activeEnemies[i];
            if (enemy == null || !enemy.gameObject.activeInHierarchy)
            {
                activeEnemies.RemoveAt(i);
                continue;
            }

            float sqrDist =
                (enemy.transform.position - playerPos).sqrMagnitude;

            enemy.SetTooClose(
                sqrDist < stopShootingDistanceSqr
            );
        }
    }
}
