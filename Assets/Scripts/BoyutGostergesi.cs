using UnityEngine;

// Ekranın sol üstünde kartopunun büyüklüğünü gösteren küçük gösterge:
//  - kartopu simgesi + "Boyut: 8" yazısı
//  - boyut çubuğu: hedefin kabul ettiği en büyük boyuta göre doluluk (sığıyorsa yeşil, sığmıyorsa kırmızı)
//  - ince çubuk: bir sonraki büyümeye kaç hareket kaldı
// Her level'de kendiliğinden eklenir. Ayar için OyunYoneticisi objesine elle ekleyebilirsin.
public class BoyutGostergesi : MonoBehaviour
{
    [Tooltip("Göstergenin ekrandaki yeri (oyun pikseli, sol üst köşeden)")]
    public Vector2 konum = new Vector2(3f, 3f);
    [Tooltip("Gösterge büyüklüğü (1 = normal)")]
    [Range(0.5f, 2f)] public float olcek = 1f;
    public string boyutYazisi = "Boyut";
    public Color sigarRenk = new Color(0.3f, 0.85f, 0.4f);
    public Color sigmazRenk = new Color(0.95f, 0.25f, 0.2f);
    public Color buyumeRenk = new Color(0.55f, 0.75f, 1f);
    public Color zeminRenk = new Color(0f, 0f, 0f, 0.55f);

    private playermovement top;
    private Texture2D beyaz, topTex;
    private GUIStyle stil;

    private void Start()
    {
        top = FindAnyObjectByType<playermovement>();
        beyaz = Texture2D.whiteTexture;
        topTex = TopResmi(8);
    }

    // En büyük kabul edilen boyut: hedeflerin / kapıların en büyüğü
    private int SinirBoyut()
    {
        int enBuyuk = 0;
        foreach (var h in Hedef.Hepsi) if (h != null) enBuyuk = Mathf.Max(enBuyuk, h.enBuyukCap);
        foreach (var d in Door.Hepsi) if (d != null) enBuyuk = Mathf.Max(enBuyuk, d.IcGenislik);
        return enBuyuk > 0 ? enBuyuk : 20;
    }

    private void OnGUI()
    {
        if (top == null) return;
        if (LevelKurucu.Instance != null && LevelKurucu.Instance.EkranAcik) return;

        float b = Screen.height / 90f * olcek; // 1 oyun pikseli
        float x = konum.x * b, y = konum.y * b;
        int cap = top.Cap;
        int sinir = SinirBoyut();
        bool sigar = cap <= sinir;

        // Zemin
        Kutu(new Rect(x, y, 46 * b, 15 * b), zeminRenk);

        // Kartopu simgesi
        GUI.DrawTexture(new Rect(x + 2 * b, y + 2 * b, 8 * b, 8 * b), topTex);

        // Yazı
        if (stil == null) stil = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
        var yazilar = OyunYazilari.Yukle();
        if (yazilar != null && yazilar.yaziTipi != null) stil.font = yazilar.yaziTipi;
        stil.fontSize = Mathf.Max(8, Mathf.RoundToInt(4f * b));
        stil.normal.textColor = Color.white;
        GUI.Label(new Rect(x + 12 * b, y + 1 * b, 34 * b, 6 * b), boyutYazisi + ": " + cap + " / " + sinir, stil);

        // Boyut çubuğu
        Rect cubuk = new Rect(x + 12 * b, y + 7.5f * b, 31 * b, 3 * b);
        Kutu(cubuk, new Color(1f, 1f, 1f, 0.2f));
        float doluluk = Mathf.Clamp01((float)cap / Mathf.Max(1, sinir));
        Kutu(new Rect(cubuk.x, cubuk.y, cubuk.width * doluluk, cubuk.height), sigar ? sigarRenk : sigmazRenk);

        // Sonraki büyümeye kalan hareket
        int g = Mathf.Max(1, top.buyumeAdimSayisi);
        float ilerleme = (top.adimSayaci % g) / (float)g;
        Rect ince = new Rect(x + 2 * b, y + 12 * b, 41 * b, 1.2f * b);
        Kutu(ince, new Color(1f, 1f, 1f, 0.15f));
        Kutu(new Rect(ince.x, ince.y, ince.width * ilerleme, ince.height), buyumeRenk);
    }

    private void Kutu(Rect r, Color c)
    {
        var eski = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, beyaz);
        GUI.color = eski;
    }

    private Texture2D TopResmi(int n)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
        float r = n / 2f;
        Color kar = top != null ? top.karRengi : Color.white;
        Color kenar = top != null ? top.kenarRenk : new Color(0.16f, 0.3f, 0.62f);
        for (int yy = 0; yy < n; yy++)
            for (int xx = 0; xx < n; xx++)
            {
                float dx = xx + 0.5f - r, dy = yy + 0.5f - r, d2 = dx * dx + dy * dy;
                t.SetPixel(xx, yy, d2 > r * r ? Color.clear : d2 > (r - 1) * (r - 1) ? kenar : kar);
            }
        t.Apply();
        return t;
    }
}
