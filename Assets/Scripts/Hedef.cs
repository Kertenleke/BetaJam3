using System.Collections.Generic;
using UnityEngine;

// Kartopunun götürülmesi gereken kare. Kartopu bu kareye değince içine yuvarlanır ve level biter.
// Sahnede sürükleyerek yerini, Inspector'dan boyutunu (piksel) ayarlarsın.
[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
public class Hedef : MonoBehaviour
{
    public static readonly List<Hedef> Hepsi = new List<Hedef>();

    [Tooltip("Karenin boyutu (piksel)")]
    public Vector2Int boyut = new Vector2Int(9, 9);
    [Tooltip("Kartopunun çapı bundan büyükse kare onu kabul etmez; hiçbir yere sığamıyorsa KAYBETTİN.")]
    public int enBuyukCap = 16;
    [Tooltip("Açıksa level'deki bütün kar yığınları toplanmadan hedef kilitli kalır (gri görünür)")]
    public bool yiginlarGerekli = false;
    public int pixelsPerUnit = 1;
    public Color cerceveRengi = new Color(0.55f, 0.85f, 1f);
    public Color icRengi = new Color(0.55f, 0.85f, 1f, 0.18f);

    private Vector2Int cizilenBoyut;
    private Color cizilenCerceve, cizilenIc;
    private Texture2D tex;
    private Sprite sprite;

    // Karenin merkezi (piksel, tam sayıya yuvarlanmış)
    public Vector2Int MerkezPx
    {
        get
        {
            float ppu = Mathf.Max(1, pixelsPerUnit);
            return new Vector2Int(
                Mathf.RoundToInt(transform.position.x * ppu),
                Mathf.RoundToInt(transform.position.y * ppu));
        }
    }

    public bool KabulEderMi(int cap) => cap <= enBuyukCap;

    // Toplanmamış kar yığını varsa ve bu hedef onları istiyorsa kilitli
    public bool Kilitli
    {
        get
        {
            if (!yiginlarGerekli) return false;
            foreach (var y in KarYigini.Hepsi)
                if (y != null && y.isActiveAndEnabled) return true;
            return false;
        }
    }

    public void LevelTamamla()
    {
        Debug.Log("Kartopu hedefe ulaştı!");
        if (LevelKurucu.Instance != null)
            LevelKurucu.Instance.LevelKazanildi();
    }

    private void OnEnable()
    {
        if (!Hepsi.Contains(this)) Hepsi.Add(this);
        cizilenBoyut = Vector2Int.zero;
        Guncelle();
    }

    private void OnDisable()
    {
        Hepsi.Remove(this);
        Temizle();
    }

    private void Update()
    {
        Guncelle();
        // Kilitliyken gri, açılınca normal renk
        var sr = GetComponent<SpriteRenderer>();
        var renk = Application.isPlaying && Kilitli ? new Color(0.45f, 0.45f, 0.5f, 0.8f) : Color.white;
        if (sr.color != renk) sr.color = renk;
    }

    private void Guncelle()
    {
        boyut = new Vector2Int(Mathf.Max(3, boyut.x), Mathf.Max(3, boyut.y));
        if (!Application.isPlaying)
        {
            transform.localScale = Vector3.one;
            Odun.PikseleOturt(transform, boyut, pixelsPerUnit);
        }

        var col = GetComponent<BoxCollider2D>();
        var boy = (Vector2)boyut / Mathf.Max(1, pixelsPerUnit);
        if (col.size != boy) col.size = boy;
        col.offset = Vector2.zero;
        col.isTrigger = true;

        if (sprite != null && cizilenBoyut == boyut && cizilenCerceve == cerceveRengi && cizilenIc == icRengi)
            return;
        Ciz();
    }

    private void Ciz()
    {
        Temizle();
        int w = boyut.x, h = boyut.y;
        tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, (x == 0 || y == 0 || x == w - 1 || y == h - 1) ? cerceveRengi : icRengi);
        tex.Apply();

        sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Mathf.Max(1, pixelsPerUnit));
        sprite.hideFlags = HideFlags.HideAndDontSave;
        sprite.name = "Hedef";
        var sr = GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = -1; // kartopunun altında kalsın

        cizilenBoyut = boyut;
        cizilenCerceve = cerceveRengi;
        cizilenIc = icRengi;
    }

    private void Temizle()
    {
        if (sprite != null) { if (Application.isPlaying) Destroy(sprite); else DestroyImmediate(sprite); }
        if (tex != null) { if (Application.isPlaying) Destroy(tex); else DestroyImmediate(tex); }
        sprite = null;
        tex = null;
    }
}
