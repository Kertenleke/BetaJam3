using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Giriş sayfası: oyunun adı, OYNA, SES ayarı ve ÇIKIŞ.
// - OYNA: Build Settings'teki bir sonraki sahneyi (Level1) açar.
// - SES: kaydırarak ses seviyesini ayarlarsın; ayar kaydedilir, oyun boyunca geçerlidir.
// Yazıları, renkleri ve boyutları Inspector'dan değiştirebilirsin.
public class AnaMenu : MonoBehaviour
{
    [Header("Yazılar")]
    public string oyunAdi = "KARTOPU";
    public string altBaslik = "Kartopunu it, büyüt, eritme!";
    public string oynaYazisi = "OYNA";
    public string sesYazisi = "SES";
    public string cikisYazisi = "ÇIKIŞ";

    [Header("Renkler")]
    public Color baslikRengi = new Color(0.16f, 0.3f, 0.62f);
    public Color yaziRengi = new Color(0.2f, 0.22f, 0.3f);
    public Color dugmeRengi = new Color(0.16f, 0.3f, 0.62f);
    public Color dugmeUzerindeRengi = new Color(0.27f, 0.45f, 0.82f);
    public Color dugmeYaziRengi = Color.white;

    [Header("Ayarlar")]
    [Tooltip("Oyna'ya basınca açılacak sahne. Boşsa Build Settings'teki bir sonraki sahne (Level1).")]
    public string ilkLevel = "";
    [Tooltip("Çıkış düğmesi görünsün mü (WebGL'de işe yaramaz)")]
    public bool cikisDugmesi = true;

    private GUIStyle baslikStil, yaziStil, dugmeStil;
    private Font yaziTipi;
    private bool kalin = true;
    private Texture2D dugmeTex, dugmeUzerindeTex, cubukTex, dolguTex, topTex;
    private float ses;

    private void Start()
    {
        ses = SesAyari.Seviye;

        // Bütün yazılar tek dosyada: BetaJam3 > Yazıları Düzenle
        var y = OyunYazilari.Yukle();
        if (y != null)
        {
            oyunAdi = y.oyunAdi;
            altBaslik = y.altBaslik;
            oynaYazisi = y.oynaDugmesi;
            sesYazisi = y.sesYazisi;
            cikisYazisi = y.cikisDugmesi;
            yaziTipi = y.yaziTipi;
            kalin = y.kalin;
        }
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
            Oyna();
    }

    public void Oyna()
    {
        if (!string.IsNullOrEmpty(ilkLevel))
        {
            SceneManager.LoadScene(ilkLevel);
            return;
        }
        int sonraki = SceneManager.GetActiveScene().buildIndex + 1;
        if (sonraki < SceneManager.sceneCountInBuildSettings)
            SceneManager.LoadScene(sonraki);
        else
            Debug.LogWarning("Build Settings'te menüden sonra bir level yok.");
    }

    private void Stiller(float birim)
    {
        if (dugmeTex == null)
        {
            dugmeTex = Duz(dugmeRengi);
            dugmeUzerindeTex = Duz(dugmeUzerindeRengi);
            cubukTex = Duz(new Color(0.75f, 0.8f, 0.88f));
            dolguTex = Duz(dugmeRengi);
            topTex = Duz(Color.white);
        }
        baslikStil = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(16 * birim)
        };
        baslikStil.normal.textColor = baslikRengi;
        baslikStil.font = yaziStil_font();

        yaziStil = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(4.5f * birim)
        };
        yaziStil.normal.textColor = yaziRengi;
        yaziStil.font = yaziStil_font();
        if (!kalin) { baslikStil.fontStyle = FontStyle.Normal; yaziStil.fontStyle = FontStyle.Normal; }

        dugmeStil = new GUIStyle(GUI.skin.button)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(6 * birim)
        };
        dugmeStil.font = yaziStil_font();
        dugmeStil.normal.background = dugmeTex;
        dugmeStil.hover.background = dugmeUzerindeTex;
        dugmeStil.active.background = dugmeUzerindeTex;
        dugmeStil.normal.textColor = dugmeStil.hover.textColor = dugmeStil.active.textColor = dugmeYaziRengi;
    }

    private void OnGUI()
    {
        float birim = Screen.height / 90f; // 1 oyun pikseli kaç ekran pikseli
        Stiller(birim);

        float ortaX = Screen.width / 2f;
        float y = 16 * birim;

        GUI.Label(new Rect(0, y, Screen.width, 18 * birim), oyunAdi, baslikStil);
        y += 18 * birim;
        GUI.Label(new Rect(0, y, Screen.width, 6 * birim), altBaslik, yaziStil);
        y += 10 * birim;

        float dw = 40 * birim, dh = 11 * birim;
        if (GUI.Button(new Rect(ortaX - dw / 2, y, dw, dh), oynaYazisi, dugmeStil))
            Oyna();
        y += dh + 5 * birim;

        // Ses ayarı: SES  [=====o----]  %70
        GUI.Label(new Rect(ortaX - 40 * birim, y, 14 * birim, 6 * birim), sesYazisi, yaziStil);
        Rect cubuk = new Rect(ortaX - 24 * birim, y + 2 * birim, 44 * birim, 2 * birim);
        GUI.DrawTexture(cubuk, cubukTex);
        GUI.DrawTexture(new Rect(cubuk.x, cubuk.y, cubuk.width * ses, cubuk.height), dolguTex);
        float yeni = GUI.HorizontalSlider(new Rect(cubuk.x, y, cubuk.width, 6 * birim), ses, 0f, 1f, GUIStyle.none, GUIStyle.none);
        float topX = cubuk.x + cubuk.width * yeni;
        GUI.DrawTexture(new Rect(topX - 2 * birim, y + 1 * birim, 4 * birim, 4 * birim), dolguTex);
        GUI.DrawTexture(new Rect(topX - 1.4f * birim, y + 1.6f * birim, 2.8f * birim, 2.8f * birim), topTex);
        GUI.Label(new Rect(cubuk.xMax + 2 * birim, y, 14 * birim, 6 * birim), Mathf.RoundToInt(yeni * 100) + "%", yaziStil);
        if (!Mathf.Approximately(yeni, ses))
        {
            ses = yeni;
            SesAyari.Seviye = ses;
        }
        y += 9 * birim;

        if (cikisDugmesi)
        {
            float cw = 26 * birim, ch = 8 * birim;
            if (GUI.Button(new Rect(ortaX - cw / 2, y, cw, ch), cikisYazisi, dugmeStil))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }
    }

    private Font yaziStil_font() => yaziTipi;

    private static Texture2D Duz(Color c)
    {
        var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }
}

// Ses seviyesi: kaydedilir ve oyun açılınca uygulanır (tüm sahnelerde geçerli)
public static class SesAyari
{
    private const string Anahtar = "BetaJam3_Ses";

    public static float Seviye
    {
        get => PlayerPrefs.GetFloat(Anahtar, 1f);
        set
        {
            float v = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(Anahtar, v);
            PlayerPrefs.Save();
            AudioListener.volume = v;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Uygula()
    {
        AudioListener.volume = Seviye;
    }
}
