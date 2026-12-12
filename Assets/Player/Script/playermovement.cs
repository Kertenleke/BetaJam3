using System.Collections.Generic;
using System.Collections;
using UnityEngine;

// KARTOPU
// - Sahne 160x90 piksel, oynanabilir alan 136x70 piksel (ortada).
//   Kenarlarda soldan/sağdan 12, alttan/üstten 10 piksel boşluk kalır.
// - Kartopu kendi kendine hareket etmez; Karakter onu ittiğinde ya da çektiğinde KENDİ ÇAPI kadar piksel yuvarlanır.
// - Her 10 harekette bir yarıçap 1 piksel büyür.
// - Top piksel piksel çizilir (Texture'ı kod üretir), bu yüzden büyürken bulanıklaşmaz.
// - Dünya koordinatı: sahnenin ortası (0,0). 1 piksel = 1 / pixelsPerUnit birim.
public class playermovement : MonoBehaviour
{
    [Header("Piksel ayarları")]
    [Tooltip("Sprite'ların Pixels Per Unit değeriyle AYNI olmalı. 1 piksel = 1/ppu dünya birimi.")]
    public int pixelsPerUnit = 1;

    [Header("Sahne / oynanabilir alan (piksel)")]
    public int sahneGenislik = 160;
    public int sahneYukseklik = 90;
    public int oynanabilirGenislik = 136;
    public int oynanabilirYukseklik = 70;

    [Header("Kartopu")]
    [Tooltip("Başlangıç yarıçapı (piksel). Çap = 2 x yarıçap.")]
    public int baslangicYaricap = 2;
    [Tooltip("Kaç adımda bir yarıçap büyüsün?")]
    public int buyumeAdimSayisi = 10;
    [Tooltip("Her büyümede yarıçap kaç piksel artsın?")]
    public int buyumeMiktari = 1;
    public Color karRengi = Color.white;
    [Tooltip("Kartopunun kenar rengi (açık mavi)")]
    public Color kenarRenk = new Color(0.62f, 0.8f, 1f);
    [Tooltip("Kartopunun altındaki yuvarlak çukurun rengi (son değer saydamlık)")]
    public Color cukurRengi = new Color(0.8f, 0.83f, 0.9f, 0.6f);

    [Header("Hareket")]
    [Tooltip("Kayma hızı (piksel / saniye).")]
    public float kaymaHizi = 160f;
    public LayerMask duvarLayer;

    [Header("Kamera")]
    [Tooltip("Açıksa oyun başlarken kamera 160x90 pikseli tam gösterecek şekilde ayarlanır.")]
    public bool kamerayiAyarla = true;

    [Header("Referanslar")]
    [Tooltip("Topun görselinin olduğu child obje (PlayerSprite).")]
    [SerializeField] private Transform pSprite;
    [SerializeField] private Collider2D col;
    private SpriteRenderer sr;

    [Header("Durum (sadece okumak için)")]
    public int yaricap;
    public int adimSayaci;
    [Tooltip("Kapalıyken kartopu itilemez (ekranlar açıkken).")]
    public bool kontrolAktif = true;

    public int Cap => yaricap * 2;
    public Vector2Int MerkezPx => merkezPx;
    public bool Yuvarlaniyor => Vector3.Distance(transform.position, hedefPos) > 0.0001f;
    public bool LevelBitti => levelBitti;

    private Vector2Int merkezPx;     // topun merkezi, piksel cinsinden (sahne ortası = 0,0)
    private Vector3 hedefPos;
    private bool levelBitti;

