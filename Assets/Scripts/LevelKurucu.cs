using System.Text.RegularExpressions;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Oyunun akışını yönetir (her level sahnesinde bir tane olur, "OyunYoneticisi" objesinde):
//  - Level sırasında ipucu yazısını gösterir
//  - Kazanınca "LEVEL X" ekranı gösterip Build Settings'teki sonraki sahneye geçer
//  - Kartopu hiçbir kapıdan geçemeyecek kadar büyürse "KAYBETTİN" ekranı gösterip sahneyi baştan başlatır
//  - R: baştan başla
//
// Level'in kendisi (odunlar, kapı, topun başlangıç yeri) sahnedeki objelerdir;
// onları Scene görünümünde sürükleyerek düzenlersin.
public class LevelKurucu : MonoBehaviour
{
    public static LevelKurucu Instance { get; private set; }

    [Header("Level")]
    [Tooltip("Boşsa sahnenin adı kullanılır.")]
    public string levelAdi = "";
    [TextArea(2, 5)]
    [Tooltip("Level sırasında ekranda yazacak yazı (boş olabilir).")]
    public string ipucu = "";
    public float ekranSuresi = 1.8f;

    [Header("Yazı objeleri (BetaJam3 > Yazıları Oluştur menüsü bağlar)")]
    [Tooltip("Level sırasında görünen ipucu yazısı. Yerini, boyutunu, fontunu, rengini objenin kendisinden değiştir.")]
    public TMP_Text ipucuYazisi;
    [Tooltip("Kaybettin / Level geçiş / Tebrikler ekranının paneli")]
    public GameObject ekranPaneli;
    public Image ekranArkaPlani;
    public TMP_Text ekranBaslikYazisi;
    public TMP_Text ekranAltYazisi;

    [Header("Ekran metinleri")]
    public string kaybettinBaslik = "KAYBETTİN!";
    [TextArea(2, 4)] public string kaybettinAlt = "Kartopu çok büyüdü, artık sığmıyor\nBaştan başlıyor...";
    [TextArea(2, 4)] public string eridiAlt = "Kartopu lazerde eridi!\nBaştan başlıyor...";
    [Tooltip("Level geçiş ekranında başlık olarak sonraki level'in adı yazar.")]
    [TextArea(1, 3)] public string gecisAlt = "Hazır ol!";
    public string bittiBaslik = "TEBRİKLER!";
    [TextArea(2, 4)] public string bittiAlt = "Tüm levelleri bitirdin\nBaştan oynamak için R'ye bas";

    [Header("Ekran renkleri")]
    public Color kaybettinArkaPlan = new Color(0.15f, 0f, 0f, 0.85f);
    public Color kaybettinBaslikRengi = new Color(1f, 0.35f, 0.35f);
    public Color gecisArkaPlan = new Color(0f, 0f, 0f, 0.85f);
    public Color gecisBaslikRengi = new Color(0.75f, 0.9f, 1f);

    private enum Ekran { Yok, Kaybettin, Gecis, Bitti }
    private Ekran ekran = Ekran.Yok;

    // Kaybettin / geçiş / tebrikler ekranı açıkken karakter yürümez
    public bool EkranAcik => ekran != Ekran.Yok;
    private string ekranBaslik = "";
    private string ekranAlt = "";

    // Yazılar dosyasından (Assets/Resources/Yazilar.asset) gelen ayarlar
    [HideInInspector] public string yiginGerekliYazisi = "Hedef kilitli!\nÖnce kar yığınını topla.";
    [HideInInspector] public string hedefeSigmiyorYazisi = "Kartopu hedefe sığmayacak kadar büyük!\nLazerde biraz küçült.";
    [Tooltip("Level başındaki yazı kaç saniye sonra kaybolsun (Yazilar dosyası varsa oradaki değer kullanılır)")]
    public float yaziSuresi = 10f;
    private float baslangicZamani;

    // Oyun boyunca hangi engellerin yazısı gösterildi (her engel türü için bir kere)
    private static readonly System.Collections.Generic.HashSet<string> gosterilenEngeller = new System.Collections.Generic.HashSet<string>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void EngelleriSifirla() { gosterilenEngeller.Clear(); }
    private Transform karakterT;
    private OyunYazilari yazilar;
    private Texture2D yaziResmi;

