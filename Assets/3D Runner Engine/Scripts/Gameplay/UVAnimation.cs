using UnityEngine;

public class UVAnimation : MonoBehaviour
{
    [SerializeField] private Renderer targetRenderer;

    [SerializeField] private int columns = 4;
    [SerializeField] private int rows = 4;

    [SerializeField] private int totalFrames = 15;

    [SerializeField] private float frameRate = 16f;

    private Material mat;

    private void Start()
    {
        mat = targetRenderer.material;

        // 1マス分だけ表示
        mat.mainTextureScale =
            new Vector2(1f / columns, 1f / rows);
    }

    private void Update()
    {
        int frame =
            (int)(Time.time * frameRate) % totalFrames;

        int column = frame % columns;
        int row = frame / columns;

        // UVは下から上なので反転
        row = (rows - 1) - row;

        Vector2 offset = new Vector2(
            column * (1f / columns),
            row * (1f / rows)
        );

        mat.mainTextureOffset = offset;
    }
}
