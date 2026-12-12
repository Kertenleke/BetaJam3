using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Üst menüde "BetaJam3 > Yazıları Oluştur" ekler.
// Sahneye bir Canvas ve içine düzenlenebilir yazı objeleri kurar, LevelKurucu'ya bağlar:
//   Yazilar
//   ├── IpucuYazisi        (level sırasında görünen tuş tanıtımı)
//   └── EkranPaneli        (Kaybettin / Level geçiş / Tebrikler ekranı, normalde kapalı)
//       ├── Baslik
//       └── AltYazi
// Sonra bu objeleri Scene'de taşıyabilir, boyutunu, fontunu, rengini değiştirebilirsin.
public static class YaziKurulumu
{
    [MenuItem("BetaJam3/Yazıları Oluştur")]
    private static void Olustur()
    {
        var kurucu = Object.FindAnyObjectByType<LevelKurucu>();
        if (kurucu == null)
        {
            EditorUtility.DisplayDialog("BetaJam3", "Sahnede LevelKurucu bulunamadı (Level1 objesi).", "Tamam");
            return;
        }

        if (kurucu.ipucuYazisi != null || kurucu.ekranPaneli != null)
        {
            if (!EditorUtility.DisplayDialog("BetaJam3",
                    "Yazılar zaten kurulu. Yenilerini oluşturup bağlayayım mı? (Eskiler silinmez)", "Evet", "Hayır"))
                return;
        }

        // Canvas
        var canvasGo = new GameObject("Yazilar", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Undo.RegisterCreatedObjectUndo(canvasGo, "Yazıları Oluştur");
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900); // 160x90 oyunun 10 katı
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;

        // Level ipucu yazısı (alt yarı)
        string ornekIpucu = string.IsNullOrEmpty(kurucu.ipucu) ? "İpucu yazısı" : kurucu.ipucu;
        var ipucu = YaziOlustur(canvasGo.transform, "IpucuYazisi", new Vector2(0f, 0.08f), new Vector2(1f, 0.45f),
            44, FontStyles.Bold, Color.white, ornekIpucu);

        // Ekran paneli (tam ekran)
        var panelGo = new GameObject("EkranPaneli", typeof(RectTransform), typeof(Image));
        panelGo.transform.SetParent(canvasGo.transform, false);
        Doldur(panelGo.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        var arkaPlan = panelGo.GetComponent<Image>();
        arkaPlan.color = kurucu.kaybettinArkaPlan;

        var baslik = YaziOlustur(panelGo.transform, "Baslik", new Vector2(0f, 0.5f), new Vector2(1f, 0.78f),
            140, FontStyles.Bold, kurucu.kaybettinBaslikRengi, kurucu.kaybettinBaslik);
        var alt = YaziOlustur(panelGo.transform, "AltYazi", new Vector2(0f, 0.2f), new Vector2(1f, 0.5f),
            48, FontStyles.Normal, Color.white, kurucu.kaybettinAlt);

        panelGo.SetActive(false); // oyun başında kapalı; ekran gelince açılır

        // LevelKurucu'ya bağla
        Undo.RecordObject(kurucu, "Yazıları Bağla");
        kurucu.ipucuYazisi = ipucu;
        kurucu.ekranPaneli = panelGo;
        kurucu.ekranArkaPlani = arkaPlan;
        kurucu.ekranBaslikYazisi = baslik;
        kurucu.ekranAltYazisi = alt;
        EditorUtility.SetDirty(kurucu);
        EditorSceneManager.MarkSceneDirty(kurucu.gameObject.scene);

        Selection.activeGameObject = canvasGo;
        Debug.Log("Yazılar oluşturuldu. Sahneyi kaydetmeyi unutma (Ctrl+S).");
    }

    private static TextMeshProUGUI YaziOlustur(Transform ebeveyn, string ad, Vector2 min, Vector2 max,
        float boyut, FontStyles stil, Color renk, string yazi)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.transform.SetParent(ebeveyn, false);
        Doldur(go.GetComponent<RectTransform>(), min, max);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = yazi;
        tmp.fontSize = boyut;
        tmp.fontStyle = stil;
        tmp.color = renk;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void Doldur(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