    private void Start()
    {
        sr = pSprite != null ? pSprite.GetComponent<SpriteRenderer>() : null;
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        if (pSprite == null && sr != null) pSprite = sr.transform;
        if (col == null) col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false; // duvar kontrolünde topun kendisine çarpmasın diye

        if (kamerayiAyarla && Camera.main != null)
        {
            var cam = Camera.main;
            cam.orthographic = true;
            cam.orthographicSize = (sahneYukseklik / 2f) / pixelsPerUnit;
            cam.transform.position = new Vector3(0f, 0f, cam.transform.position.z);
        }

        yaricap = Mathf.Max(1, baslangicYaricap);
        adimSayaci = 0;

        // Başlangıç konumunu en yakın piksele oturt ve alanın içine al
        merkezPx = new Vector2Int(
            Mathf.RoundToInt(transform.position.x * pixelsPerUnit),
            Mathf.RoundToInt(transform.position.y * pixelsPerUnit));
        merkezPx = AlanIcineAl(merkezPx);

        transform.position = PikseldenDunyaya(merkezPx);
        hedefPos = transform.position;

        TopuCiz();
    }

    private void Update()
    {
        float h = aktifHiz > 0f ? aktifHiz : kaymaHizi;
        transform.position = Vector3.MoveTowards(transform.position, hedefPos, (h / pixelsPerUnit) * Time.deltaTime);

        IsinKontrol();
        GolgeyiIsigaGoreKaydir();
    }

    // Karakter kartopunu bir yöne iter ya da çeker. Kartopu yuvarlandıysa true döner.
    // enFazla: kartopunun gidebileceği en uzun mesafe (çekerken karakterin açtığı boşluk kadar).
    // hiz: bu hareketteki yuvarlanma hızı (piksel/sn). 0 = normal kayma hızı.
    public bool Itil(Vector2Int yon, int enFazla = int.MaxValue, float hiz = 0f)
    {
        if (levelBitti || !kontrolAktif || Yuvarlaniyor || yon == Vector2Int.zero || enFazla <= 0)
            return false;
        aktifHiz = hiz;
        return AdimAt(yon, enFazla);
    }

    private float aktifHiz;

    private bool AdimAt(Vector2Int yon, int enFazla)
    {
        // Top en fazla kendi çapı kadar yuvarlanır.
        // Yolda odun, alan kenarı ya da sığmadığı bir kapı/hedef varsa ona dayanıp durur.
        float kontrolYaricap = (yaricap - 0.1f) / pixelsPerUnit;
        Vector2Int son = merkezPx;
        Door kapi = null;
        Hedef hedef = null;
        var yiginlar = new HashSet<KarYigini>();

        int menzil = Mathf.Min(Cap, enFazla);
        for (int s = 1; s <= menzil; s++)
        {
            Vector2Int aday = AlanIcineAl(merkezPx + yon * s);
            if (aday == son) break; // kenara dayandı
            if (!Gecilir(PikseldenDunyaya(aday), kontrolYaricap, out var k, out var h)) break;

            son = aday;
            kapi = k;
            hedef = h;
            YiginlariTopla(son, kontrolYaricap, yiginlar);
            if (kapi != null || hedef != null) break; // kapıya / hedefe girdi
        }

        // Buz: itilen kartopunun merkezi buzdaysa engele çarpana ya da buzdan çıkana kadar kayar (çekerken kaymaz)
        if (enFazla == int.MaxValue && kapi == null && hedef == null)
        {
            int guvenlik = 400;
            while (guvenlik-- > 0 && Buz.Ustunde(PikseldenDunyaya(son)))
            {
                Vector2Int aday = AlanIcineAl(son + yon);
                if (aday == son) break;
                if (!Gecilir(PikseldenDunyaya(aday), kontrolYaricap, out var k, out var h)) break;
                son = aday;
                kapi = k;
                hedef = h;
                YiginlariTopla(son, kontrolYaricap, yiginlar);
                if (kapi != null || hedef != null) break;
            }
        }

        if (son == merkezPx)
            return false; // hiç kıpırdamadı, adım sayılmaz

        merkezPx = son;
        hedefPos = PikseldenDunyaya(son);
        adimSayaci++;

        if (kapi != null)
        {
            levelBitti = true;
            StartCoroutine(KapidanCik(kapi));
            return true;
        }

        // Hedef kareye değdiyse kartopu karenin ortasına yuvarlanır ve level biter
        if (hedef != null)
        {
            levelBitti = true;
            StartCoroutine(HedefeGir(hedef));
            return true;
        }

        // Kar yığınları: üstünden geçilen her yığın kartopunu hemen büyütür ve kaybolur
        int ek = 0;
        foreach (var y in yiginlar)
        {
            ek += Mathf.Max(0, y.buyutme);
            y.Topla();
        }
        if (buyumeAdimSayisi > 0 && adimSayaci % buyumeAdimSayisi == 0)
            ek += buyumeMiktari;
        if (ek > 0)
            Buyu(ek);
        return true;
    }

