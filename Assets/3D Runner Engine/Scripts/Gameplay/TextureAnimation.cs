using UnityEngine;

public class TextureAnimation : MonoBehaviour
{
    [SerializeField] private Renderer targetRenderer;

    [SerializeField] private Texture[] frames;

    [SerializeField] private float frameRate = 16f;

    private Material mat;

    private void Start()
    {
        mat = targetRenderer.material;
    }

    private void Update()
    {
        int frame =
            (int)(Time.time * frameRate) % frames.Length;

        mat.mainTexture = frames[frame];
    }
}
