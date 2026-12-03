using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class TrashPickup : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    TrashEntry entry;
    TrashFx fx;
    SpriteRenderer sr;
    bool busy;

    Vector3 restScale;
    float restWorldScale = 1f;

    bool hovering;
    GameObject outlineRoot;
    Material outlineMat;

    public void Setup(TrashEntry e, int sortingOrder, TrashFx effects = null)
    {
        entry = e;
        fx = effects;

        sr = GetComponent<SpriteRenderer>();
        sr.sprite = e.sprite;
        sr.sortingOrder = sortingOrder;

        var box = GetComponent<BoxCollider2D>();
        box.size = e.sprite.bounds.size;
        box.offset = e.sprite.bounds.center;
        name = "Trash - " + e.name;

        restScale = transform.localScale;
        restWorldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));

        if (fx != null && fx.spawnDuration > 0f)
        {
            transform.localScale = Vector3.zero;
            StartCoroutine(SpawnAnim());
        }
    }

    // Small -> squash wide -> stretch tall -> settle at normal size
    IEnumerator SpawnAnim()
    {
        float a = fx.squashAmount;
        Vector2[] keys =
        {
            Vector2.zero,
            new Vector2(1f + a, 1f - a),
            new Vector2(1f - a * 0.4f, 1f + a * 0.4f),
            new Vector2(1f + a * 0.2f, 1f - a * 0.2f),
            Vector2.one
        };
        float[] share = { 0.35f, 0.25f, 0.2f, 0.2f };

        for (int i = 0; i < share.Length; i++)
        {
            float seg = fx.spawnDuration * share[i];
            float t = 0f;
            while (t < seg)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / seg));
                Vector2 s = Vector2.Lerp(keys[i], keys[i + 1], k);
                transform.localScale = new Vector3(restScale.x * s.x, restScale.y * s.y, restScale.z);
                yield return null;
            }
        }
        transform.localScale = restScale;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (busy || entry == null || DiscoveryPopup.Blocking) return;

        string id = entry.name.Replace(" ", "_").ToLower();
        int before = PlayerPrefs.GetInt("picked_" + id, 0);

        if (entry.category == TrashCategory.Collectible)
        {
            PlayerPrefs.SetInt("trophy_" + id, 1);   // permanent almanac trophy
            PlayerData.Collectibles += 1;            // see the note about the shop below
        }
        else if (!SackDisplay.TryAdd(entry))
        {
            StartCoroutine(Shake());                 // sack is full
            return;
        }

        PlayerPrefs.SetInt("picked_" + id, before + 1);
        TrashTracker.Register(entry, before == 0);   // counts it + shows discovery popup
        Destroy(gameObject);
    }

    // ---------- Hover outline ----------

    public void OnPointerEnter(PointerEventData eventData) { hovering = true; }
    public void OnPointerExit(PointerEventData eventData) { hovering = false; }

    void Update()
    {
        bool want = hovering && !busy && !DiscoveryPopup.Blocking;
        bool shown = outlineRoot != null && outlineRoot.activeSelf;
        if (want == shown) return;
        if (want && outlineRoot == null) BuildOutline();
        if (outlineRoot != null) outlineRoot.SetActive(want);
    }

    // Layers of tinted copies around the sprite: a solid white ring + two fading glow rings.
    void BuildOutline()
    {
        if (fx == null) return;
        Shader sh = fx.outlineShader != null ? fx.outlineShader : Shader.Find("CleanTheGreen/SpriteSilhouette");
        if (sh == null) return;

        outlineMat = new Material(sh);
        outlineRoot = new GameObject("Outline");
        outlineRoot.transform.SetParent(transform, false);

        Color glow = fx.outlineColor;
        glow.a *= fx.glowStrength;
        Color glowOuter = glow;
        glowOuter.a *= 0.5f;

        AddRing(fx.glowSize, glowOuter, 3);          // outer, faintest
        AddRing(fx.glowSize * 0.5f, glow, 2);        // inner glow
        AddRing(fx.outlineThickness, fx.outlineColor, 1);   // solid outline
    }

    void AddRing(float worldDistance, Color color, int levelsBehind)
    {
        float d = worldDistance / restWorldScale;   // convert world units to this object's local units
        for (int i = 0; i < 8; i++)
        {
            float ang = i * Mathf.PI / 4f;
            var go = new GameObject("o");
            go.transform.SetParent(outlineRoot.transform, false);
            go.transform.localPosition = new Vector3(Mathf.Cos(ang) * d, Mathf.Sin(ang) * d, 0f);

            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sr.sprite;
            r.sharedMaterial = outlineMat;
            r.color = color;
            r.sortingLayerID = sr.sortingLayerID;
            r.sortingOrder = sr.sortingOrder - levelsBehind;
        }
    }

    void OnDestroy()
    {
        if (outlineMat != null) Destroy(outlineMat);
    }

    IEnumerator Shake()
    {
        busy = true;
        Vector3 start = transform.localPosition;
        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.unscaledDeltaTime;
            transform.localPosition = start + new Vector3(Mathf.Sin(t * 60f) * 0.05f, 0f, 0f);
            yield return null;
        }
        transform.localPosition = start;
        busy = false;
    }
}