using System.Collections.Generic;
using UnityEngine;

// Buz zemini (açık mavi alan).
// Kartopu itildiğinde merkezi buzun üstündeyse durmaz: bir engele çarpana ya da buzdan çıkana kadar kayar.
// Çekerken kaymaz. Karakter buzda normal yürür.
// Sahnede sürükleyerek yerini, Inspector'dan boyutunu (piksel) ayarlarsın.
[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
public class Buz : MonoBehaviour
{
    public static readonly List<Buz> Hepsi = new List<Buz>();

    [Tooltip("Buz alanının boyutu (piksel)")]
    public Vector2Int boyut = new Vector2Int(40, 16);
    public int pixelsPerUnit = 1;
    public Color buzRengi = new Color(0.7f, 0.9f, 1f, 0.55f);
    public Color parlakRenk = new Color(1f, 1f, 1f, 0.8f);

    private Vector2Int cizilenBoyut;
    private Texture2D tex;
    private Sprite sprite;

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
    }

    // Verilen dünya noktası (kartopunun merkezi) buzun üstünde mi?
    public static bool Ustunde(Vector2 nokta)
    {
        foreach (var b in Hepsi)
        {
            if (b == null) continue;
            float ppu = Mathf.Max(1, b.pixelsPerUnit);
            Vector2 m = b.transform.position;
            Vector2 yari = (Vector2)b.boyut / ppu / 2f;
            if (nokta.x >= m.x - yari.x && nokta.x <= m.x + yari.x &&
                nokta.y >= m.y - yari.y && nokta.y <= m.y + yari.y)
                return true;
        }
        return false;
    }

    private void Guncelle()
    {
        boyut = new Vector2Int(Mathf.Max(2, boyut.x), Mathf.Max(2, boyut.y));
        if (!Application.isPlaying)
        {
            transform.localScale = Vector3.one;
            Odun.PikseleOturt(transform, boyut, pixelsPerUnit);
        }
        AlanCizici.ColliderAyarla(GetComponent<BoxCollider2D>(), boyut, pixelsPerUnit);
        if (sprite == null || cizilenBoyut != boyut) Ciz();
    }

    private void Ciz()
    {
        Color a = buzRengi, p = parlakRenk;
        sprite = AlanCizici.Ciz(ref tex, ref sprite, boyut, pixelsPerUnit,
            (x, y) => ((x * 7 + y * 13) % 23 == 0 || (x - y) % 11 == 0 && x % 3 == 0) ? p : a, "Buz");
        var sr = GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = -2; // zeminde, her şeyin altında
        cizilenBoyut = boyut;
    }
}
