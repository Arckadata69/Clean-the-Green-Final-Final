using System.Collections;
using TMPro;
using UnityEngine;

public class MapSlider : MonoBehaviour
{
    [SerializeField] Transform[] maps;          // Map 1, Map 2, Map 3 (in order)
    [SerializeField] string[] mapNames = { "Forest", "Beach", "City Park" };
    [SerializeField] TMP_Text mapNameLabel;     // Drag your [NAME] TextMeshPro label here

    [SerializeField] float spacing = 0f;        // 0 = auto (one map width)
    [SerializeField] float duration = 0.4f;
    [SerializeField] int startIndex = 0;

    [Header("Optional: hide arrows at the ends")]
    [SerializeField] GameObject leftButton;
    [SerializeField] GameObject rightButton;

    int index;
    float centerX;
    Coroutine routine;

    // Read by TrashSpawner
    public int Index => index;
    public Transform CurrentMap => maps[index];
    public bool IsSliding { get; private set; }
    public string CurrentMapName => GetMapName(index);

    void Awake()
    {
        index = Mathf.Clamp(startIndex, 0, maps.Length - 1);
        centerX = maps[index].localPosition.x;
        if (spacing <= 0f) spacing = MapWidth(maps[0]);

        for (int i = 0; i < maps.Length; i++)
            SetX(maps[i], TargetX(i));

        UpdateArrows();
        UpdateMapNameLabel();
    }

    public void Next()     => Go(+1);   // maps slide left
    public void Previous() => Go(-1);   // maps slide right

    void Go(int dir)
    {
        int n = Mathf.Clamp(index + dir, 0, maps.Length - 1);
        if (n == index) return;
        index = n;
        UpdateArrows();
        UpdateMapNameLabel();
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Slide());
    }

    IEnumerator Slide()
    {
        IsSliding = true;

        float[] from = new float[maps.Length];
        for (int i = 0; i < maps.Length; i++) from[i] = maps[i].localPosition.x;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / duration;
            float e = Mathf.SmoothStep(0f, 1f, t);
            for (int i = 0; i < maps.Length; i++)
                SetX(maps[i], Mathf.Lerp(from[i], TargetX(i), e));
            yield return null;
        }
        for (int i = 0; i < maps.Length; i++) SetX(maps[i], TargetX(i));

        IsSliding = false;
    }

    string GetMapName(int i)
    {
        if (mapNames != null && i >= 0 && i < mapNames.Length && !string.IsNullOrWhiteSpace(mapNames[i]))
            return mapNames[i];

        return maps != null && i >= 0 && i < maps.Length && maps[i] != null
            ? maps[i].name
            : string.Empty;
    }

    void UpdateMapNameLabel()
    {
        if (mapNameLabel != null)
            mapNameLabel.text = GetMapName(index);
    }

    float TargetX(int i) => centerX + (i - index) * spacing;

    void SetX(Transform t, float x)
    {
        var p = t.localPosition;
        t.localPosition = new Vector3(x, p.y, p.z);
    }

    void UpdateArrows()
    {
        if (leftButton)  leftButton.SetActive(index > 0);
        if (rightButton) rightButton.SetActive(index < maps.Length - 1);
    }

    float MapWidth(Transform t)
    {
        var rt = t as RectTransform;
        if (rt != null) return rt.rect.width * rt.localScale.x;
        var sr = t.GetComponent<SpriteRenderer>();
        if (sr != null) return sr.sprite.bounds.size.x * t.localScale.x;
        return 1080f;
    }
}