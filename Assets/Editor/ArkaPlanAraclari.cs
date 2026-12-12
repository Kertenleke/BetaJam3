using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Assets/ArkaPlan klasörüne koyduğun resimler kendiliğinden piksel art ayarlarıyla içeri alınır
// (Sprite, Pixels Per Unit = 1, Point filtre, sıkıştırma yok) → bulanık olmaz.
public class ArkaPlanImport : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        string yol = assetPath.Replace('\\', '/');
        if (!yol.Contains("/ArkaPlan/") && !yol.Contains("/YaziResimleri/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 1;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        // Yazı arkası resimleri okunabilir olsun (oyun dolu kısmını kesip yazının etrafına oturtuyor)
        if (yol.Contains("/YaziResimleri/")) ti.isReadable = true;
    }

    // Ayarlar değişince bu klasörlerdeki resimler yeniden içeri alınsın
    public override uint GetVersion() => 2;
}

// Üst menü: BetaJam3 > Arka Plan
[InitializeOnLoad]
public static class ArkaPlanAraclari
{
    // Kullanıcının "son" arka planını (Son.png) bir kere tüm levellere koy
    private const string IlkArkaPlan = "Assets/ArkaPlan/Son.png";
    private static readonly string[] Silinecekler = { };

    static ArkaPlanAraclari()
    {
        EditorApplication.delayCall += IlkArkaPlaniKoy;
    }

    private static void IlkArkaPlaniKoy()
    {
        string anahtar = "BetaJam3_ArkaPlan_Son_" + Application.dataPath;
        if (EditorPrefs.GetBool(anahtar, false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        if (!File.Exists(IlkArkaPlan)) return;

        var sprite = AssetDatabase.LoadAllAssetsAtPath(IlkArkaPlan).OfType<Sprite>().FirstOrDefault();
        if (sprite == null)
        {
            // Henüz sprite olarak içeri alınmadıysa piksel ayarlarıyla yeniden al, sonra tekrar dene
            AssetDatabase.ImportAsset(IlkArkaPlan, ImportAssetOptions.ForceUpdate);
            sprite = AssetDatabase.LoadAllAssetsAtPath(IlkArkaPlan).OfType<Sprite>().FirstOrDefault();
            if (sprite == null) return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorPrefs.SetBool(anahtar, true);
        HepsineUygula(sprite);
        foreach (var yol in Silinecekler)
            if (File.Exists(yol)) AssetDatabase.MoveAssetToTrash(yol);
        Debug.Log("Son.png tüm levellere arka plan olarak kondu.");
    }

    [MenuItem("BetaJam3/Arka Plan/Seçili Resmi Bu Sahneye Koy", false, 80)]
    private static void BuSahneye()
    {
        var sprite = SeciliSprite();
        if (sprite == null) return;
        Uygula(sprite);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Arka plan bu sahneye kondu. Kaydetmeyi unutma (Ctrl+S).");
    }

    [MenuItem("BetaJam3/Arka Plan/Seçili Resmi Tüm Levellere Koy", false, 81)]
    private static void TumLevellere()
    {
        var sprite = SeciliSprite();
        if (sprite == null) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        int n = HepsineUygula(sprite);
        EditorUtility.DisplayDialog("BetaJam3", "Arka plan " + n + " levele kondu.", "Tamam");
    }

    private static int HepsineUygula(Sprite sprite)
    {
        string acik = SceneManager.GetActiveScene().path;
        var sahneler = Directory.GetFiles("Assets/Scenes", "Level*.unity").Select(p => p.Replace('\\', '/')).OrderBy(p => p).ToList();
        foreach (var yol in sahneler)
        {
            var sahne = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
            Uygula(sprite);
            EditorSceneManager.SaveScene(sahne);
        }
        if (!string.IsNullOrEmpty(acik) && File.Exists(acik))
            EditorSceneManager.OpenScene(acik, OpenSceneMode.Single);
        return sahneler.Count;
    }

    [MenuItem("BetaJam3/Arka Plan/Arka Plan Klasörünü Aç", false, 82)]
    private static void KlasoruAc()
    {
        if (!AssetDatabase.IsValidFolder("Assets/ArkaPlan"))
            AssetDatabase.CreateFolder("Assets", "ArkaPlan");
        var klasor = AssetDatabase.LoadAssetAtPath<Object>("Assets/ArkaPlan");
        EditorGUIUtility.PingObject(klasor);
        Selection.activeObject = klasor;
        EditorUtility.RevealInFinder("Assets/ArkaPlan");
    }

    private static Sprite SeciliSprite()
    {
        Sprite sprite = Selection.activeObject as Sprite;
        if (sprite == null && Selection.activeObject is Texture2D)
        {
            string yol = AssetDatabase.GetAssetPath(Selection.activeObject);
            sprite = AssetDatabase.LoadAllAssetsAtPath(yol).OfType<Sprite>().FirstOrDefault();
        }
        if (sprite == null)
        {
            EditorUtility.DisplayDialog("BetaJam3",
                "Önce Project penceresinde arka plan resmini seç.\n\n" +
                "Resmi Assets/ArkaPlan klasörüne koyarsan piksel ayarları kendiliğinden yapılır.",
                "Tamam");
        }
        return sprite;
    }

    private static void Uygula(Sprite sprite)
    {
        ArkaPlan ap = Object.FindAnyObjectByType<ArkaPlan>();
        if (ap == null)
        {
            var go = new GameObject("ArkaPlan");
            ap = go.AddComponent<ArkaPlan>();
            Undo.RegisterCreatedObjectUndo(go, "Arka Plan");
        }
        var sr = ap.GetComponent<SpriteRenderer>();
        Undo.RecordObject(sr, "Arka Plan");
        sr.sprite = sprite;
        EditorUtility.SetDirty(sr);
    }
}
