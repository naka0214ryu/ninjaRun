using UnityEngine;

public class Rotate : MonoBehaviour
{
    [SerializeField] private float rotateSpeed = 90f;
    private float direction = 1f;

    public void SetDirection(float dir)
    {
        direction = Mathf.Sign(dir); // îOÇÃÇΩÇﬂê≥ãKâª
    }

    void Update()
    {
        transform.Rotate(0f, rotateSpeed * direction * Time.deltaTime, 0f);
    }
}
