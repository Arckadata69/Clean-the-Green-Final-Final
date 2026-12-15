using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;

[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class TrashPickup : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Pickup Pop-up Text")]
    [SerializeField] TMP_FontAsset popupFont;
    [SerializeField] float popupFontSize = 10f;
    [SerializeField] float bagFullFontSize = 5f;
    [SerializeField] float floatDistance = 1f;
    [SerializeField] float popupDuration = 0.9f;
    [Range(0.05f, 0.95f)]
    [SerializeField] float fadeStartNormalized = 0.45f; // When fading begins (0..1 of duration)
    [SerializeField] Color countTextColor = Color.white;
    [SerializeField] Color bagFullTextColor = new Color(1f, 0.2f, 0.2f, 1f);
    [SerializeField] int popupSortingOffset = 25;

    [Header("SFX (drag your own clips; several = random pick)")]
    [SerializeField] AudioClip[] spawnSfx;
    [SerializeField] AudioClip[] pickupSfx;
    [Tooltip("Collectibles. Empty = uses Pickup Sfx.")]
    [SerializeField] AudioClip[] collectibleSfx;
    [SerializeField] AudioClip[] bagFullSfx;
    [Range(0f, 1f)] [SerializeField] float sfxVolume = 1f;
    [Tooltip("Random pitch between these two values (same value twice = no variation).")]
    [SerializeField] Vector2 sfxPitchRange = new Vector2(0.95f, 1.05f);
    [Tooltip("Optional: route through your SFX mixer group so your volume/mute settings apply.")]
    [SerializeField] AudioMixerGroup sfxMixerGroup;

    TrashEntry entry;
    TrashFx fx;
    SpriteRenderer sr;
    BoxCollider2D boxCol;
    TrashPopEffect popEffect;
    bool busy;
    bool popping;
    bool pressed;

    Vector3 restScale;
    float restWorldScale = 1f;

    bool hovering;
    GameObject outlineRoot;
    Material outlineMat;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        boxCol = GetComponent<BoxCollider2D>();
        popEffect = GetComponent<TrashPopEffect>();
    }

    public void Setup(TrashEntry e, int sortingOrder, TrashFx effects = null)
    {
        entry = e;
        fx = effects;

        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (boxCol == null) boxCol = GetComponent<BoxCollider2D>();
        if (popEffect == null) popEffect = GetComponent<TrashPopEffect>();

        sr.sprite = e.sprite;
        sr.sortingOrder = sortingOrder;

        boxCol.size = e.sprite.bounds.size;
        boxCol.offset = e.sprite.bounds.center;
        name = "Trash - " + e.name;

        PlaySfx(spawnSfx);

        restScale = transform.localScale;
        if (restScale.sqrMagnitude < 0.0001f)
            restScale = Vector3.one;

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
        if (busy || popping || entry == null || DiscoveryPopup.Blocking) return;

        string id = entry.name.Replace(" ", "_").ToLower();
        int before = PlayerPrefs.GetInt("picked_" + id, 0);

        if (entry.category == TrashCategory.Collectible)
        {
            PlayerPrefs.SetInt("trophy_" + id, 1);   // permanent almanac trophy
            PlayerData.Collectibles += 1;
        }
        else if (!SackDisplay.TryAdd(entry))
        {
            PlaySfx(bagFullSfx);
            SpawnPopupText(
                transform.position,
                "Bag full go to minigame",
                bagFullTextColor,
                bagFullFontSize,
                1.05f
            );
            StartCoroutine(Shake());                 // sack is full
            return;
        }
        else
        {
            ShowBagCountPopup();
        }

        bool isCollectible = entry.category == TrashCategory.Collectible;
        PlaySfx(isCollectible && collectibleSfx != null && collectibleSfx.Length > 0 ? collectibleSfx : pickupSfx);

        ScoreManager.Instance?.AddPickupScore(entry.category == TrashCategory.Collectible);

        PlayerPrefs.SetInt("picked_" + id, before + 1);
        TrashTracker.Register(entry, before == 0);   // counts it + shows discovery popup

        popping = true;
        hovering = false;
        pressed = false;
        if (outlineRoot != null) outlineRoot.SetActive(false);

        if (popEffect == null)
            popEffect = GetComponent<TrashPopEffect>();

        if (popEffect != null)
            popEffect.PlayPopAndDestroy();
        else
            Destroy(gameObject);
    }

    // ---------- SFX ----------

    // Shared voices so every trash doesn't carry its own AudioSource
    static AudioSource[] sfxVoices;
    static int sfxNext;

    void PlaySfx(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return;
        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clip == null) return;

        if (sfxVoices == null || sfxVoices.Length == 0 || sfxVoices[0] == null)
        {
            var host = new GameObject("TrashPickup SFX");
            sfxVoices = new AudioSource[8];
            for (int i = 0; i < sfxVoices.Length; i++)
            {
                sfxVoices[i] = host.AddComponent<AudioSource>();
                sfxVoices[i].playOnAwake = false;
                sfxVoices[i].spatialBlend = 0f;   // 2D
            }
        }

        AudioSource src = sfxVoices[sfxNext];
        sfxNext = (sfxNext + 1) % sfxVoices.Length;

        src.outputAudioMixerGroup = sfxMixerGroup;
        src.clip = clip;
        src.volume = sfxVolume;
        src.pitch = Random.Range(Mathf.Min(sfxPitchRange.x, sfxPitchRange.y), Mathf.Max(sfxPitchRange.x, sfxPitchRange.y));
        src.Play();
    }

    void ShowBagCountPopup()
    {
        int current = GetSackInt("Count", "CurrentCount", "Current", -1);
        int max = GetSackInt("Capacity", "MaxCapacity", "Max", 10);

        string label = current >= 0 ? $"{current}/{max}" : entry.name;
        SpawnPopupText(transform.position, label, countTextColor, popupFontSize, 1f);

        if (current >= 0 && current >= max)
        {
            SpawnPopupText(
                transform.position + Vector3.down * 0.3f,
                "Bag full go to minigame",
                bagFullTextColor,
                bagFullFontSize,
                1.05f
            );
        }
    }

    int GetSackInt(string propA, string propB, string propC, int fallback)
    {
        var type = typeof(SackDisplay);
        string[] names = { propA, propB, propC };
        foreach (var n in names)
        {
            var prop = type.GetProperty(n, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (prop != null && prop.PropertyType == typeof(int))
                return (int)prop.GetValue(null);

            var field = type.GetField(n, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (field != null && field.FieldType == typeof(int))
                return (int)field.GetValue(null);
        }
        return fallback;
    }

    // ---------- Floating Pop-up Text ----------

    void SpawnPopupText(Vector3 worldPos, string message, Color color, float fontSize, float scaleMul)
    {
        var go = new GameObject("TrashPopupText");
        go.transform.position = worldPos + Vector3.up * 0.25f;
        go.transform.localScale = Vector3.one * scaleMul;

        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = message;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;

        if (popupFont != null)
            tmp.font = popupFont;

        // Give the popup its own material instance so fading never affects other TMP objects
        tmp.fontMaterial = new Material(tmp.fontSharedMaterial);

        Color baseCol = color;
        baseCol.a = 1f;
        tmp.color = baseCol;

        Color outlineCol = new Color(0.08f, 0.08f, 0.08f, 1f);
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = outlineCol;

        var meshRenderer = tmp.GetComponent<MeshRenderer>();
        if (meshRenderer != null && sr != null)
        {
            meshRenderer.sortingLayerID = sr.sortingLayerID;
            meshRenderer.sortingOrder = sr.sortingOrder + popupSortingOffset;
        }

        float dur = Mathf.Max(0.1f, popupDuration);
        float fadeStart = Mathf.Clamp(fadeStartNormalized, 0.05f, 0.95f);

        // Run on the popup GameObject itself so it is 100% independent of TrashPickup
        go.AddComponent<PopupTextMover>().Init(
            tmp,
            baseCol,
            outlineCol,
            floatDistance,
            dur,
            fadeStart
        );
    }

    class PopupTextMover : MonoBehaviour
    {
        TMP_Text tmp;
        Material mat;
        Color baseColor;
        Color baseOutline;
        float floatDist;
        float duration;
        float fadeStart;
        float elapsed;
        Vector3 startPos;
        Vector3 endPos;
        Vector3 baseScale;

        static readonly int FaceColorId = Shader.PropertyToID("_FaceColor");
        static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");

        public void Init(TMP_Text textComp, Color col, Color outline, float dist, float dur, float fadeNorm)
        {
            tmp = textComp;
            mat = tmp != null ? tmp.fontMaterial : null;
            baseColor = col;
            baseOutline = outline;
            floatDist = dist;
            duration = dur;
            fadeStart = fadeNorm;

            startPos = transform.position;
            endPos = startPos + Vector3.up * floatDist;
            baseScale = transform.localScale;
        }

        void Update()
        {
            if (tmp == null)
            {
                Destroy(gameObject);
                return;
            }

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Smooth upward drift
            float easeOut = 1f - (1f - t) * (1f - t);
            transform.position = Vector3.Lerp(startPos, endPos, easeOut);

            // Pop-in punch
            float punch = t < 0.2f
                ? Mathf.Lerp(0.75f, 1.12f, t / 0.2f)
                : Mathf.Lerp(1.12f, 1f, (t - 0.2f) / 0.8f);
            transform.localScale = baseScale * punch;

            // Fade out both text face and outline smoothly
            float alpha = 1f;
            if (t >= fadeStart)
            {
                float fadeT = (t - fadeStart) / Mathf.Max(0.0001f, 1f - fadeStart);
                alpha = Mathf.Lerp(1f, 0f, fadeT * fadeT);
            }

            Color c = baseColor;
            c.a = baseColor.a * alpha;
            tmp.color = c;

            Color o = baseOutline;
            o.a = baseOutline.a * alpha;
            tmp.outlineColor = o;

            if (mat != null)
            {
                if (mat.HasProperty(FaceColorId))
                {
                    Color fc = mat.GetColor(FaceColorId);
                    fc.a = alpha;
                    mat.SetColor(FaceColorId, fc);
                }
                if (mat.HasProperty(OutlineColorId))
                {
                    Color oc = mat.GetColor(OutlineColorId);
                    oc.a = baseOutline.a * alpha;
                    mat.SetColor(OutlineColorId, oc);
                }
            }

            if (t >= 1f)
            {
                if (mat != null) Destroy(mat);
                Destroy(gameObject);
            }
        }
    }

    // ---------- Hover outline ----------

    public void OnPointerEnter(PointerEventData eventData) { hovering = true; }
    public void OnPointerExit(PointerEventData eventData) { hovering = false; }

    void Update()
    {
        bool want = hovering && !busy && !popping && !DiscoveryPopup.Blocking;
        bool shown = outlineRoot != null && outlineRoot.activeSelf;
        if (want == shown) return;
        if (want && outlineRoot == null) BuildOutline();
        if (outlineRoot != null) outlineRoot.SetActive(want);
    }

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

        AddRing(fx.glowSize, glowOuter, 3);
        AddRing(fx.glowSize * 0.5f, glow, 2);
        AddRing(fx.outlineThickness, fx.outlineColor, 1);
    }

    void AddRing(float worldDistance, Color color, int levelsBehind)
    {
        float d = worldDistance / restWorldScale;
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