using UnityEngine;

// A visual / attack companion, deliberately without Player tag, colliders,
// Rigidbody2D, health, experience collection, or a second player controller.
public class SpectralCompanion : MonoBehaviour
{
    public Vector2 followOffset = new Vector2(4f, 0f);
    [Range(0f, 1f)] public float opacity = 0.6f;
    [Min(0f)] public float damageMultiplier = 0.5f;

    private WizardPlayerController source;
    private SpriteRenderer sourceRenderer;
    private SpriteRenderer visual;
    private GameObject drone;
    private GameObject smsCannon;
    private float attackTimer;

    public void Initialize(WizardPlayerController player)
    {
        source = player;
        transform.position = source.transform.position + (Vector3)followOffset;
        transform.localScale = source.transform.lossyScale;
        Transform sourceVisual = source.transform.Find("WizardSprite");
        if (sourceVisual != null) sourceRenderer = sourceVisual.GetComponent<SpriteRenderer>();
        if (sourceRenderer == null) {
            Debug.LogError("分身: WizardSpriteを取得できません。", this);
            Destroy(gameObject);
            return;
        }

        GameObject sprite = new GameObject("WizardSprite");
        sprite.transform.SetParent(transform, false);
        sprite.transform.localPosition = sourceVisual.localPosition;
        sprite.transform.localRotation = sourceVisual.localRotation;
        sprite.transform.localScale = sourceVisual.localScale;
        visual = sprite.AddComponent<SpriteRenderer>();
        visual.sharedMaterial = sourceRenderer.sharedMaterial;
        visual.sortingLayerID = sourceRenderer.sortingLayerID;
        visual.sortingOrder = sourceRenderer.sortingOrder;
        visual.sprite = sourceRenderer.sprite;
        visual.color = new Color(1f, 1f, 1f, opacity);

        // メテオはまねしない（本体のメテオだけで十分強く、画面も見やすくするため）
        SyncWeapons();
    }

    void Update()
    {
        if (source == null) { Destroy(gameObject); return; }
        // UI pauses already stop game time; do not attack or spawn weapons in menus.
        bool active = source.isActiveAndEnabled;
        if (visual != null) visual.enabled = active;
        if (!active || Time.timeScale <= 0f) return;

        SyncWeapons();
        // 本体に付いている通常攻撃のうち、オンのものをまねする（なければ撃たない）
        BasicAttack basicAttack = null;
        foreach (BasicAttack attack in source.GetComponents<BasicAttack>()) {
            if (attack.enabled) { basicAttack = attack; break; }
        }
        if (basicAttack == null) return;

        attackTimer += Time.deltaTime;
        if (attackTimer >= Mathf.Max(0.01f, basicAttack.CurrentInterval)) {
            attackTimer = 0f;
            basicAttack.Fire(transform.position, opacity, damageMultiplier);
        }
    }

    void LateUpdate()
    {
        if (source == null || visual == null || !source.isActiveAndEnabled || Time.timeScale <= 0f) return;
        Vector3 target = source.transform.position + (Vector3)followOffset;
        transform.position = Vector3.MoveTowards(transform.position, target,
            Mathf.Max(0f, source.EffectiveMoveSpeed) * 1.25f * Time.deltaTime);
        transform.localScale = source.transform.lossyScale;
        visual.sprite = sourceRenderer.sprite;
        visual.flipX = sourceRenderer.flipX;
        visual.flipY = sourceRenderer.flipY;
    }

    void SyncWeapons()
    {
        if (source.HasDrone && drone == null) drone = source.SpawnDroneFor(transform, opacity, damageMultiplier);
        if (source.HasSmsCannon && smsCannon == null) smsCannon = source.SpawnSmsCannonFor(transform, opacity, damageMultiplier);
    }

    void OnDestroy()
    {
        if (drone != null) Destroy(drone);
        if (smsCannon != null) Destroy(smsCannon);
    }
}

// Called once when each projectile is spawned; changing animation frames keeps the tint.
public static class SpectralAppearance
{
    public static void Apply(GameObject instance, float opacity)
    {
        if (opacity >= 1f) return;
        foreach (SpriteRenderer renderer in instance.GetComponentsInChildren<SpriteRenderer>(true)) {
            Color color = renderer.color;
            color.a *= Mathf.Clamp01(opacity);
            renderer.color = color;
        }
    }
}
