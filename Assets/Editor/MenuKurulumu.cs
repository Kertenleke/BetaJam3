using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Giriş sayfası sahnesini (Assets/Scenes/AnaMenu.unity) oluşturur ve oyunun ilk sahnesi yapar.
// Hiç yoksa Unity açılınca kendiliğinden bir kere oluşturulur; menüden de çalıştırabilirsin:
//   BetaJam3 > Giriş Sayfasını Oluştur
[InitializeOnLoad]
public static class MenuKurulumu
{
    private const string Yol = "Assets/Scenes/AnaMenu.unity";
    private const string ArkaPlanResmi = "Assets/ArkaPlan/Son.png";

    static MenuKurulumu()
    {
        EditorApplication.delayCall += Otomatik;
    }

    private static void Otomatik()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        string anahtar = "BetaJam3_AnaMenu_" + Application.dataPath;
        if (EditorPrefs.GetBool(anahtar, false) || File.Exists(Yol)) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorPrefs.SetBool(anahtar, true);
        Olustur();
    }

    [MenuItem("BetaJam3/Giriş Sayfasını Oluştur", false, 90)]
    private static void MenudenOlustur()
    {
        if (File.Exists(Yol) &&
            !EditorUtility.DisplayDialog("BetaJam3", "AnaMenu sahnesi zaten var. Baştan oluşturulsun mu? (İçindeki değişiklikler silinir)", "Evet", "Vazgeç"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Olustur();
    }

    private static void Olustur()
    {
        string acik = SceneManager.GetActiveScene().path;

        var sahne = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var kamGo = new GameObject("Main Camera");
        kamGo.tag = "MainCamera";
        var kam = kamGo.AddComponent<Camera>();
        kam.orthographic = true;
        kam.orthographicSize = 45f; // 160x90 piksel ekran
        kam.clearFlags = CameraClearFlags.SolidColor;
        kam.backgroundColor = new Color(1f, 0.99f, 0.96f);
        kamGo.transform.position = new Vector3(0, 0, -10);
        kamGo.AddComponent<AudioListener>();

        var menuGo = new GameObject("AnaMenu");
        menuGo.AddComponent<AnaMenu>();

        var resim = AssetDatabase.LoadAllAssetsAtPath(ArkaPlanResmi).OfType<Sprite>().FirstOrDefault();
        if (resim != null)
        {
            var apGo = new GameObject("ArkaPlan");
            apGo.AddComponent<ArkaPlan>();
            apGo.GetComponent<SpriteRenderer>().sprite = resim;
        }

        EditorSceneManager.SaveScene(sahne, Yol);
        IlkSahneYap();

        if (!string.IsNullOrEmpty(acik) && File.Exists(acik))
            EditorSceneManager.OpenScene(acik, OpenSceneMode.Single);
        Debug.Log("Giriş sayfası oluşturuldu: " + Yol + " (oyunun ilk sahnesi)");
    }

    // AnaMenu'yü Build Settings'in en başına koy
    public static void IlkSahneYap()
    {
        if (!File.Exists(Yol)) return;
        var liste = EditorBuildSettings.scenes.Where(s => s.path != Yol).ToList();
        liste.Insert(0, new EditorBuildSettingsScene(Yol, true));
        EditorBuildSettings.scenes = liste.ToArray();
    }
}
