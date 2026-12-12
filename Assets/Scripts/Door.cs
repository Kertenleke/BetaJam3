using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Level sonu kapısı (iki odunun arası). Sahnede yeşil kutu olarak görünür.
// Oynanabilir alanın bir kenarına dayalı koy: top o kenardan dışarı çıkar.
// Kartopunun çapı kapının iç genişliğine eşit ya da küçükse geçer, büyükse kapı duvar gibi davranır.
// İç genişlik: sağ/sol kenardaki kapıda boyutun yüksekliği, üst/alt kenardakinde genişliği.
[ExecuteAlways]
[RequireComponent(typeof(BoxCollider2D))]
public class Door : MonoBehaviour
{
    public static readonly List<Door> Hepsi = new List<Door>();

    [Tooltip("Kapının boyutu (piksel). Örn: sağ kenarda 5 x 14 → iç genişlik 14")]
    public Vector2Int boyut = new Vector2Int(5, 14);
    public int pixelsPerUnit = 1;
    public int oynanabilirGenislik = 136;
    public int oynanabilirYukseklik = 70;

    public int IcGenislik => CikisYonu.x != 0 ? boyut.y : boyut.x;

    // Kapı hangi kenara en yakınsa top o yöne çıkar
    public Vector2Int CikisYonu
    {
        get
        {
            float ppu = Mathf.Max(1, pixelsPerUnit);
            Vector2 c = transform.position * ppu;
            float sag = oynanabilirGenislik / 2f - (c.x + boyut.x / 2f);
            float sol = (c.x - boyut.x / 2f) + oynanabilirGenislik / 2f;
            float ust = oynanabilirYukseklik / 2f - (c.y + boyut.y / 2f);
            float alt = (c.y - boyut.y / 2f) + oynanabilirYukseklik / 2f;

            float enAz = Mathf.Min(Mathf.Min(sag, sol), Mathf.Min(ust, alt));
            if (enAz == sag) return Vector2Int.right;
            if (enAz == sol) return Vector2Int.left;
            if (enAz == ust) return Vector2Int.up;
            return Vector2Int.down;
        }
    }

    private void OnEnable()
    {
        if (!Hepsi.Contains(this)) Hepsi.Add(this);
        Guncelle();
    }

    private void OnDisable()
    {
        Hepsi.Remove(this);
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
            Odun.PikseleOturt(transform, boyut, pixelsPerUnit);
        }

        var col = GetComponent<BoxCollider2D>();
        var boy = (Vector2)boyut / Mathf.Max(1, pixelsPerUnit);
        if (col.size != boy) col.size = boy;
        col.offset = Vector2.zero;
        col.isTrigger = true;
    }

    public bool GecebilirMi(int topCapi)
    {
        return topCapi <= IcGenislik;
    }

    public void LevelTamamla()
    {
        Debug.Log("Level tamamlandı!");

        if (LevelKurucu.Instance != null)
        {
            LevelKurucu.Instance.LevelKazanildi();
            return;
        }

        int sonraki = SceneManager.GetActiveScene().buildIndex + 1;
        if (sonraki < SceneManager.sceneCountInBuildSettings)
            SceneManager.LoadScene(sonraki);
    }

    private void OnDrawGizmos()
    {
        float ppu = Mathf.Max(1, pixelsPerUnit);
        Vector3 boy = new Vector3(boyut.x, boyut.y, 0) / ppu;

        Gizmos.color = new Color(0f, 1f, 0f, 0.35f);
        Gizmos.DrawCube(transform.position, boy);
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position, boy);

        // Çıkış yönü oku
        Vector3 yon = new Vector3(CikisYonu.x, CikisYonu.y, 0);
        Vector3 bas = transform.position;
        Vector3 son = bas + yon * (8f / ppu);
        Gizmos.DrawLine(bas, son);
        Vector3 dik = new Vector3(-yon.y, yon.x, 0) * (2f / ppu);
        Gizmos.DrawLine(son, son - yon * (2f / ppu) + dik);
        Gizmos.DrawLine(son, son - yon * (2f / ppu) - dik);
    }
}
