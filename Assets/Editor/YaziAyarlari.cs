using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// "Assets/Resources/Yazilar.asset" dosyasını (oyundaki bütün yazılar) oluşturur ve açar.
// Üst menü: BetaJam3 > Yazıları Düzenle
[InitializeOnLoad]
public static class YaziAyarlari
{
    private const string Klasor = "Assets/Resources";
    private const string Yol = "Assets/Resources/Yazilar.asset";

    static YaziAyarlari()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (!File.Exists(Yol)) Olustur(false);
        };
    }

    [MenuItem("BetaJam3/Yazıları Düzenle", false, 1)]
    private static void Duzenle()
    {
        var y = File.Exists(Yol) ? AssetDatabase.LoadAssetAtPath<OyunYazilari>(Yol) : Olustur(true);
        Selection.activeObject = y;
        EditorGUIUtility.PingObject(y);
    }

    private static OyunYazilari Olustur(bool sec)
    {
        if (!AssetDatabase.IsValidFolder(Klasor))
            AssetDatabase.CreateFolder("Assets", "Resources");

        var y = ScriptableObject.CreateInstance<OyunYazilari>();
        y.leveller = new[]
        {
            new OyunYazilari.LevelYazisi { sahne = "Level1", ipucu =
                "W A S D : karakteri yürüt\nKartopunu iterek mavi kareye götür\nBOŞLUK basılıyken geri yürü: kartopunu çek\nHer 6 harekette kartopu büyür\nR : baştan başla" },
            new OyunYazilari.LevelYazisi { sahne = "Level2", ipucu =
                "Lazerin üstünde bekle: kartopu küçülür\nAma çok küçülürse erir!\nDar geçitten ancak küçükken geçebilirsin" },
            new OyunYazilari.LevelYazisi { sahne = "Level3", ipucu = "Buzun üstünde kartopu durmadan kayar!" },
            new OyunYazilari.LevelYazisi { sahne = "Level4", ipucu = "" },
            new OyunYazilari.LevelYazisi { sahne = "Level5", ipucu = "Kar yığınları kartopunu büyütür!" },
        };

        AssetDatabase.CreateAsset(y, Yol);
        AssetDatabase.SaveAssets();
        Debug.Log("Oyun yazıları dosyası oluşturuldu: " + Yol + "  (BetaJam3 > Yazıları Düzenle)");
        if (sec)
        {
            Selection.activeObject = y;
            EditorGUIUtility.PingObject(y);
        }
        return y;
    }
}