    private void YiginlariTopla(Vector2Int p, float R, HashSet<KarYigini> liste)
    {
        if (KarYigini.Hepsi.Count == 0) return;
        foreach (var c in Physics2D.OverlapCircleAll(PikseldenDunyaya(p), R))
            if (c.TryGetComponent(out KarYigini y) && y.isActiveAndEnabled)
                liste.Add(y);
    }

    // Top bu konumda durabilir mi? (odun yok, kapı/hedef varsa sığıyor)
    private bool Gecilir(Vector3 pos, float R, out Door kapi, out Hedef hedef)
    {
        kapi = null;
        hedef = null;
        foreach (var c in Physics2D.OverlapCircleAll(pos, R))
        {
            bool duvar = c.GetComponent<Odun>() != null || (duvarLayer.value & (1 << c.gameObject.layer)) != 0;
            if (duvar && !c.isTrigger)
                return false;

            if (c.TryGetComponent(out Door d))
            {
                if (!d.GecebilirMi(Cap)) return false;
                kapi = d;
            }
            if (c.TryGetComponent(out Hedef h))
            {
                if (h.Kilitli)
                {
                    if (LevelKurucu.Instance != null)
                        LevelKurucu.Instance.KisaMesaj(LevelKurucu.Instance.yiginGerekliYazisi);
                    return false;
                }
                if (!h.KabulEderMi(Cap))
                {
                    if (LevelKurucu.Instance != null)
                        LevelKurucu.Instance.KisaMesaj(LevelKurucu.Instance.hedefeSigmiyorYazisi);
                    return false;
                }
                hedef = h;
            }
        }
        return true;
    }

    private IEnumerator HedefeGir(Hedef hedef)
    {
        while (Yuvarlaniyor)
            yield return null;

        merkezPx = hedef.MerkezPx;
        hedefPos = PikseldenDunyaya(merkezPx);

        while (Yuvarlaniyor)
            yield return null;

        hedef.LevelTamamla();
    }

    // Top kapının içine girer, kenardan dışarı yuvarlanıp çıkar, sonra level biter
    private IEnumerator KapidanCik(Door kapi)
    {
        // Önce kapının ağzına kadar gel
        while (Vector3.Distance(transform.position, hedefPos) > 0.0001f)
            yield return null;

        // Sonra çıkış yönünde ekranın kenar boşluğuna doğru yuvarlan
        int mesafe = Mathf.Max(oynanabilirGenislik, oynanabilirYukseklik) / 2 + Cap + 4;
        merkezPx += kapi.CikisYonu * mesafe;
        hedefPos = PikseldenDunyaya(merkezPx);

        while (Vector3.Distance(transform.position, hedefPos) > 0.0001f)
            yield return null;

        kapi.LevelTamamla();
    }

    private void Buyu(int miktar)
    {
        yaricap += miktar;

        // Büyüyünce kenardan taşarsa içeri it
        merkezPx = AlanIcineAl(merkezPx);
        // Büyüyünce bir oduna gömüldüyse en yakın boş yere kaydır (yoksa hiçbir yöne itilemez, sıkışır)
        merkezPx = DuvardanCikar(merkezPx);
        hedefPos = PikseldenDunyaya(merkezPx);

        TopuCiz();

        // Artık hiçbir kapıdan / hedefe sığamıyorsa kaybettin
        if (LevelKurucu.Instance != null && !LevelKurucu.Instance.HerhangiBirCikisaSigar(Cap))
        {
            kontrolAktif = false;
            LevelKurucu.Instance.Kaybettin();
        }
    }

