using System.Collections.Generic;
using UnityEngine;

// Kartopunu eriten LAZER: ince uzun bir ışın çubuğu + bir ucunda lazer kaynağı (gri kutu).
// Kaynak ucunu bir oduna ya da oynanabilir alanın kenarına dayalı koy.
// Kartopu lazere değerken her "sure" saniyede bir boyut küçülür.
// Başlangıç boyutundan daha da küçülürse kartopu erir: KAYBETTİN.
// Sahnede sürükleyerek yerini; Inspector'dan uzunluğunu, kalınlığını ve yönünü ayarlarsın.
[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
public class Isin : MonoBehaviour
{
    public static readonly List<Isin> Hepsi = new List<Isin>();

    [Tooltip("Lazerin boyu, kaynak dahil (piksel)")]
    public int uzunluk = 30;
    [Tooltip("Lazerin kalınlığı (piksel)")]
    public int kalinlik = 3;
    [Tooltip("Lazer hangi yöne ateş ediyor? Kaynak (gri kutu) ters uçta durur.\n(0,-1)=aşağı (kaynak üstte), (1,0)=sağa (kaynak solda) ...")]
    public Vector2Int yon = Vector2Int.down;
    [Tooltip("Kaç saniyede bir küçültür")]
    public float sure = 2f;
    public int pixelsPerUnit = 1;

    [Header("Renkler")]
    public Color cekirdekRengi = new Color(1f, 0.95f, 0.8f, 1f);
    public Color isinRengi = new Color(1f, 0.25f, 0.2f, 0.85f);
    public Color kaynakRengi = new Color(0.35f, 0.37f, 0.42f, 1f);
    public Color kaynakIsigi = new Color(1f, 0.2f, 0.15f, 1f);

    private const int KaynakBoyu = 4;

    public Vector2Int Boyut => yon.x != 0
        ? new Vector2Int(Mathf.Max(KaynakBoyu + 1, uzunluk), Mathf.Max(1, kalinlik))
        : new Vector2Int(Mathf.Max(1, kalinlik), Mathf.Max(KaynakBoyu + 1, uzunluk));

    private Vector2Int cizilenBoyut, cizilenYon;
    private Texture2D tex;
    private Sprite sprite;
    private bool parlak;
    private float animZaman;

    private void OnEnable()
    {
        if (!Hepsi.Contains(this)) Hepsi.Add(this);
        cizilenBoyut = Vector2Int.zero;
        Guncelle();
    }

    private void OnDisable()
    {
        Hepsi.Remove(this);
        AlanCizici.Temizle(ref tex, ref sprite);
    }

    private void Update()
    {
        Guncelle();

        // Hafif titreşen lazer
        if (Application.isPlaying)
        {
            animZaman += Time.deltaTime;
            if (animZaman >= 0.12f)
            {
                animZaman = 0f;
                parlak = !parlak;
                Ciz();
            }
        }
    }

    private void Guncelle()
    {
        if (yon == Vector2Int.zero || (yon.x != 0 && yon.y != 0)) yon = Vector2Int.down;
        yon = new Vector2Int(System.Math.Sign(yon.x), System.Math.Sign(yon.y));

        var b = Boyut;
        if (!Application.isPlaying)
        {
            transform.localScale = Vector3.one;
            Odun.PikseleOturt(transform, b, pixelsPerUnit);
        }
        AlanCizici.ColliderAyarla(GetComponent<BoxCollider2D>(), b, pixelsPerUnit);
        if (sprite == null || cizilenBoyut != b || cizilenYon != yon) Ciz();
    }

    private void Ciz()
    {
        var b = Boyut;
        bool yatay = yon.x != 0;
        int boy = yatay ? b.x : b.y;
        int en = yatay ? b.y : b.x;
        Vector2Int y_ = yon;
        bool p = parlak;
        Color cek = cekirdekRengi, isn = isinRengi, kay = kaynakRengi, kayI = kaynakIsigi;
        Color isnSoluk = new Color(isn.r, isn.g, isn.b, isn.a * 0.75f);

        sprite = AlanCizici.Ciz(ref tex, ref sprite, b, pixelsPerUnit, (x, y) =>
        {
            // ışın boyunca konum: kaynaktan uzaklık (0 = kaynak ucu)
            int boyunca = yatay ? (y_.x > 0 ? x : b.x - 1 - x) : (y_.y > 0 ? y : b.y - 1 - y);
            int enine = yatay ? y : x;

            if (boyunca < KaynakBoyu)
            {
                // Lazer kaynağı: gri kutu, ışına bakan yüzünde kırmızı lamba
                bool lamba = boyunca == KaynakBoyu - 1 && en >= 3 && enine > 0 && enine < en - 1;
                return lamba ? kayI : kay;
            }
            bool orta = en < 3 || (enine > 0 && enine < en - 1);
            if (orta) return p ? cek : Color.Lerp(cek, isn, 0.35f);
            return p ? isn : isnSoluk;
        }, "Lazer");

        var sr = GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 3;
        cizilenBoyut = b;
        cizilenYon = yon;
    }
}

// Lazer / buz gibi dikdörtgen alanların ortak çizim yardımcıları
public static class AlanCizici
{
    public static Sprite Ciz(ref Texture2D tex, ref Sprite sprite, Vector2Int boyut, int ppu,
        System.Func<int, int, Color> renk, string ad)
    {
        int w = boyut.x, h = boyut.y;
        if (tex == null || tex.width != w || tex.height != h)
        {
            Temizle(ref tex, ref sprite);
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, renk(x, y));
        tex.Apply();

        if (sprite == null)
        {
            sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Mathf.Max(1, ppu));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            sprite.name = ad;
        }
        return sprite;
    }

    public static void ColliderAyarla(BoxCollider2D col, Vector2Int boyut, int ppu)
    {
        var boy = (Vector2)boyut / Mathf.Max(1, ppu);
        if (col.size != boy) col.size = boy;
        col.offset = Vector2.zero;
        col.isTrigger = true;
    }

    public static void Temizle(ref Texture2D tex, ref Sprite sprite)
    {
        if (sprite != null) { if (Application.isPlaying) Object.Destroy(sprite); else Object.DestroyImmediate(sprite); }
        if (tex != null) { if (Application.isPlaying) Object.Destroy(tex); else Object.DestroyImmediate(tex); }
        sprite = null;
        tex = null;
    }
}
