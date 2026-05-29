using UnityEngine;

public class UVAnimation : MonoBehaviour
{
    [SerializeField] private Renderer targetRenderer;

    [SerializeField] private int columns = 4;
    [SerializeField] private int rows = 4;

    [SerializeField] private int totalFrames = 15;

    [SerializeField] private float frameRate = 16f;

    // UVにじみ対策
    [SerializeField] private float padding = 0.001f;

    private Material mat;

    [SerializeField] private bool loop = true;

    private void Start()
    {
        mat = targetRenderer.material;

        Vector2 scale = new Vector2(
            (1f / columns) - padding,
            (1f / rows) - padding
        );

        mat.mainTextureScale = scale;
    }

    private void Update()
    {
        int frame =
            (int)(Time.time * frameRate) % totalFrames;

        int column = frame % columns;
        int row = frame / columns;

        row = (rows - 1) - row;

        float x =
            column * (1f / columns) + padding * 0.5f;

        float y =
            row * (1f / rows) + padding * 0.5f;

        mat.mainTextureOffset =
            new Vector2(x, y);
    }
}
