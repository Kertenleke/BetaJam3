using UnityEngine;

// Kamera karakteri yumuşakça takip eder ve biraz yakından bakar.
// Ekran 160x90'lık sahnenin dışına taşmaz (kenara gelince kamera durur, karakter yürümeye devam eder).
// Main Camera'ya kendiliğinden eklenir. Ayarlarını değiştirmek istersen Main Camera'ya
// bu bileşeni sahnede elle ekle; senin değerlerin kullanılır.
[RequireComponent(typeof(Camera))]
public class KameraTakip : MonoBehaviour
{
    public Transform hedef;
    [Tooltip("Ne kadar yakından baksın? 1 = tüm sahne (160x90), 2 = iki kat yakın (80x45)")]
    [Range(1f, 4f)] public float yakinlik = 2.2f;
    [Tooltip("Takip hızı: büyükse kamera karaktere daha çabuk yetişir")]
    public float takipHizi = 6f;
    public int sahneGenislik = 160;
    public int sahneYukseklik = 90;
    public int pixelsPerUnit = 1;

    private Camera kam;
    private bool ilkKare = true;

    private void Awake()
    {
        kam = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        if (hedef == null)
        {
            var k = FindAnyObjectByType<Karakter>();
            if (k == null) return;
            hedef = k.transform;
        }

        float ppu = Mathf.Max(1, pixelsPerUnit);
        kam.orthographic = true;
        kam.orthographicSize = (sahneYukseklik / 2f) / ppu / Mathf.Max(1f, yakinlik);

        // Kameranın göreceği alanın yarısı
        float yariH = kam.orthographicSize;
        float yariW = yariH * kam.aspect;
        float sahneYariW = sahneGenislik / 2f / ppu;
        float sahneYariH = sahneYukseklik / 2f / ppu;

        Vector3 hedefPos = hedef.position;
        float x = yariW >= sahneYariW ? 0f : Mathf.Clamp(hedefPos.x, -sahneYariW + yariW, sahneYariW - yariW);
        float y = yariH >= sahneYariH ? 0f : Mathf.Clamp(hedefPos.y, -sahneYariH + yariH, sahneYariH - yariH);
        var istenen = new Vector3(x, y, transform.position.z);

        if (ilkKare)
        {
            transform.position = istenen;
            ilkKare = false;
            return;
        }

        float t = 1f - Mathf.Exp(-takipHizi * Time.deltaTime);
        var yeni = Vector3.Lerp(transform.position, istenen, t);

        // Ekran pikseline oturt (piksel art titremesin)
        float ekranPikseli = (2f * yariH) / Mathf.Max(1, Screen.height);
        yeni.x = Mathf.Round(yeni.x / ekranPikseli) * ekranPikseli;
        yeni.y = Mathf.Round(yeni.y / ekranPikseli) * ekranPikseli;
        transform.position = yeni;
    }
}
