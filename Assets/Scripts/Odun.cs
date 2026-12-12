using UnityEngine;

// Duvar görevi gören odun. Sahneye koy, Scene görünümünde sürükle; piksel ızgarasına kendisi oturur.
// Boyutunu Inspector'daki "Boyut" alanından piksel cinsinden ver (örn. 5 x 1).
// Görüntüsü (piksel odun) ve çarpışma kutusu boyuta göre kendiliğinden ayarlanır.
[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
public class Odun : MonoBehaviour
{
    [Tooltip("Odunun boyutu (piksel). x = genişlik, y = yükseklik")]
    public Vector2Int boyut = new Vector2Int(5, 1);
    public int pixelsPerUnit = 1;
    public Color renk = new Color(0.55f, 0.34f, 0.17f);
    public Color koyuRenk = new Color(0.36f, 0.21f, 0.10f);

    private Vector2Int cizilenBoyut;
    private Color cizilenRenk, cizilenKoyu;
    private Texture2D tex;
    private Sprite sprite;

    private void OnEnable()
    {
        cizilenBoyut = Vector2Int.zero;
        Guncelle();
    }

    private void OnDisable()
    {
        Temizle();
    }

    private void Update()
    {
        Guncelle();
    }

    private void Guncelle()
    {
        boyut = new Vector2Int(Mathf.Max(1, boyut.x), Mathf.Max(1, boyut.y));

        if (!Application.isPlaying)
        {
            transform.localScale = Vector3.one;
            PikseleOturt(transform, boyut, pixelsPerUnit);
        }

        if (sprite != null && cizilenBoyut == boyut && cizilenRenk == renk && cizilenKoyu == koyuRenk)
            return;

        Ciz();
    }

    // Objenin kenarlarını tam piksel çizgilerine oturtur
    public static void PikseleOturt(Transform t, Vector2Int b, int ppu)
    {
        ppu = Mathf.Max(1, ppu);
        Vector3 p = t.position * ppu;
        float x = Mathf.Round(p.x - b.x / 2f) + b.x / 2f;
        float y = Mathf.Round(p.y - b.y / 2f) + b.y / 2f;
        var yeni = new Vector3(x / ppu, y / ppu, t.position.z);
        if ((yeni - t.position).sqrMagnitude > 1e-8f)
            t.position = yeni;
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

        bool yatay = w >= h;
        int kalinlik = yatay ? h : w;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int boy = yatay ? x : y;
                int en = yatay ? y : x;
                bool kenar = kalinlik >= 3 && (en == 0 || en == kalinlik - 1);
                bool damar = kalinlik < 3 ? (boy % 2 == 1) : ((boy + en) % 3 == 0);
                tex.SetPixel(x, y, kenar || damar ? koyuRenk : renk);
            }
        }
        tex.Apply();

        sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Mathf.Max(1, pixelsPerUnit));
        sprite.hideFlags = HideFlags.HideAndDontSave;
        sprite.name = "Odun";
        GetComponent<SpriteRenderer>().sprite = sprite;

        var col = GetComponent<BoxCollider2D>();
        col.size = (Vector2)boyut / Mathf.Max(1, pixelsPerUnit);
        col.offset = Vector2.zero;
        col.isTrigger = false;

        cizilenBoyut = boyut;
        cizilenRenk = renk;
        cizilenKoyu = koyuRenk;
    }

    private void Temizle()
    {
        if (sprite != null) YokEt(sprite);
        if (tex != null) YokEt(tex);
        sprite = null;
        tex = null;
    }

    private static void YokEt(Object o)
    {
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }
}
