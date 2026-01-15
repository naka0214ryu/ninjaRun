using System.Collections.Generic;
using UnityEngine;

public class PlayerHpBar : MonoBehaviour
{
    private D3Controller d3Controller;
    private List<GameObject> segments = new();

    public void SetUpHpBar(GameObject player)
    {
        d3Controller = player.GetComponent<D3Controller>();

        // HpセグメントListリセット
        segments.Clear();

        // Hpセグメントを取得
        for (int i = 0; i < this.gameObject.transform.childCount; i++)
        {
            segments.Add(transform.GetChild(i).gameObject);
        }

        // 初期Hp設定
        UpdateHpBar();
    }

    public void UpdateHpBar()
    {
        // 保険
        if (d3Controller == null) return;

        int hp = Mathf.Clamp(d3Controller.currentHp, 0, segments.Count);

        for (int i = 0; i < segments.Count; i++)
        {
            // Hpセグメント数変化
            segments[i].SetActive(i < hp);
        }
    }
}
