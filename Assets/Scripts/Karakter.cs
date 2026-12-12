using UnityEngine;
using UnityEngine.InputSystem;

// Oyuncunun kontrol ettiği karakter.
// - W A S D basılı tutunca piksel piksel yürür (8 yön: iki tuşa birlikte basınca çapraz).
// - Kartopuna doğru yürürse onu o yöne iter; kartopu kendi çapı kadar yuvarlanır.
// - Kartopunu çapraz yönde de itip çekebilir.
// - BOŞLUK basılıyken kartopuna yanından ya da köşesinden değip ondan uzaklaşan yöne yürürse onu ÇEKER:
//   karakter geri çekilir, kartopu da peşinden kendi çapı kadar (arkada yer azsa açılan boşluk kadar) gelir.
// - Odunlardan ve oynanabilir alanın (136x70) dışına geçemez.
// Sahnede sürükleyerek başlangıç yerini ayarlarsın.
[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
public class Karakter : MonoBehaviour
{
    [Header("Ayarlar")]
    [Tooltip("Karakterin boyutu (piksel)")]
    public Vector2Int boyut = new Vector2Int(5, 7);
    [Tooltip("Yürüme hızı (piksel / saniye)")]
    public float hiz = 40f;
    public int pixelsPerUnit = 1;
    public int oynanabilirGenislik = 136;
    public int oynanabilirYukseklik = 70;

    [Header("Referanslar")]
    public playermovement kartopu;

    [Header("Renkler")]
    [Tooltip("Açıksa her level'de kıyafet renkleri (bere, mont, pantolon) değişir; ten rengi hep doğal kalır")]
    public bool kiyafetLevelegoreDegissin = true;
    public Color bereRengi = new Color(0.85f, 0.2f, 0.25f);
    public Color tenRengi = new Color(0.96f, 0.76f, 0.6f);
    public Color gozRengi = new Color(0.1f, 0.1f, 0.15f);
    public Color montRengi = new Color(0.2f, 0.45f, 0.85f);
    public Color bacakRengi = new Color(0.2f, 0.2f, 0.3f);

    [Tooltip("Basılı tutulunca çekme yapılır")]
    public Key cekmeTusu = Key.Space;

    // Sol-alt köşenin piksel konumu (sahne ortası = 0,0)
    private Vector2Int solAlt;
    private Vector3 gorselHedef;
    private bool cekiyor;
    private float birikim;
    private SpriteRenderer sr;
    private Texture2D tex;
    private Sprite sprite;
    private Vector2Int cizilenBoyut;

    // 5x7 piksel karakter (üstten alta). R: bere, S: ten, K: göz, B: mont, D: bacak
    private static readonly string[] Desen =
    {
        ".RRR.",
        "RRRRR",
        ".SSS.",
        ".KSK.",
        "BBBBB",
        ".BBB.",
        ".D.D.",
    };

    private void OnEnable()
    {
        sr = GetComponent<SpriteRenderer>();
        cizilenBoyut = Vector2Int.zero;
        Ciz();
    }

    private void OnDisable()
    {
        Temizle();
    }

    // Her level için canlı kıyafet renkleri: bere, mont, pantolon (ten rengi hep aynı ve doğal)
    private static readonly Color[][] Kiyafetler =
    {
        new[] { new Color(0.85f, 0.15f, 0.2f), new Color(0.15f, 0.4f, 0.9f), new Color(0.15f, 0.17f, 0.3f) },  // Level1: kırmızı bere, mavi mont
        new[] { new Color(0.1f, 0.65f, 0.25f), new Color(0.95f, 0.5f, 0.08f), new Color(0.35f, 0.2f, 0.1f) },  // Level2: yeşil bere, turuncu mont
        new[] { new Color(1f, 0.8f, 0.05f), new Color(0.85f, 0.1f, 0.2f), new Color(0.2f, 0.2f, 0.22f) },      // Level3: sarı bere, kırmızı mont
        new[] { new Color(0.55f, 0.2f, 0.85f), new Color(0.05f, 0.62f, 0.65f), new Color(0.1f, 0.1f, 0.12f) },  // Level4: mor bere, turkuaz mont
        new[] { new Color(0.15f, 0.4f, 1f), new Color(1f, 0.75f, 0.05f), new Color(0.3f, 0.17f, 0.08f) },      // Level5: mavi bere, sarı mont
    };

    private void KiyafetiSec()
    {
        var m = System.Text.RegularExpressions.Regex.Match(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, @"(\d+)");
        int no = m.Success ? int.Parse(m.Groups[1].Value) : 1;
        var k = Kiyafetler[(Mathf.Max(1, no) - 1) % Kiyafetler.Length];
        bereRengi = k[0];
        montRengi = k[1];
        bacakRengi = k[2];
        tenRengi = new Color(0.96f, 0.76f, 0.6f);
        gozRengi = new Color(0.1f, 0.1f, 0.15f);
        Ciz();
    }

    private void Start()
    {
        if (!Application.isPlaying) return;
        if (kiyafetLevelegoreDegissin) KiyafetiSec();
        if (kartopu == null) kartopu = FindAnyObjectByType<playermovement>();

        // Elde meşale + hafif karanlık, kamera karakteri yakından takip etsin
        // (sahnede elle eklediysen onların ayarları kullanılır)
        if (GetComponent<Mesale>() == null) gameObject.AddComponent<Mesale>();
        var kam = Camera.main;
        if (kam != null && kam.GetComponent<KameraTakip>() == null)
            kam.gameObject.AddComponent<KameraTakip>().hedef = transform;

        float ppu = Mathf.Max(1, pixelsPerUnit);
        solAlt = new Vector2Int(
            Mathf.RoundToInt(transform.position.x * ppu - boyut.x / 2f),
            Mathf.RoundToInt(transform.position.y * ppu - boyut.y / 2f));
        solAlt = AlanIcineAl(solAlt);
        KonumuUygula();
        transform.position = gorselHedef;
    }

    private void Update()
    {
        if (cizilenBoyut != boyut) Ciz();

        if (!Application.isPlaying)
        {
            transform.localScale = Vector3.one;
            Odun.PikseleOturt(transform, boyut, pixelsPerUnit);
            return;
        }

        // Görseli mantıksal konuma doğru kaydır (çekerken yumuşak geri çekilme)
        // Çekerken karakter normal yürüme hızında geri çekilir (itmedeki tempo); yürürken görsel hemen yetişir
        float gorselHiz = (cekiyor ? hiz : Mathf.Max(hiz, 160f)) / Mathf.Max(1, pixelsPerUnit);
        transform.position = Vector3.MoveTowards(transform.position, gorselHedef, gorselHiz * Time.deltaTime);

        if (LevelKurucu.Instance != null && LevelKurucu.Instance.EkranAcik)
            return;

        // Çekme sürerken kartopu durana kadar bekle
        if (cekiyor)
        {
            if (kartopu != null && kartopu.Yuvarlaniyor) return;
            if ((transform.position - gorselHedef).sqrMagnitude > 1e-6f) return;
            cekiyor = false;
        }

        // Kartopu büyüyüp karakterin üstüne taştıysa karakteri hemen yanına çıkar,
        // böylece itme ve çekme kesintisiz devam eder
        if (kartopu != null && !kartopu.Yuvarlaniyor)
            TopunIcindenCik();

        Vector2Int yon = YonOku();
        if (yon == Vector2Int.zero)
        {
            birikim = 0f;
            return;
        }

        if (yon.x != 0) sr.flipX = yon.x < 0;

        // Çekme: tuş basılı + kartopu karakterin tam arkasında (gidiş yönünün tersinde)
        var kb = Keyboard.current;
        if (kb != null && kb[cekmeTusu].isPressed && kartopu != null && !kartopu.Yuvarlaniyor
            && !KartopunaDeger(solAlt) && TopaDegiyor() && TopdanUzaklasiyor(yon))
        {
            birikim = 0f;
            Cek(yon);
            return;
        }

        birikim += hiz * Time.deltaTime;
        while (birikim >= 1f)
        {
            birikim -= 1f;
            if (!Adim(yon))
            {
                birikim = 0f;
                break;
            }
        }
        KonumuUygula();
    }

    private Vector2Int YonOku()
    {
        var kb = Keyboard.current;
        if (kb == null) return Vector2Int.zero;
        // Çapraz da olur: W+D, W+A, S+D, S+A
        int x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
        int y = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
        return new Vector2Int(x, y);
    }

    // Bir piksel adım; çaprazda önü kapalıysa duvar boyunca kayar (sadece yatay ya da sadece dikey dener)
    private bool Adim(Vector2Int yon)
    {
        if (yon.x == 0 || yon.y == 0 || SerbestMi(solAlt + yon))
            return BirPikselGit(yon);
        if (BirPikselGit(new Vector2Int(yon.x, 0))) return true;
        return BirPikselGit(new Vector2Int(0, yon.y));
    }

    private bool BirPikselGit(Vector2Int yon)
    {
        Vector2Int yeni = solAlt + yon;
        if (!SerbestMi(yeni)) return false;

        if (kartopu != null && KartopunaDeger(yeni))
        {
            // Kartopu büyüyüp karakterin üstüne geldiyse ondan uzaklaşmaya izin ver
            bool uzaklasiyor = KartopunaDeger(solAlt) && TopaUzaklik(yeni) > TopaUzaklik(solAlt);
            if (!uzaklasiyor)
            {
                kartopu.Itil(yon); // kartopunu it; karakter bu adımda durur, sonra peşinden gider
                return false;
            }
        }

        solAlt = yeni;
        return true;
    }

    // Çek: itmedeki gibi kartopu KENDİ ÇAPI kadar yuvarlanır; karakter de o kadar geri çekilir.
    // (Karakterin arkasında o kadar yer yoksa, açılan boşluk kadar gelir.)
    private void Cek(Vector2Int yon)
    {
        int bosluk = 0;
        while (bosluk < kartopu.Cap && SerbestMi(solAlt + yon * (bosluk + 1)))
            bosluk++;
        if (bosluk == 0) return; // arkada yer yok

        var eskiTop = kartopu.MerkezPx;
        // Kartopu da karakterle aynı hızda (yürüme hızı) peşinden gelir
        if (!kartopu.Itil(yon, bosluk, hiz)) return;

        // Kartopunun gerçekten gittiği kadar geri çekil
        Vector2Int fark = kartopu.MerkezPx - eskiTop;
        int gidilen = Mathf.Abs(fark.x) + Mathf.Abs(fark.y);
        solAlt += yon * Mathf.Min(gidilen, bosluk);
        KonumuUygula();
        cekiyor = true;
    }

    private void TopunIcindenCik()
    {
        if (!KartopunaDeger(solAlt)) return;

        int menzil = kartopu.Cap + Mathf.Max(boyut.x, boyut.y);
        for (int d = 1; d <= menzil; d++)
        {
            Vector2Int enIyi = solAlt;
            int enIyiUzaklik = int.MaxValue;
            for (int dx = -d; dx <= d; dx++)
            {
                for (int dy = -d; dy <= d; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != d) continue;
                    Vector2Int aday = solAlt + new Vector2Int(dx, dy);
                    int uz = dx * dx + dy * dy;
                    if (uz < enIyiUzaklik && SerbestMi(aday) && !KartopunaDeger(aday))
                    {
                        enIyi = aday;
                        enIyiUzaklik = uz;
                    }
                }
            }
            if (enIyiUzaklik != int.MaxValue)
            {
                solAlt = enIyi;
                KonumuUygula();
                return;
            }
        }
    }

    // Karakter kartopuna herhangi bir yerinden (yanından ya da köşesinden) değiyor mu?
    private bool TopaDegiyor()
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if ((dx != 0 || dy != 0) && KartopunaDeger(solAlt + new Vector2Int(dx, dy)))
                    return true;
        return false;
    }

    // Bu yöne yürümek karakteri kartopundan uzaklaştırıyor mu? (çekme yönü)
    private bool TopdanUzaklasiyor(Vector2Int yon)
    {
        Vector2 kMerkez = (Vector2)solAlt + (Vector2)boyut / 2f;
        Vector2 fark = kMerkez - (Vector2)kartopu.MerkezPx;
        return Vector2.Dot(fark, yon) > 0.01f;
    }

    private bool SerbestMi(Vector2Int sa)
    {
        return AlanIcineAl(sa) == sa && !DuvaraCarpar(sa);
    }

    private float TopaUzaklik(Vector2Int sa)
    {
        Vector2 m = kartopu.MerkezPx;
        float nx = Mathf.Clamp(m.x, sa.x, sa.x + boyut.x);
        float ny = Mathf.Clamp(m.y, sa.y, sa.y + boyut.y);
        return (m - new Vector2(nx, ny)).sqrMagnitude;
    }

    private bool DuvaraCarpar(Vector2Int sa)
    {
        float ppu = Mathf.Max(1, pixelsPerUnit);
        Vector2 merkez = ((Vector2)sa + (Vector2)boyut / 2f) / ppu;
        Vector2 kutu = ((Vector2)boyut - new Vector2(0.2f, 0.2f)) / ppu;
        int duvarMaske = kartopu != null ? kartopu.duvarLayer.value : 0;

        foreach (var c in Physics2D.OverlapBoxAll(merkez, kutu, 0f))
        {
            if (c.isTrigger) continue;
            if (c.GetComponent<Odun>() != null || (duvarMaske & (1 << c.gameObject.layer)) != 0)
                return true;
        }
        return false;
    }

    private bool KartopunaDeger(Vector2Int sa)
    {
        Vector2 m = kartopu.MerkezPx;
        float r = kartopu.Cap / 2f;
        float nx = Mathf.Clamp(m.x, sa.x, sa.x + boyut.x);
        float ny = Mathf.Clamp(m.y, sa.y, sa.y + boyut.y);
        float dx = m.x - nx, dy = m.y - ny;
        return dx * dx + dy * dy < (r - 0.01f) * (r - 0.01f);
    }

    private Vector2Int AlanIcineAl(Vector2Int sa)
    {
        int yariW = oynanabilirGenislik / 2, yariH = oynanabilirYukseklik / 2;
        return new Vector2Int(
            Mathf.Clamp(sa.x, -yariW, yariW - boyut.x),
            Mathf.Clamp(sa.y, -yariH, yariH - boyut.y));
    }

    private void KonumuUygula()
    {
        float ppu = Mathf.Max(1, pixelsPerUnit);
        Vector2 merkez = ((Vector2)solAlt + (Vector2)boyut / 2f) / ppu;
        gorselHedef = new Vector3(merkez.x, merkez.y, transform.position.z);
    }

    // ---------- Görsel ----------

    private void Ciz()
    {
        Temizle();
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        boyut = new Vector2Int(Mathf.Max(1, boyut.x), Mathf.Max(1, boyut.y));
        int w = boyut.x, h = boyut.y;

        tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        int dw = Desen[0].Length, dh = Desen.Length;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                // Deseni karakter boyutuna yay (en yakın piksel)
                int dx = Mathf.Min(dw - 1, x * dw / w);
                int dy = Mathf.Min(dh - 1, (h - 1 - y) * dh / h);
                tex.SetPixel(x, y, Renk(Desen[dy][dx]));
            }
        }
        tex.Apply();

        sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Mathf.Max(1, pixelsPerUnit));
        sprite.hideFlags = HideFlags.HideAndDontSave;
        sprite.name = "Karakter";
        sr.sprite = sprite;
        sr.sortingOrder = 2;
        cizilenBoyut = boyut;
    }

    private Color Renk(char c)
    {
        switch (c)
        {
            case 'R': return bereRengi;
            case 'S': return tenRengi;
            case 'K': return gozRengi;
            case 'B': return montRengi;
            case 'D': return bacakRengi;
            default: return Color.clear;
        }
    }

    private void Temizle()
    {
        if (sprite != null) { if (Application.isPlaying) Destroy(sprite); else DestroyImmediate(sprite); }
        if (tex != null) { if (Application.isPlaying) Destroy(tex); else DestroyImmediate(tex); }
        sprite = null;
        tex = null;
    }
}
