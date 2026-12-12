using UnityEngine;

// OYUNDAKİ BÜTÜN YAZILAR TEK YERDE.
// Dosya: Assets/Resources/Yazilar.asset  (üst menü: BetaJam3 > Yazıları Düzenle)
// Bu dosyayı seçip Inspector'da yazıları değiştir; oyuna hemen yansır (sahneleri tek tek açmana gerek yok).
// Satır atlamak için yazı kutusunda Enter'a bas.
[CreateAssetMenu(fileName = "Yazilar", menuName = "BetaJam3/Oyun Yazıları")]
public class OyunYazilari : ScriptableObject
{
    [System.Serializable]
    public class LevelYazisi
    {
        [Tooltip("Sahnenin adı (Level1, Level2 ...)")]
        public string sahne;
        [TextArea(3, 8)]
        [Tooltip("Bu level başlarken ekranda çıkan yazı. Boş bırakırsan yazı çıkmaz.")]
        public string ipucu;
        [Tooltip("İsteğe bağlı: sadece bu level'de yazının arkasında çıkacak resim (boşsa aşağıdaki genel resim kullanılır)")]
        public Texture2D resim;
    }

    [Header("LEVEL BAŞINDAKİ YAZILAR")]
    [Tooltip("Level başındaki yazı kaç saniye sonra kaybolsun")]
    public float yaziSuresi = 10f;
    public LevelYazisi[] leveller;

    [Header("ENGEL YAZILARI (karakter o engele İLK KEZ yaklaşınca bir kere çıkar)")]
    [Tooltip("Karakter engele kaç piksel yaklaşınca yazı çıksın (meşale ışığı ~46 piksel)")]
    public float engelYaklasma = 28f;
    [TextArea(2, 6)] public string lazerYazisi = "Lazerin üstünde bekle: kartopu küçülür\nAma çok küçülürse erir!";
    [TextArea(2, 6)] public string buzYazisi = "Buzun üstünde kartopu durmadan kayar!";
    [TextArea(2, 6)] public string karYiginiYazisi = "Kar yığınını topla: kartopu büyür\nama gri hedef ancak öyle açılır!";
    [TextArea(2, 6)] public string hedefYazisi = "";

    [Header("YAZI STİLİ (bütün yazılar)")]
    [Tooltip("Yazı tipi (.ttf / .otf). Assets/Fontlar klasörüne at, buraya sürükle. Boşsa Unity'nin varsayılanı.")]
    public Font yaziTipi;
    public bool kalin = true;
    [Tooltip("Yazıların arkasında hafif gölge olsun mu")]
    public bool golge = true;
    public Color golgeRengi = new Color(0f, 0f, 0f, 0.8f);

    [Header("LEVEL BAŞINDAKİ YAZININ GÖRÜNÜMÜ")]
    public Color yaziRengi = Color.white;
    [Tooltip("Yazı büyüklüğü (oyun pikseli cinsinden; 5 = normal)")]
    [Range(2f, 15f)] public float yaziBoyutu = 5f;
    [Tooltip("Yazının ekrandaki dikey yeri (0 = en üst, 1 = en alt)")]
    [Range(0f, 1f)] public float dikeyKonum = 0.72f;

    [Header("YAZININ ARKASINDAKİ RESİM (yazıyla birlikte kaybolur)")]
    [Tooltip("Resmi Assets/YaziResimleri klasörüne at, buraya sürükle. Boşsa resim çıkmaz.")]
    public Texture2D yaziArkaResmi;
    [Tooltip("Resmin ekrandaki boyutu (ekranın yüzdesi: x = genişlik, y = yükseklik)")]
    public Vector2 resimBoyutu = new Vector2(0.8f, 0.36f);
    [Tooltip("Açıksa resim en-boy oranını korur (sığdırılır), kapalıysa kutuya gerilir")]
    public bool resimOraniniKoru = true;
    [Tooltip("AÇIK (önerilen): resmin dolu kısmı kesilip yazının etrafına kutu gibi oturtulur, yazı hiç taşmaz.\nKAPALI: resim olduğu gibi 'Resim Boyutu' kadar çizilir.")]
    public bool resmiYaziyaSigdir = true;
    [Tooltip("Kutu modunda resmin kenarlarının kalınlığı (resim pikseli). Kenarlar gerilmez, sadece ortası uzar.")]
    public int resimKenari = 6;
    [Tooltip("Kutu modunda yazı ile resmin kenarı arasındaki boşluk (oyun pikseli: x = yanlar, y = üst/alt)")]
    public Vector2 resimIcBosluk = new Vector2(8f, 5f);

    [Header("KAYBETTİN EKRANI")]
    public string kaybettinBaslik = "KAYBETTİN!";
    [TextArea(2, 4)] public string cokBuyuduYazisi = "Kartopu çok büyüdü, artık sığmıyor\nBaştan başlıyor...";
    [TextArea(2, 4)] public string eridiYazisi = "Kartopu lazerde eridi!\nBaştan başlıyor...";

    [Header("LEVEL GEÇİŞ EKRANI (başlıkta sıradaki level'in adı yazar)")]
    [TextArea(1, 3)] public string gecisYazisi = "Hazır ol!";

    [Header("OYUN SONU EKRANI")]
    public string bittiBaslik = "TEBRİKLER!";
    [TextArea(2, 4)] public string bittiYazisi = "Tüm levelleri bitirdin\nMenüye dönmek için R'ye bas";

    [Header("UYARILAR")]
    [TextArea(2, 4)] public string yiginGerekliYazisi = "Hedef kilitli!\nÖnce kar yığınını topla.";
    [TextArea(2, 4)] public string hedefeSigmiyorYazisi = "Kartopu hedefe sığmayacak kadar büyük!\nLazerde biraz küçült.";

    [Header("GİRİŞ SAYFASI")]
    public string oyunAdi = "KARTOPU";
    public string altBaslik = "Kartopunu it, büyüt, eritme!";
    public string oynaDugmesi = "OYNA";
    public string sesYazisi = "SES";
    public string cikisDugmesi = "ÇIKIŞ";
    public string geriDugmesi = "GERİ";

    private static OyunYazilari yuklenen;

    // Assets/Resources/Yazilar.asset dosyasını yükler (yoksa null)
    public static OyunYazilari Yukle()
    {
        if (yuklenen == null) yuklenen = Resources.Load<OyunYazilari>("Yazilar");
        return yuklenen;
    }

    // Bu sahnenin yazı arkası resmi (level'e özel yoksa genel resim)
    public Texture2D Resim(string sahneAdi)
    {
        if (leveller != null)
            foreach (var l in leveller)
                if (l != null && l.sahne == sahneAdi && l.resim != null) return l.resim;
        return yaziArkaResmi;
    }

    // Bu sahnenin level yazısı; listede yoksa null
    public string Ipucu(string sahneAdi)
    {
        if (leveller == null) return null;
        foreach (var l in leveller)
            if (l != null && l.sahne == sahneAdi) return l.ipucu;
        return null;
    }
}
