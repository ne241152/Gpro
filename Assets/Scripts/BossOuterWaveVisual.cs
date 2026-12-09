using UnityEngine;
using UnityEngine.UI;

// カメラが動いても、安全圏の外側すべてに予告と波動を表示する。
public sealed class BossOuterWaveVisual : MonoBehaviour
{
    private static readonly int SafeCircleId = Shader.PropertyToID("_SafeCircle");
    private static readonly int WorldOriginId = Shader.PropertyToID("_WorldOrigin");
    private static readonly int WorldRightId = Shader.PropertyToID("_WorldRight");
    private static readonly int WorldUpId = Shader.PropertyToID("_WorldUp");
    private static readonly int PhaseId = Shader.PropertyToID("_Phase");
    private static readonly int PatternId = Shader.PropertyToID("_WavePattern");
    private static readonly int HasPatternId = Shader.PropertyToID("_HasPattern");

    private Material material;
    private Camera gameplayCamera;
    private RawImage image;

    public static BossOuterWaveVisual Create(Vector2 center, float safeRadius)
    {
        Shader shader = Resources.Load<Shader>("BossOuterWave");
        Camera camera = Camera.main;
        if (shader == null || !shader.isSupported || camera == null)
            return null;

        GameObject root = new GameObject("BossOuterWaveVisual", typeof(RectTransform), typeof(Canvas));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -50;

        var visual = root.AddComponent<BossOuterWaveVisual>();
        visual.gameplayCamera = camera;
        visual.material = new Material(shader);
        visual.material.SetVector(SafeCircleId, new Vector4(center.x, center.y, safeRadius, 0f));

        Texture2D pattern = Resources.Load<Texture2D>("BossOuterWavePattern");
        if (pattern != null)
        {
            visual.material.SetTexture(PatternId, pattern);
            visual.material.SetFloat(HasPatternId, 1f);
        }

        GameObject overlay = new GameObject("WaveOverlay", typeof(RectTransform), typeof(RawImage));
        overlay.transform.SetParent(root.transform, false);
        visual.image = overlay.GetComponent<RawImage>();
        visual.image.raycastTarget = false;
        visual.image.material = visual.material;
        RectTransform rect = visual.image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        visual.ShowWarning(0f);
        visual.UpdateViewport();
        return visual;
    }

    public void ShowWarning(float progress01)
    {
        material.SetVector(PhaseId, new Vector4(0f, Mathf.Clamp01(progress01), 0f, 0f));
    }

    public void ShowImpact(float progress01)
    {
        material.SetVector(PhaseId, new Vector4(1f, Mathf.Clamp01(progress01), 0f, 0f));
    }

    void LateUpdate()
    {
        UpdateViewport();
    }

    private void UpdateViewport()
    {
        if (gameplayCamera == null || !gameplayCamera.isActiveAndEnabled)
            gameplayCamera = Camera.main;

        image.enabled = gameplayCamera != null;
        if (gameplayCamera == null)
            return;

        // 2Dフィールド (Z = 0) の座標へ、画面上の位置を対応させる。
        float depth = Vector3.Dot(-gameplayCamera.transform.position, gameplayCamera.transform.forward);
        Vector3 origin = gameplayCamera.ViewportToWorldPoint(new Vector3(0f, 0f, depth));
        Vector3 right = gameplayCamera.ViewportToWorldPoint(new Vector3(1f, 0f, depth)) - origin;
        Vector3 up = gameplayCamera.ViewportToWorldPoint(new Vector3(0f, 1f, depth)) - origin;
        Rect viewport = gameplayCamera.rect;
        Vector3 screenRight = right / viewport.width;
        Vector3 screenUp = up / viewport.height;
        origin -= screenRight * viewport.x + screenUp * viewport.y;

        material.SetVector(WorldOriginId, origin);
        material.SetVector(WorldRightId, screenRight);
        material.SetVector(WorldUpId, screenUp);
    }

    void OnDestroy()
    {
        if (material != null)
            Destroy(material);
    }
}
