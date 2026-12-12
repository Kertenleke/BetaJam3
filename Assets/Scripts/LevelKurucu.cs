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

    private void Awake()
    {
        Instance = this;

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

    private void Update()
    {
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

        bool ipucuYedek = ipucuYazisi == null && ekran == Ekran.Yok && !string.IsNullOrEmpty(ipucu);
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
            var alan = new Rect(0, Screen.height * 0.55f, Screen.width, Screen.height * 0.35f);
            YaziYaz(alan, ipucu, Mathf.RoundToInt(5f * birim), Color.white);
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

    private void YaziYaz(Rect alan, string yazi, int boyut, Color renk)
    {
        stil.fontSize = Mathf.Max(8, boyut);
        float golge = Mathf.Max(1f, boyut / 12f);

        stil.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(alan.x + golge, alan.y + golge, alan.width, alan.height), yazi, stil);
        stil.normal.textColor = renk;
        GUI.Label(alan, yazi, stil);
    }
}