    // Işın: kartopu durmuşken ışına değiyorsa her "sure" saniyede bir boyut küçülür
    private float isinSayac;
    private void IsinKontrol()
    {
        if (levelBitti || Yuvarlaniyor || Isin.Hepsi.Count == 0)
        {
            isinSayac = 0f;
            return;
        }

        Isin isin = null;
        float R = (yaricap - 0.1f) / pixelsPerUnit;
        foreach (var c in Physics2D.OverlapCircleAll(PikseldenDunyaya(merkezPx), R))
            if (c.TryGetComponent(out isin)) break;

        if (isin == null)
        {
            isinSayac = 0f;
            return;
        }

        isinSayac += Time.deltaTime;
        if (isinSayac >= isin.sure)
        {
            isinSayac = 0f;

            // Başlangıç boyutundan da küçülecekse kartopu erir: kaybettin
            if (yaricap - 1 < Mathf.Max(1, baslangicYaricap))
            {
                kontrolAktif = false;
                levelBitti = true;
                if (LevelKurucu.Instance != null)
                    LevelKurucu.Instance.Kaybettin(LevelKurucu.Instance.eridiAlt);
                return;
            }

            yaricap--;
            TopuCiz();
        }
    }

    // Top bir oduna gömülmüşse, onu odunlardan kurtaran en yakın konumu bulur
    private Vector2Int DuvardanCikar(Vector2Int p)
    {
        float R = (yaricap - 0.1f) / pixelsPerUnit;
        if (DuvarYok(p, R)) return p;

        for (int d = 1; d <= Cap; d++)
        {
            Vector2Int enIyi = p;
            int enIyiUzaklik = int.MaxValue;
            for (int dx = -d; dx <= d; dx++)
            {
                for (int dy = -d; dy <= d; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != d) continue;
                    Vector2Int aday = p + new Vector2Int(dx, dy);
                    if (AlanIcineAl(aday) != aday) continue;
                    int uz = dx * dx + dy * dy;
                    if (uz < enIyiUzaklik && DuvarYok(aday, R))
                    {
                        enIyi = aday;
                        enIyiUzaklik = uz;
                    }
                }
            }
            if (enIyiUzaklik != int.MaxValue) return enIyi;
        }
        return p;
    }

    private bool DuvarYok(Vector2Int p, float R)
    {
        foreach (var c in Physics2D.OverlapCircleAll(PikseldenDunyaya(p), R))
        {
            if (c.isTrigger) continue;
            if (c.GetComponent<Odun>() != null || (duvarLayer.value & (1 << c.gameObject.layer)) != 0)
                return false;
        }
        return true;
    }

    // Topun tamamı oynanabilir alanın içinde kalacak şekilde merkezi sınırlar
    private Vector2Int AlanIcineAl(Vector2Int p)
    {
        int yariW = oynanabilirGenislik / 2;
        int yariH = oynanabilirYukseklik / 2;
        int r = Mathf.Min(yaricap, yariW, yariH);
        return new Vector2Int(
            Mathf.Clamp(p.x, -yariW + r, yariW - r),
            Mathf.Clamp(p.y, -yariH + r, yariH - r));
    }

    private Vector3 PikseldenDunyaya(Vector2Int px)
    {
        return new Vector3((float)px.x / pixelsPerUnit, (float)px.y / pixelsPerUnit, transform.position.z);
    }

    // Kartopunu piksel piksel çizer
    private SpriteRenderer golgeSr;

    // Çukur gölge, meşalenin tersi yönüne 2 piksele kadar kayar (ışık konumuna göre değişen gölge)
    private void GolgeyiIsigaGoreKaydir()
    {
        if (golgeSr == null) return;
        Vector2 kayma = new Vector2(0f, -1f);
        var isik = Mesale.IsikKaynagi;
        if (isik != null)
        {
            Vector2 fark = (Vector2)(transform.position - isik.position) * pixelsPerUnit;
            if (fark.sqrMagnitude > 0.01f)
                kayma = fark.normalized * 2f;
        }
        var hedef = new Vector3(Mathf.Round(kayma.x), Mathf.Round(kayma.y), 0f) / pixelsPerUnit;
        if (golgeSr.transform.localPosition != hedef) golgeSr.transform.localPosition = hedef;
    }

    // Kartopunun altında yuvarlak gri bir çukur: top kara gömülmüş gibi görünür
    private void GolgeCiz()
    {
        if (pSprite == null) return;
        if (golgeSr == null)
        {
            var go = new GameObject("Golge");
            go.transform.SetParent(transform, false);
            golgeSr = go.AddComponent<SpriteRenderer>();
        }

        int k = Cap + 2;                       // topun her yanından 1 piksel taşan yuvarlak
        var tex = new Texture2D(k, k, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var renkler = new Color[k * k];
        Color kenar = new Color(cukurRengi.r * 0.88f, cukurRengi.g * 0.88f, cukurRengi.b * 0.88f, Mathf.Min(1f, cukurRengi.a + 0.1f));
        float r = k / 2f;
        for (int y = 0; y < k; y++)
            for (int x = 0; x < k; x++)
            {
                float dx = x + 0.5f - r, dy = y + 0.5f - r;
                float d2 = dx * dx + dy * dy;
                if (d2 > r * r) { renkler[y * k + x] = Color.clear; continue; }
                bool dis = d2 > (r - 1f) * (r - 1f);
                renkler[y * k + x] = dis ? kenar : cukurRengi;   // dış halka daha koyu: çukur derinliği
            }
        tex.SetPixels(renkler);
        tex.Apply();

        if (golgeSr.sprite != null)
        {
            Destroy(golgeSr.sprite.texture);
            Destroy(golgeSr.sprite);
        }
        golgeSr.sprite = Sprite.Create(tex, new Rect(0, 0, k, k), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        golgeSr.sortingOrder = (sr != null ? sr.sortingOrder : 0) - 1;
        // Çukur biraz aşağıda dursun: top içine oturmuş gibi
        golgeSr.transform.localPosition = new Vector3(0f, -1f / pixelsPerUnit, 0f);
    }

    private void TopuCiz()
    {
        GolgeCiz();
        int cap = Cap;
        var tex = new Texture2D(cap, cap, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        var renkler = new Color[cap * cap];
        float r = yaricap;
        float rIc = r - 1f;
        for (int y = 0; y < cap; y++)
        {
            for (int x = 0; x < cap; x++)
            {
                float dx = x + 0.5f - r;
                float dy = y + 0.5f - r;
                float d2 = dx * dx + dy * dy;
                Color c = Color.clear;
                if (d2 <= r * r)
                    c = (d2 > rIc * rIc && yaricap > 1) ? kenarRenk : karRengi;
                renkler[y * cap + x] = c;
            }
        }
        tex.SetPixels(renkler);
        tex.Apply();

        if (sr != null)
        {
            var eski = sr.sprite;
            var sprite = Sprite.Create(tex, new Rect(0, 0, cap, cap), new Vector2(0.5f, 0.5f), pixelsPerUnit);
            sprite.name = "Kartopu";
            sr.sprite = sprite;
            sr.transform.localScale = Vector3.one;
            sr.transform.localPosition = Vector3.zero;

            if (eski != null && eski.name == "Kartopu")
            {
                Destroy(eski.texture);
                Destroy(eski);
            }
        }

        float boyut = (float)Cap / pixelsPerUnit;
        if (col is CircleCollider2D daire)
        {
            daire.radius = boyut / 2f;
            daire.offset = Vector2.zero;
        }
        else if (col is BoxCollider2D kutu)
        {
            kutu.size = new Vector2(boyut, boyut);
            kutu.offset = Vector2.zero;
        }
    }

    // Sahne ve oynanabilir alanı Scene görünümünde çizer
    private void OnDrawGizmos()
    {
        float ppu = Mathf.Max(1, pixelsPerUnit);
        Gizmos.color = Color.gray;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(sahneGenislik / ppu, sahneYukseklik / ppu, 0));
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(oynanabilirGenislik / ppu, oynanabilirYukseklik / ppu, 0));
    }
}