    private void Awake()
    {
        Instance = this;
        baslangicZamani = Time.time;
        if (GetComponent<BoyutGostergesi>() == null) gameObject.AddComponent<BoyutGostergesi>();

        // Bütün yazılar tek dosyada: BetaJam3 > Yazıları Düzenle
        var y = OyunYazilari.Yukle();
        if (y != null)
        {
            string sahneYazisi = y.Ipucu(SceneManager.GetActiveScene().name);
            if (sahneYazisi != null) ipucu = sahneYazisi;
            yaziSuresi = y.yaziSuresi;
            kaybettinBaslik = y.kaybettinBaslik;
            kaybettinAlt = y.cokBuyuduYazisi;
            eridiAlt = y.eridiYazisi;
            gecisAlt = y.gecisYazisi;
            bittiBaslik = y.bittiBaslik;
            bittiAlt = y.bittiYazisi;
            hedefeSigmiyorYazisi = y.hedefeSigmiyorYazisi;
            yiginGerekliYazisi = y.yiginGerekliYazisi;
            yazilar = y;
            yaziResmi = y.Resim(SceneManager.GetActiveScene().name);
        }

        if (ipucuYazisi != null)
        {
            bool goster = !string.IsNullOrEmpty(ipucu);
            ipucuYazisi.gameObject.SetActive(goster);
            if (goster) ipucuYazisi.text = ipucu;
        }
        if (ekranPaneli != null) ekranPaneli.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Level başındaki yazının görünürlüğü: süre dolunca son 1 saniyede solup kaybolur
    private float IpucuSaydamligi()
    {
        if (yaziSuresi <= 0f) return 1f;
        float kalan = yaziSuresi - (Time.time - baslangicZamani);
        return Mathf.Clamp01(kalan);
    }

    // Karakter bir engel türüne ilk kez yaklaşınca onun yazısını göster
    private void EngelYazilariniKontrolEt()
    {
        if (yazilar == null || ekran != Ekran.Yok) return;
        if (karakterT == null)
        {
            var k = FindAnyObjectByType<Karakter>();
            if (k == null) return;
            karakterT = k.transform;
        }
        // Başka bir yazı hâlâ ekrandaysa bitmesini bekle
        if (!string.IsNullOrEmpty(ipucu) && IpucuSaydamligi() > 0f) return;

        Vector2 p = karakterT.position;
        float mesafe = yazilar.engelYaklasma;
        if (Dene("lazer", yazilar.lazerYazisi, Isin.Hepsi, p, mesafe)) return;
        if (Dene("buz", yazilar.buzYazisi, Buz.Hepsi, p, mesafe)) return;
        if (Dene("karyigini", yazilar.karYiginiYazisi, KarYigini.Hepsi, p, mesafe)) return;
        Dene("hedef", yazilar.hedefYazisi, Hedef.Hepsi, p, mesafe);
    }

    private bool Dene<T>(string anahtar, string yazi, System.Collections.Generic.List<T> liste, Vector2 p, float mesafe) where T : Component
    {
        if (string.IsNullOrEmpty(yazi) || gosterilenEngeller.Contains(anahtar)) return false;
        foreach (var e in liste)
        {
            if (e == null || !e.gameObject.activeInHierarchy) continue;
            var c = e.GetComponent<Collider2D>();
            if (c == null) continue;
            Vector2 en = c.bounds.ClosestPoint(p);
            if (Vector2.Distance(en, p) <= mesafe)
            {
                gosterilenEngeller.Add(anahtar);
                YaziGoster(yazi);
                return true;
            }
        }
        return false;
    }

    // Level başındaki yazı kutusunda yeni bir yazı göster (aynı süre sonra kaybolur)
    public void YaziGoster(string yazi)
    {
        ipucu = yazi;
        baslangicZamani = Time.time;
        if (ipucuYazisi != null)
        {
            ipucuYazisi.text = yazi;
            ipucuYazisi.gameObject.SetActive(true);
        }
    }

    private void Update()
    {
        EngelYazilariniKontrolEt();

        if (ipucuYazisi != null && ipucuYazisi.gameObject.activeSelf && ekran == Ekran.Yok)
        {
            float a = IpucuSaydamligi();
            var c = ipucuYazisi.color;
            c.a = a;
            ipucuYazisi.color = c;
            if (a <= 0f) ipucuYazisi.gameObject.SetActive(false);
        }

        var kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame)
            YenidenBaslat();

        // ESC: giriş sayfasına dön (Build Settings'te ilk sahne menüyse)
        if (kb != null && kb.escapeKey.wasPressedThisFrame && ekran == Ekran.Yok
            && SceneManager.GetActiveScene().buildIndex > 0
            && System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(0)) == "AnaMenu")
            SceneManager.LoadScene(0);
    }

    // ---------- Oyun akışı ----------

    public void LevelKazanildi()
    {
        if (ekran != Ekran.Yok) return;

        int sonraki = SceneManager.GetActiveScene().buildIndex + 1;
        if (sonraki > 0 && sonraki < SceneManager.sceneCountInBuildSettings)
        {
            string ad = GorunenAd(System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(sonraki)));
            StartCoroutine(EkranGosterVeYukle(Ekran.Gecis, ad.ToUpper(), gecisAlt, sonraki));
        }
        else
        {
            EkranGoster(Ekran.Bitti, bittiBaslik, bittiAlt);
        }
    }

    public void Kaybettin(string altYazi = null)
    {
        if (ekran != Ekran.Yok) return;
        StartCoroutine(EkranGosterVeYukle(Ekran.Kaybettin, kaybettinBaslik, altYazi ?? kaybettinAlt, SceneManager.GetActiveScene().buildIndex));
    }

    public void YenidenBaslat()
    {
        if (ekran == Ekran.Bitti)
        {
            SceneManager.LoadScene(0);
            return;
        }
        if (ekran != Ekran.Yok) return;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private System.Collections.IEnumerator EkranGosterVeYukle(Ekran tur, string baslik, string alt, int sahne)
    {
        EkranGoster(tur, baslik, alt);
        yield return new WaitForSecondsRealtime(ekranSuresi);
        if (sahne >= 0) SceneManager.LoadScene(sahne);
        else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void EkranGoster(Ekran tur, string baslik, string alt)
    {
        ekran = tur;
        ekranBaslik = baslik;
        ekranAlt = alt;

        bool kayip = tur == Ekran.Kaybettin;
        if (ipucuYazisi != null) ipucuYazisi.gameObject.SetActive(false);
        if (ekranPaneli != null) ekranPaneli.SetActive(true);
        if (ekranArkaPlani != null) ekranArkaPlani.color = kayip ? kaybettinArkaPlan : gecisArkaPlan;
        if (ekranBaslikYazisi != null)
        {
            ekranBaslikYazisi.text = baslik;
            ekranBaslikYazisi.color = kayip ? kaybettinBaslikRengi : gecisBaslikRengi;
        }
        if (ekranAltYazisi != null) ekranAltYazisi.text = alt;
    }

    // "Level2" → "Level 2"
    private static string GorunenAd(string sahneAdi)
    {
        return Regex.Replace(sahneAdi, @"(?<=[^\d\s])(?=\d)", " ");
    }

    // Kartopu en az bir kapıdan ya da hedefe hâlâ sığıyor mu?
    public bool HerhangiBirCikisaSigar(int cap)
    {
        if (Door.Hepsi.Count == 0 && Hedef.Hepsi.Count == 0) return true; // çıkış yoksa kaybetme
        if (Isin.Hepsi.Count > 0) return true; // eriten ışın varsa kartopu küçülebilir, kaybetmiş sayılmaz
        foreach (var d in Door.Hepsi)
            if (d != null && d.GecebilirMi(cap)) return true;
        foreach (var h in Hedef.Hepsi)
            if (h != null && h.KabulEderMi(cap)) return true;
        return false;
    }

    // ---------- Kısa uyarı mesajı (ekranın üstünde birkaç saniye) ----------

    private string mesaj;
    private float mesajBitis;

    public void KisaMesaj(string yazi, float sure = 2.5f)
    {
        mesaj = yazi;
        mesajBitis = Time.time + sure;
    }

    // ---------- Yedek yazılar (yazı objeleri kurulmamışsa) ----------

    private GUIStyle stil;

    private void OnGUI()
    {
        if (!string.IsNullOrEmpty(mesaj) && Time.time < mesajBitis && ekran == Ekran.Yok)
        {
            if (stil == null)
                stil = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
            float b = Screen.height / 90f;
            YaziYaz(new Rect(0, Screen.height * 0.04f, Screen.width, Screen.height * 0.2f), mesaj,
                Mathf.RoundToInt(5f * b), new Color(1f, 0.85f, 0.4f));
        }

        bool ipucuYedek = ipucuYazisi == null && ekran == Ekran.Yok && !string.IsNullOrEmpty(ipucu) && IpucuSaydamligi() > 0f;
        bool ekranYedek = ekranPaneli == null && ekran != Ekran.Yok;
        if (!ipucuYedek && !ekranYedek) return;

        if (stil == null)
        {
            stil = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
        }

        float birim = Screen.height / 90f;

        if (ipucuYedek)
        {
            float a = IpucuSaydamligi();
            float konum = yazilar != null ? yazilar.dikeyKonum : 0.72f;
            float boyut = yazilar != null ? yazilar.yaziBoyutu : 5f;
            Color renk = yazilar != null ? yazilar.yaziRengi : Color.white;
            renk.a *= a;

            // Kutu modu: resmin dolu kısmı yazının etrafına oturtulur, yazı ekrana ve kutuya sığacak kadar küçültülür
            if (yaziResmi != null && (yazilar == null || yazilar.resmiYaziyaSigdir))
            {
                KutuluYazi(ipucu, boyut, renk, konum, a, birim);
                return;
            }

            // Yazının arkasındaki resim (yazıyla birlikte solar)
            if (yaziResmi != null)
            {
                Vector2 rb = yazilar != null ? yazilar.resimBoyutu : new Vector2(0.8f, 0.36f);
                var r = new Rect(Screen.width * (1f - rb.x) / 2f, Screen.height * konum - Screen.height * rb.y / 2f,
                    Screen.width * rb.x, Screen.height * rb.y);
                var eskiRenk = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(r, yaziResmi, (yazilar == null || yazilar.resimOraniniKoru) ? ScaleMode.ScaleToFit : ScaleMode.StretchToFill);
                GUI.color = eskiRenk;
            }

            var alan = new Rect(0, Screen.height * konum - Screen.height * 0.2f, Screen.width, Screen.height * 0.4f);
            YaziYaz(alan, ipucu, Mathf.RoundToInt(boyut * birim), renk);
            return;
        }

        var eski = GUI.color;
        GUI.color = ekran == Ekran.Kaybettin ? kaybettinArkaPlan : gecisArkaPlan;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = eski;

        Color baslikRengi = ekran == Ekran.Kaybettin ? kaybettinBaslikRengi : gecisBaslikRengi;
        YaziYaz(new Rect(0, Screen.height * 0.25f, Screen.width, Screen.height * 0.25f), ekranBaslik, Mathf.RoundToInt(14f * birim), baslikRengi);
        YaziYaz(new Rect(0, Screen.height * 0.5f, Screen.width, Screen.height * 0.3f), ekranAlt, Mathf.RoundToInt(5f * birim), Color.white);
    }

    // ---------- Resimli kutu içinde yazı ----------

    private Texture2D kirpikResim;
    private GUIStyle kutuStil;

    // Resmin saydam olmayan kısmını keser (bir kere)
    private Texture2D KirpikResim()
    {
        if (kirpikResim != null || yaziResmi == null) return kirpikResim;
        if (!yaziResmi.isReadable) return kirpikResim = yaziResmi; // okunamıyorsa olduğu gibi kullan

        var px = yaziResmi.GetPixels32();
        int w = yaziResmi.width, h = yaziResmi.height;
        int x0 = w, y0 = h, x1 = -1, y1 = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (px[y * w + x].a > 10)
                {
                    if (x < x0) x0 = x; if (x > x1) x1 = x;
                    if (y < y0) y0 = y; if (y > y1) y1 = y;
                }
        if (x1 < 0) return kirpikResim = yaziResmi;

        int cw = x1 - x0 + 1, ch = y1 - y0 + 1;
        var t = new Texture2D(cw, ch, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        t.SetPixels(yaziResmi.GetPixels(x0, y0, cw, ch));
        t.Apply();
        return kirpikResim = t;
    }

    private void KutuluYazi(string yazi, float boyut, Color renk, float konum, float saydamlik, float birim)
    {
        var tex = KirpikResim();
        int kenar = yazilar != null ? yazilar.resimKenari : 6;
        Vector2 bosluk = (yazilar != null ? yazilar.resimIcBosluk : new Vector2(8f, 5f)) * birim;

        // Yazı boyutunu ekrana sığacak kadar küçült
        int fs = Mathf.Max(8, Mathf.RoundToInt(boyut * birim));
        if (yazilar != null) { stil.font = yazilar.yaziTipi; stil.fontStyle = yazilar.kalin ? FontStyle.Bold : FontStyle.Normal; }
        stil.wordWrap = false;
        var icerik = new GUIContent(yazi);
        Vector2 olcu;
        float enGenis = Screen.width * 0.94f - bosluk.x * 2f;
        float enYuksek = Screen.height * 0.9f - bosluk.y * 2f;
        while (true)
        {
            stil.fontSize = fs;
            olcu = stil.CalcSize(icerik);
            if ((olcu.x <= enGenis && olcu.y <= enYuksek) || fs <= 8) break;
            fs--;
        }
        stil.wordWrap = true;

        // Kutu: yazı + iç boşluk; dikey konuma göre ama ekrandan taşmadan
        float kw = olcu.x + bosluk.x * 2f, kh = olcu.y + bosluk.y * 2f;
        float kx = (Screen.width - kw) / 2f;
        float ky = Mathf.Clamp(Screen.height * konum - kh / 2f, 2f, Screen.height - kh - 2f);

        if (kutuStil == null) kutuStil = new GUIStyle();
        kutuStil.normal.background = tex;
        kutuStil.border = new RectOffset(kenar, kenar, kenar, kenar);

        // Kenarlar resim pikseli büyüklüğünde ölçeklensin diye oyun pikseli ölçeğinde çiz
        var eskiMatris = GUI.matrix;
        var eskiRenk = GUI.color;
        GUI.matrix = Matrix4x4.Scale(new Vector3(birim, birim, 1f));
        GUI.color = new Color(1f, 1f, 1f, saydamlik);
        if (Event.current.type == EventType.Repaint)
            kutuStil.Draw(new Rect(kx / birim, ky / birim, kw / birim, kh / birim), false, false, false, false);
        GUI.matrix = eskiMatris;
        GUI.color = eskiRenk;

        YaziYazBoyutlu(new Rect(kx, ky, kw, kh), yazi, fs, renk);
    }

    private void YaziYazBoyutlu(Rect alan, string yazi, int fs, Color renk)
    {
        float golge = Mathf.Max(1f, fs / 12f);
        if (yazilar == null || yazilar.golge)
        {
            Color gr = yazilar != null ? yazilar.golgeRengi : new Color(0f, 0f, 0f, 0.8f);
            stil.normal.textColor = new Color(gr.r, gr.g, gr.b, gr.a * renk.a);
            GUI.Label(new Rect(alan.x + golge, alan.y + golge, alan.width, alan.height), yazi, stil);
        }
        stil.normal.textColor = renk;
        GUI.Label(alan, yazi, stil);
    }

    private void YaziYaz(Rect alan, string yazi, int boyut, Color renk)
    {
        if (yazilar != null)
        {
            stil.font = yazilar.yaziTipi;
            stil.fontStyle = yazilar.kalin ? FontStyle.Bold : FontStyle.Normal;
        }
        stil.fontSize = Mathf.Max(8, boyut);
        float golge = Mathf.Max(1f, boyut / 12f);

        if (yazilar == null || yazilar.golge)
        {
            Color gr = yazilar != null ? yazilar.golgeRengi : new Color(0f, 0f, 0f, 0.8f);
            stil.normal.textColor = new Color(gr.r, gr.g, gr.b, gr.a * renk.a);
            GUI.Label(new Rect(alan.x + golge, alan.y + golge, alan.width, alan.height), yazi, stil);
        }
        stil.normal.textColor = renk;
        GUI.Label(alan, yazi, stil);
    }
}
