using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class BossDeathEffect : MonoBehaviour
{
    [Header("爆発アニメ")]
    public Sprite[] frames;

    [Min(0.01f)]
    public float frameDuration = 0.08f;

    [Min(0.1f)]
    public float effectScale = 4f;

    private SpriteRenderer spriteRenderer;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        transform.localScale = Vector3.one * effectScale;

        StartCoroutine(PlayExplosion());
    }

    IEnumerator PlayExplosion()
    {
        if (spriteRenderer == null ||
            frames == null ||
            frames.Length == 0)
        {
            Destroy(gameObject);
            yield break;
        }

        foreach (Sprite frame in frames)
        {
            if (frame != null)
            {
                spriteRenderer.sprite = frame;
            }

            yield return new WaitForSecondsRealtime(frameDuration);
        }

        Destroy(gameObject);
    }
}
