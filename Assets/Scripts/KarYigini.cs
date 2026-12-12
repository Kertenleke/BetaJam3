using System.Collections.Generic;
using UnityEngine;

// Kar yığını: kartopu üstünden yuvarlanırsa yığını toplar ve hemen 1 boyut BÜYÜR, yığın kaybolur.
// Dar geçitlerden önce dikkat! Etrafından dolaşmak ya da lazerde küçülmek gerekebilir.
// Sahnede sürükleyerek yerini, Inspector'dan boyutunu (piksel) ayarlarsın.
[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
public class KarYigini : MonoBehaviour
{
    public static readonly List<KarYigini> Hepsi = new List<KarYigini>();

    [Tooltip("Yığının boyutu (piksel)")]
    public Vector2Int boyut = new Vector2Int(5, 5);
    [Tooltip("Toplayınca kartopu kaç boyut büyüsün")]
    public int buyutme = 1;
    public int pixelsPerUnit = 1;
    public Color karRengi = new Color(0.97f, 0.98f, 1f);
    public Color golgeRengi = new Color(0.62f, 0.74f, 0.9f);
    public Color kenarRengi = new Color(0.3f, 0.42f, 0.66f);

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

    // Kartopu yığını topladı
    public void Topla()
    {
        gameObject.SetActive(false);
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
        int w = boyut.x, h = boyut.y;
        Color kar = karRengi, golge = golgeRengi, kenar = kenarRengi;
        sprite = AlanCizici.Ciz(ref tex, ref sprite, boyut, pixelsPerUnit, (x, y) =>
        {
            // Tümsek şekli: ortası yüksek, kenarları alçak
            float nx = (x + 0.5f) / w * 2f - 1f;           // -1..1
            float tepe = (1f - nx * nx) * h;                 // bu sütunun yüksekliği
            float yy = y + 0.5f;
            if (yy > tepe) return Color.clear;
            if (yy > tepe - 1f) return kenar;                // üst çizgi
            if (y == 0 || nx > 0.45f) return golge;          // alt ve sağ gölge
            return kar;
        }, "KarYigini");

        var sr = GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = -1;
        cizilenBoyut = boyut;
    }
}
