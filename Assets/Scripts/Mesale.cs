using UnityEngine;
using UnityEngine.Rendering.Universal;

// Karakterin elindeki meşale ve level'in karanlığı.
// - Level hafifçe kararır (Global Light 2D'nin parlaklığı düşer), böylece labirentin tamamı bir bakışta görünmez.
// - Karakterin elinde titreyen bir meşale olur ve etrafını aydınlatır.
// Karakter objesine kendiliğinden eklenir. Ayarlarını değiştirmek istersen Karakter objesine
// bu bileşeni sahnede elle ekle; senin değerlerin kullanılır.
public class Mesale : MonoBehaviour
{
    [Header("Karanlık")]
    [Tooltip("Level'in genel aydınlığı (1 = normal, 0 = zifiri karanlık)")]
    [Range(0f, 1f)] public float karanlik = 0.008f;

    [Header("Meşale ışığı (piksel)")]
    public float isikYaricapi = 46f;
    public float tamAydinlikYaricapi = 16f;
    public float parlaklik = 1.1f;
    public Color isikRengi = new Color(1f, 0.8f, 0.55f);
    [Tooltip("Işığın titreme miktarı")]
    [Range(0f, 0.5f)] public float titreme = 0.12f;

    [Header("Meşale görüntüsü")]
    public Color sapRengi = new Color(0.45f, 0.27f, 0.12f);
    public Color alevRengi1 = new Color(1f, 0.85f, 0.25f);
    public Color alevRengi2 = new Color(1f, 0.45f, 0.1f);
    public int pixelsPerUnit = 1;

    [Header("Gölgeler")]
    [Tooltip("Odunlar meşale ışığına göre gölge düşürsün mü")]
    public bool odunGolgeleri = true;
    [Range(0f, 1f)] public float golgeKoyulugu = 0.8f;

    // Kartopunun çukur gölgesi ışığın tersine kaysın diye
    public static Transform IsikKaynagi { get; private set; }

    private Light2D isik;
    private SpriteRenderer mesaleSr;
    private SpriteRenderer karakterSr;
    private Texture2D tex;
    private Sprite[] kareler;
    private float zaman;
    private int kare;

    private void Start()
    {
        karakterSr = GetComponent<SpriteRenderer>();

        // Level'i karart: genel ışığı kıs (yoksa oluştur), kameranın boş alan rengini de karart
        bool genelIsikVar = false;
        foreach (var l in FindObjectsByType<Light2D>(FindObjectsInactive.Exclude))
            if (l.lightType == Light2D.LightType.Global)
            {
                l.intensity = karanlik;
                genelIsikVar = true;
            }
        if (!genelIsikVar)
        {
            var genel = new GameObject("Global Light 2D").AddComponent<Light2D>();
            genel.lightType = Light2D.LightType.Global;
            genel.intensity = karanlik;
        }
        if (Camera.main != null)
        {
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = new Color(0.02f, 0.02f, 0.03f);
        }

        // Meşale görüntüsü (2x5 piksel: üstte alev, altta sap), iki kareli alev animasyonu
        var mesaleGo = new GameObject("Mesale");
        mesaleGo.transform.SetParent(transform, false);
        mesaleSr = mesaleGo.AddComponent<SpriteRenderer>();
        mesaleSr.sortingOrder = (karakterSr != null ? karakterSr.sortingOrder : 2) + 1;
        kareler = new[] { MesaleKaresi(false), MesaleKaresi(true) };
        mesaleSr.sprite = kareler[0];

        // Meşale ışığı
        var isikGo = new GameObject("MesaleIsigi");
        isikGo.transform.SetParent(mesaleGo.transform, false);
        isikGo.transform.localPosition = new Vector3(0f, 1.5f / Mathf.Max(1, pixelsPerUnit), 0f);
        isik = isikGo.AddComponent<Light2D>();
        isik.lightType = Light2D.LightType.Point;
        isik.color = isikRengi;
        isik.intensity = parlaklik;
        isik.pointLightOuterRadius = isikYaricapi / Mathf.Max(1, pixelsPerUnit);
        isik.pointLightInnerRadius = tamAydinlikYaricapi / Mathf.Max(1, pixelsPerUnit);
        isik.falloffIntensity = 0.6f;
        IsikKaynagi = isikGo.transform;

        // Odunlar meşaleye göre gölge düşürsün (karakter yürüdükçe gölgeler döner)
        if (odunGolgeleri)
        {
            isik.shadowsEnabled = true;
            isik.shadowIntensity = golgeKoyulugu;
            foreach (var o in FindObjectsByType<Odun>(FindObjectsInactive.Exclude))
            {
                if (o.GetComponent<ShadowCaster2D>() != null) continue;
                var sc = o.gameObject.AddComponent<ShadowCaster2D>();
                sc.castingOption = ShadowCaster2D.ShadowCastingOptions.CastShadow; // odunun kendisi aydınlık kalsın
            }
        }

        KonumuAyarla();
    }

    private void LateUpdate()
    {
        if (isik == null) return;
        KonumuAyarla();

        // Titreyen alev
        float n = Mathf.PerlinNoise(Time.time * 6f, 0.37f) * 2f - 1f;
        isik.intensity = parlaklik * (1f + n * titreme);
        float ppu = Mathf.Max(1, pixelsPerUnit);
        isik.pointLightOuterRadius = (isikYaricapi + n * titreme * 6f) / ppu;
        isik.pointLightInnerRadius = tamAydinlikYaricapi / ppu;
        isik.color = isikRengi;

        zaman += Time.deltaTime;
        if (zaman > 0.15f)
        {
            zaman = 0f;
            kare = 1 - kare;
            mesaleSr.sprite = kareler[kare];
        }
    }

    // Meşale karakterin baktığı taraftaki elinde durur
    private void KonumuAyarla()
    {
        float ppu = Mathf.Max(1, pixelsPerUnit);
        bool sola = karakterSr != null && karakterSr.flipX;
        float yarim = 2.5f; // karakter 5 piksel genişliğinde
        var k = GetComponent<Karakter>();
        if (k != null) yarim = k.boyut.x / 2f;
        mesaleSr.transform.localPosition = new Vector3((sola ? -(yarim + 1f) : (yarim + 1f)) / ppu, 0f, 0f);
    }

    private Sprite MesaleKaresi(bool ikinci)
    {
        // Üstten alta 5 satır: alev, alev, sap, sap, sap
        Color a1 = ikinci ? alevRengi2 : alevRengi1;
        Color a2 = ikinci ? alevRengi1 : alevRengi2;
        var t = new Texture2D(2, 5, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        // y=0 en alt
        t.SetPixel(0, 0, sapRengi); t.SetPixel(1, 0, Color.clear);
        t.SetPixel(0, 1, sapRengi); t.SetPixel(1, 1, Color.clear);
        t.SetPixel(0, 2, sapRengi); t.SetPixel(1, 2, Color.clear);
        t.SetPixel(0, 3, a2); t.SetPixel(1, 3, a1);
        t.SetPixel(0, 4, a1); t.SetPixel(1, 4, ikinci ? Color.clear : a2);
        t.Apply();
        var s = Sprite.Create(t, new Rect(0, 0, 2, 5), new Vector2(0.5f, 0.5f), Mathf.Max(1, pixelsPerUnit));
        s.hideFlags = HideFlags.HideAndDontSave;
        return s;
    }
}
