using System.Collections.Generic;
using UnityEngine;
using System.Collections;

public class BossController : MonoBehaviour
{
    [SerializeField] private List<int> maxHpStep = new List<int>();  // 各ステップの最大HP
    private int maxStep;
    public int currentStep = 0;
    private int hp;

    [SerializeField] private float heightOffset = 0f;  // 浮き
    [SerializeField] private float smoothTime = 0.1f;  // スムーズ時間
    [SerializeField] private float sideRange = 2f;  // 移動幅 
    [SerializeField] private float moveInterval = 2f;  // 移動インターバル

    private Transform playerTransform;
    private float targetX;
    private float moveTimer;
    private float slowSpeed;  // 減速速度

    [SerializeField] private float MinDistance = 20f;  // 最短距離間
    [SerializeField] private float MaxDistance = 40f;  // 最長距離間
    [SerializeField] private float BaseSpeedRatio = 0.9f;  // 距離内での速度比率
    [SerializeField] private float FastSpeedRatio = 1.2f;  // 近づきすぎた時の加速比率

    void Start()
    {
        if (D3GameController.instace && D3GameController.instace.Player)
        {
            playerTransform = D3GameController.instace.Player.transform;
        }

        if (D3Controller.instace)
        {
            slowSpeed = D3Controller.instace.slowMotionSpeed; // プレイヤーの半分の速度で減速
        }

        maxStep = maxHpStep.Count;
        hp = maxHpStep[0];

        if (D3GUIManager.instance)
        {
             D3GUIManager.instance.ShowBossUI(true);
             D3GUIManager.instance.UpdateBossHP(hp, maxHpStep[currentStep]);
             D3GUIManager.instance.UpdateBossStepUI(currentStep, maxStep);
        }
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

        float playerSpeed = D3GameAttribute.gameAttribute.speed;  // プレイヤーの速度
        float currentDistance = transform.position.z - playerTransform.position.z;  // 現在の距離
        float bossSpeed = playerSpeed;  // ボスの速度

        if (currentDistance <= MinDistance)
        {
            // 近すぎ！加速
            bossSpeed = playerSpeed * FastSpeedRatio;
        }
        else if (currentDistance >= MaxDistance)
        {
            // 離れすぎ！減速
            bossSpeed = slowSpeed;
        }
        else
        {
            // 通常時
            bossSpeed = playerSpeed * BaseSpeedRatio;
        }

        // 後進
        Vector3 moveDir = Vector3.forward * bossSpeed * Time.deltaTime;
        transform.Translate(moveDir);

        // 縦位置調整
        moveTimer -= Time.deltaTime;
        if (moveTimer <= 0)
        {
            moveTimer = moveInterval;
            targetX = Random.Range(-sideRange, sideRange);
        }

        // 横移動
        Vector3 currentPos = transform.position;
        float newX = Mathf.Lerp(currentPos.x, targetX, 5f * Time.deltaTime);
        transform.position = new Vector3(newX, transform.position.y, transform.position.z);
    }

    public void MoveRandom()
    {
        targetX = Random.Range(-sideRange, sideRange);
        moveTimer = moveInterval; // Reset timer to delay next auto-move
    }

    
    private void OnTriggerEnter(Collider other)
    {
        // プレイヤーの弾に当たった場合
        if (other.CompareTag("PlayerBullet"))
        {
            hp--;

            if (D3GUIManager.instance)
            {
                D3GUIManager.instance.UpdateBossHP(hp, maxHpStep[currentStep]);
            }

            // 弾を削除
            Destroy(other.gameObject);

            if (hp <= 0)
            {
                currentStep++;

                if (currentStep < maxStep)
                {
                    // 次のステップへ
                    Debug.Log("Boss Step Up: " + currentStep);
                    hp = maxHpStep[currentStep];
                    
                    if (D3GUIManager.instance)
                    {
                        D3GUIManager.instance.UpdateBossStepUI(currentStep, maxStep);
                        D3GUIManager.instance.UpdateBossHP(hp, maxHpStep[currentStep]);
                    }
                }
                else
                {
                    // ボス撃破
                    if (D3GUIManager.instance)
                    {
                        D3GUIManager.instance.ShowBossUI(false);
                        D3GUIManager.instance.WinGame();
                    }

                    // ゲーム状態を更新
                    if (D3GameAttribute.gameAttribute)
                    {
                        D3GameAttribute.gameAttribute.isPlaying = false;
                        D3GameAttribute.gameAttribute.bossTurn = false; // ボス戦終了
                    }

                    Destroy(gameObject);
                }
            }
        }
    }
}
