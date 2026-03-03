using System.Collections;
using UnityEngine;

public class EnemyLaserController : MonoBehaviour
{
    private GameObject trigger;
    private GameObject laser;
    private Collider laserTrigger;
    [Header("Settings")]
    [Tooltip("予告線からレーザー発射までの時間")]
    [SerializeField] private float preparationTime = 1.5f;
    [Tooltip("レーザーの照射時間（ダメージ判定がある時間）")]
    [SerializeField] private float laserDuration = 3.0f;
    [Tooltip("レーザーが消える際のアニメーション時間")]
    [SerializeField] private float shrinkDuration = 0.2f;

    [Tooltip("予告線時のXZスケール")]
    [SerializeField] private float warningScaleXZ = 0.1f;
    [Tooltip("発射時のXZスケール")]
    [SerializeField] private float activeScaleXZ = 1.0f;

    private void Awake()
    {
        trigger = transform.Find("Trigger").gameObject;
        laser = transform.Find("Cylinder").gameObject;
        laserTrigger = trigger.GetComponent<Collider>();
        
        ResetLaser();
    }

    /// <summary>
    /// レーザーの初期状態（非表示・非判定）にリセットする
    /// </summary>
    public void ResetLaser()
    {
        if (laser != null)
        {
            Vector3 initScale = laser.transform.localScale;
            initScale.x = 0f;
            initScale.z = 0f;
            laser.transform.localScale = initScale;
            laser.gameObject.SetActive(false); // 最初は非表示
        }

        if (trigger != null)
        {
            laserTrigger.enabled = false;
        }
    }

    /// <summary>
    /// タイミングが来たら外部から呼ばれるレーザー攻撃開始メソッド
    /// </summary>
    public void FireLaser()
    {
        StartCoroutine(LaserSequenceCoroutine());
    }

    private IEnumerator LaserSequenceCoroutine()
    {
        if (laser == null)
        {
            Debug.LogWarning("LaserTransformが設定されていません。");
            yield break;
        }

        // 1. 予告線状態 (非表示から表示へ、XZスケールが小さい状態)
        laser.gameObject.SetActive(true);
        Vector3 warningScale = laser.transform.localScale;
        warningScale.x = warningScaleXZ;
        warningScale.z = warningScaleXZ;
        laser.transform.localScale = warningScale;

        // 1.5秒待機
        yield return new WaitForSeconds(preparationTime);

        // 2. レーザー状態 (TriggerがON、XZスケールが1)
        Vector3 activeScale = laser.transform.localScale;
        activeScale.x = activeScaleXZ;
        activeScale.z = activeScaleXZ;
        laser.transform.localScale = activeScale;

        if (trigger != null)
        {
            laserTrigger.enabled = true; // TriggerをONにする
        }

        // 3秒待機
        yield return new WaitForSeconds(laserDuration);

        // 3. 終了処理: XZスケールが急激に小さくなり消える
        if (laserTrigger != null)
        {
            laserTrigger.enabled = false; // 攻撃判定をすぐに消す
        }

        float timeElapsed = 0f;
        Vector3 currentScale = laser.transform.localScale;
        Vector3 targetScale = currentScale;
        targetScale.x = 0f;
        targetScale.z = 0f;

        while (timeElapsed < shrinkDuration)
        {
            timeElapsed += Time.deltaTime;
            float t = timeElapsed / shrinkDuration;
            laser.transform.localScale = Vector3.Lerp(currentScale, targetScale, t);
            yield return null;
        }

        // 完全にスケールを0にしてから非表示
        laser.transform.localScale = targetScale;
        laser.transform.gameObject.SetActive(false);

        // オブジェクト自身を破棄する場合:
        // Destroy(gameObject);
    }
}
