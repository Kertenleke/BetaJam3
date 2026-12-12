using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Üst menüdeki "BetaJam3" araçları:
//   Level Sahnelerini Kur  → Level1..Level5 sahnelerini oluşturur (hiç level yoksa kendiliğinden de çalışır)
//   Yeni Level             → Açık sahneyi kopyalayıp sıradaki LevelN sahnesini yapar
//   Odun Ekle / Kapı Ekle  → Scene görünümünün ortasına odun / kapı koyar
//   Level Sırasını Güncelle → Assets/Scenes içindeki Level1, Level2... sahnelerini Build Settings'e sırayla yazar
[InitializeOnLoad]
public static class LevelAraclari
{
    // Hiç level sahnesi yoksa Unity açılınca / derleme bitince levelleri kendiliğinden kurar
    static LevelAraclari()
    {
        EditorApplication.delayCall += OtomatikKur;
    }

    private static void OtomatikKur()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        if (!LevelSahneleri().Any())
        {
            if (SessionState.GetBool("BetaJam3_OtomatikKuruldu", false)) return;
            SessionState.SetBool("BetaJam3_OtomatikKuruldu", true);
            LevelSahneleriniKur();
            return;
        }
        EngelleriOtomatikEkle();
    }

    // Level3-5: daha karmaşık labirentler (bir kere).
    // Sadece hiç elle değiştirilmemiş sahnelere dokunur: dosyanın tarihi Claude'un yazdığı tarihle aynıysa.
    private static readonly Dictionary<string, long> DokunulmamisTarih = new Dictionary<string, long>
    {
        { "Level3", 1797052724829L },
        { "Level4", 1797052724993L },
        { "Level5", 1797052725146L },
    };

    private static void EngelleriOtomatikEkle()
    {
        string anahtar = "BetaJam3_Engeller_v4_" + Application.dataPath;
        if (EditorPrefs.GetBool(anahtar, false)) return;
        EditorPrefs.SetBool(anahtar, true);

        var yapilacak = new List<string>();
        foreach (var kv in DokunulmamisTarih)
        {
            string yol = $"{SahneKlasoru}/{kv.Key}.unity";
            if (!File.Exists(yol)) continue;
            long ms = (long)(File.GetLastWriteTimeUtc(yol) - new System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc)).TotalMilliseconds;
            if (System.Math.Abs(ms - kv.Value) <= 2) yapilacak.Add(kv.Key);
        }
        if (yapilacak.Count == 0) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        LevelleriYenidenKur(yapilacak);
        Debug.Log("Yeni engeller eklendi: " + string.Join(", ", yapilacak));
    }

    [MenuItem("BetaJam3/Gelişmiş/Level 2-5'i Baştan Kur (değişiklikleri siler!)", false, 100)]
    private static void Level25YenidenKurMenu()
    {
        if (!EditorUtility.DisplayDialog("BetaJam3",
                "Level2, Level3, Level4 ve Level5 baştan kurulacak. Bu levellerde elle yaptığın değişiklikler SİLİNİR. Devam?",
                "Evet, yeniden kur", "Vazgeç"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        LevelleriYenidenKur(new List<string> { "Level2", "Level3", "Level4", "Level5" });
    }

    private static void LevelleriYenidenKur(List<string> adlar)
    {
        string acik = SceneManager.GetActiveScene().path;
        foreach (var ad in adlar)
        {
            var v = IlkLeveller.FirstOrDefault(x => x.ad == ad);
            string yol = $"{SahneKlasoru}/{ad}.unity";
            if (v == null || !File.Exists(yol)) continue;

            var sahne = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
            // Eski level parçalarını sil
            foreach (var t in TumObjeler())
            {
                if (t == null) continue;
                var go = t.gameObject;
                if (go.GetComponent<Odun>() || go.GetComponent<Door>() || go.GetComponent<Hedef>() ||
                    go.GetComponent<Isin>() || go.GetComponent<Buz>() || go.GetComponent<KarYigini>())
                    Object.DestroyImmediate(go);
            }
            LevelKur(v);
            EditorSceneManager.SaveScene(sahne);
        }
        if (!string.IsNullOrEmpty(acik) && File.Exists(acik))
            EditorSceneManager.OpenScene(acik, OpenSceneMode.Single);
    }

    private const string SahneKlasoru = "Assets/Scenes";
    private const int AlanW = 136, AlanH = 70;

    // ---------- İlk kurulum: Level1..Level5 ----------

    private class Dik
    {
        public int x, y, w, h;
        public Vector2Int yon; // sadece lazer için: ateş yönü
        public Dik(int x, int y, int w, int h) { this.x = x; this.y = y; this.w = w; this.h = h; }
        public Dik(int x, int y, int w, int h, int dx, int dy) : this(x, y, w, h) { yon = new Vector2Int(dx, dy); }
    }

    private class Veri
    {
        public string ad;
        public Vector2Int baslangic;        // kartopunun sol-üst pikseli (çizim koordinatı)
        public Vector2Int karakterBaslangic; // karakterin sol-üst pikseli
        public int buyumeAdim = 10;           // kartopu kaç itişte bir büyür
        public Dik[] odunlar;
        public Dik kapi;                     // kenardan çıkış kapısı (yoksa null)
        public Dik hedef;                    // kartopunun götürüleceği kare (yoksa null)
        public int hedefEnBuyukCap = 16;
        public Dik[] isinlar;                // kartopunu eriten lazerler (ince çubuk, bir ucu kaynak)
        public Dik[] buzlar;                 // kartopunun kaydığı buz zeminler
        public Dik[] yiginlar;               // kartopunu büyüten kar yığınları
        public string ipucu;
    }

    // Doğrulandı: hepsi oyundaki kurallarla (karakter + itme/çekme + büyüme + ışın + buz) çözülebilir.
    private static readonly Veri[] IlkLeveller =
    {
        // Senin çizimin (aralıklar 22 piksel)
        new Veri
        {
            ad = "Level1",
            baslangic = new Vector2Int(6, 30),
            karakterBaslangic = new Vector2Int(130, 0),
            buyumeAdim = 10,
            odunlar = new[]
            {
                new Dik(12, 0, 7, 48),
                new Dik(32, 22, 7, 48),
                new Dik(54, 0, 8, 48),
                new Dik(80, 22, 9, 48),
                new Dik(111, 0, 5, 48),
            },
            hedef = new Dik(119, 3, 9, 9),
            hedefEnBuyukCap = 16,
            ipucu = "W A S D : karakteri yürüt\nKartopunu iterek mavi kareye götür\nBOŞLUK basılıyken geri yürü: kartopunu çek\nHer 10 harekette kartopu büyür\nR : baştan başla",
        },
        // Labirent 1 - kolay
        new Veri
        {
            ad = "Level2",
            baslangic = new Vector2Int(11, 50),
            karakterBaslangic = new Vector2Int(2, 61),
            buyumeAdim = 10,
            odunlar = new[]
            {
                new Dik(25, 0, 4, 36),
                new Dik(52, 34, 4, 36),
                new Dik(53, 33, 30, 4),
                new Dik(81, 33, 29, 4),
                new Dik(109, 33, 17, 4), // dar geçit
            },
            hedef = new Dik(64, 48, 9, 9),
            hedefEnBuyukCap = 12,
            isinlar = new[] { new Dik(75, 0, 3, 34, 0, -1) }, // üst kenardan aşağı, alttaki oduna kadar
            ipucu = "Lazerin üstünde bekle: kartopu küçülür\nAma çok küçülürse erir!\nDar geçitten ancak küçükken geçebilirsin",
        },
        // Labirent 2 (8x3, buz + lazer)
        new Veri
        {
            ad = "Level3",
            baslangic = new Vector2Int(6, 56),
            karakterBaslangic = new Vector2Int(2, 61),
            buyumeAdim = 10,
            odunlar = new[]
            {
                new Dik(15, 22, 4, 26),
                new Dik(32, 46, 4, 24),
                new Dik(49, 22, 4, 26),
                new Dik(83, 22, 4, 26),
                new Dik(100, 46, 4, 24),
                new Dik(15, 0, 4, 24),
                new Dik(32, 22, 4, 26),
                new Dik(49, 0, 4, 24),
                new Dik(67, 21, 19, 4),
                new Dik(50, 45, 19, 4),
                new Dik(101, 45, 19, 4),
                new Dik(84, 21, 19, 4),
                new Dik(101, 21, 19, 4),
                new Dik(67, 45, 19, 4),
                new Dik(52, 21, 5, 4), // dar geçit
            },
            hedef = new Dik(72, 31, 9, 9),
            hedefEnBuyukCap = 16,
            isinlar = new[] { new Dik(95, 0, 3, 22, 0, -1) },
            buzlar = new[] { new Dik(36, 56, 60, 8) },
            ipucu = "Buzun üstünde kartopu durmadan kayar!",
        },
        // Labirent 3 (8x4, buz + lazer)
        new Veri
        {
            ad = "Level4",
            baslangic = new Vector2Int(6, 59),
            karakterBaslangic = new Vector2Int(1, 54),
            buyumeAdim = 10,
            odunlar = new[]
            {
                new Dik(83, 51, 4, 19),
                new Dik(66, 17, 4, 19),
                new Dik(100, 15, 4, 19),
                new Dik(15, 34, 4, 19),
                new Dik(83, 34, 4, 19),
                new Dik(32, 34, 4, 19),
                new Dik(66, 34, 4, 19),
                new Dik(32, 17, 4, 19),
                new Dik(49, 0, 4, 19),
                new Dik(117, 0, 4, 19),
                new Dik(67, 16, 19, 4),
                new Dik(84, 33, 19, 4),
                new Dik(16, 16, 19, 4),
                new Dik(101, 50, 19, 4),
                new Dik(50, 16, 19, 4),
                new Dik(16, 50, 19, 4),
                new Dik(33, 33, 19, 4),
                new Dik(101, 33, 19, 4),
                new Dik(50, 50, 19, 4),
                new Dik(0, 16, 18, 4),
                new Dik(118, 50, 18, 4),
                new Dik(117, 53, 4, 7), // dar geçit
            },
            hedef = new Dik(123, 57, 9, 9),
            hedefEnBuyukCap = 20,
            isinlar = new[] { new Dik(86, 62, 25, 3, 1, 0) },
            buzlar = new[] { new Dik(88, 40, 30, 8) },
            ipucu = "",
        },
        // Labirent 4 (8x4, buz + lazer + kar yığını) - en zor
        new Veri
        {
            ad = "Level5",
            baslangic = new Vector2Int(6, 59),
            karakterBaslangic = new Vector2Int(1, 54),
            buyumeAdim = 14,
            odunlar = new[]
            {
                new Dik(83, 51, 4, 19),
                new Dik(66, 17, 4, 19),
                new Dik(100, 17, 4, 19),
                new Dik(15, 34, 4, 19),
                new Dik(49, 34, 4, 19),
                new Dik(66, 51, 4, 19),
                new Dik(49, 17, 4, 19),
                new Dik(117, 17, 4, 19),
                new Dik(66, 34, 4, 19),
                new Dik(100, 34, 4, 19),
                new Dik(32, 17, 4, 19),
                new Dik(49, 0, 4, 19),
                new Dik(117, 0, 4, 19),
                new Dik(67, 16, 19, 4),
                new Dik(84, 33, 19, 4),
                new Dik(33, 50, 19, 4),
                new Dik(16, 16, 19, 4),
                new Dik(101, 50, 19, 4),
                new Dik(84, 16, 19, 4),
                new Dik(16, 50, 19, 4),
                new Dik(0, 16, 18, 4),
                new Dik(69, 33, 3, 4), // dar geçit
            },
            hedef = new Dik(89, 22, 9, 9),
            hedefEnBuyukCap = 20,
            isinlar = new[] { new Dik(69, 42, 14, 3, 1, 0) },
            buzlar = new[] { new Dik(55, 4, 55, 8) },
            yiginlar = new[] { new Dik(60, 59, 5, 5) }, // toplanması şart (Hedef: Yiginlar Gerekli)
            ipucu = "Kar yığınları kartopunu büyütür!",
        },
    };

    [MenuItem("BetaJam3/Level Sahnelerini Kur (Level1-Level5)", false, 0)]
    private static void LevelSahneleriniKur()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string kaynak = SahneKlasoru + "/SampleScene.unity";
        if (!File.Exists(kaynak)) kaynak = SceneManager.GetActiveScene().path;
        if (string.IsNullOrEmpty(kaynak) || !File.Exists(kaynak))
        {
            EditorUtility.DisplayDialog("BetaJam3", "Kopyalanacak sahne bulunamadı (Assets/Scenes/SampleScene.unity).", "Tamam");
            return;
        }

        // Var olan level sahnelerine ASLA dokunulmaz; sadece eksik olanlar oluşturulur
        var atlananlar = new List<string>();
        foreach (var v in IlkLeveller)
        {
            string yol = $"{SahneKlasoru}/{v.ad}.unity";
            if (File.Exists(yol))
            {
                atlananlar.Add(v.ad);
                continue;
            }
            AssetDatabase.CopyAsset(kaynak, yol);

            var sahne = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
            LevelKur(v);
            EditorSceneManager.SaveScene(sahne);
        }

        LevelSirasiniGuncelle();
        EditorSceneManager.OpenScene($"{SahneKlasoru}/{IlkLeveller[0].ad}.unity", OpenSceneMode.Single);
        string not = atlananlar.Count > 0
            ? "\n\nZaten var olduğu için dokunulmayanlar: " + string.Join(", ", atlananlar)
            : "";
        EditorUtility.DisplayDialog("BetaJam3",
            "Level sahneleri hazır ve Build Settings'e eklendi.\nŞu an Level1 açık. Play'e basınca Level1'den başlar." + not,
            "Tamam");
    }

    private static void LevelKur(Veri v)
    {
        // Eski / gereksiz objeleri temizle
        foreach (var t in TumObjeler())
        {
            if (t == null) continue;
            if (t.name == "Wall" && !t.gameObject.activeSelf) Object.DestroyImmediate(t.gameObject);
        }

        var tasarim = LevelDesignBul();

        // Oyun yöneticisi
        var kurucu = Object.FindAnyObjectByType<LevelKurucu>();
        if (kurucu == null)
        {
            var go = new GameObject("OyunYoneticisi");
            kurucu = go.AddComponent<LevelKurucu>();
        }
        kurucu.gameObject.name = "OyunYoneticisi";
        kurucu.transform.SetParent(null, false);
        kurucu.levelAdi = v.ad;
        kurucu.ipucu = v.ipucu;
        EditorUtility.SetDirty(kurucu);

        // Kartopunu başlangıca koy
        var oyuncu = Object.FindAnyObjectByType<playermovement>();
        if (oyuncu != null)
        {
            oyuncu.gameObject.name = "Kartopu";
            oyuncu.buyumeAdimSayisi = v.buyumeAdim;
            int r = Mathf.Max(1, oyuncu.baslangicYaricap);
            oyuncu.transform.position = new Vector3(
                v.baslangic.x - AlanW / 2 + r,
                AlanH / 2 - v.baslangic.y - r,
                oyuncu.transform.position.z);
            EditorUtility.SetDirty(oyuncu);
            EditorUtility.SetDirty(oyuncu.transform);
        }

        // Karakter
        var karakter = Object.FindAnyObjectByType<Karakter>();
        if (karakter == null)
            karakter = new GameObject("Karakter").AddComponent<Karakter>();
        karakter.kartopu = oyuncu;
        karakter.transform.position = new Vector3(
            v.karakterBaslangic.x - AlanW / 2f + karakter.boyut.x / 2f,
            AlanH / 2f - v.karakterBaslangic.y - karakter.boyut.y / 2f, 0f);
        EditorUtility.SetDirty(karakter);

        // Odunlar
        for (int i = 0; i < v.odunlar.Length; i++)
        {
            var d = v.odunlar[i];
            var go = new GameObject("Odun " + (i + 1));
            go.transform.SetParent(tasarim, false);
            go.transform.position = Merkez(d);
            go.AddComponent<Odun>().boyut = new Vector2Int(d.w, d.h);
            go.transform.position = Merkez(d); // boyut verildikten sonra yeniden konumla (piksel kaymasın)
        }

        // Kapı
        if (v.kapi != null)
        {
            var go = new GameObject("Kapi");
            go.transform.SetParent(tasarim, false);
            go.transform.position = Merkez(v.kapi);
            go.AddComponent<Door>().boyut = new Vector2Int(v.kapi.w, v.kapi.h);
            go.transform.position = Merkez(v.kapi);
        }

        // Hedef kare
        if (v.hedef != null)
        {
            var go = new GameObject("Hedef");
            go.transform.SetParent(tasarim, false);
            go.transform.position = Merkez(v.hedef);
            var h = go.AddComponent<Hedef>();
            h.boyut = new Vector2Int(v.hedef.w, v.hedef.h);
            h.enBuyukCap = v.hedefEnBuyukCap;
            go.transform.position = Merkez(v.hedef);
        }

        // Işınlar ve buzlar
        if (v.isinlar != null)
            for (int i = 0; i < v.isinlar.Length; i++)
            {
                var d = v.isinlar[i];
                var go = new GameObject("Lazer " + (i + 1));
                go.transform.SetParent(tasarim, false);
                go.transform.position = Merkez(d);
                var isin = go.AddComponent<Isin>();
                bool yatay = d.w >= d.h;
                isin.uzunluk = yatay ? d.w : d.h;
                isin.kalinlik = yatay ? d.h : d.w;
                isin.yon = d.yon != Vector2Int.zero ? d.yon : (yatay ? Vector2Int.right : Vector2Int.down);
                go.transform.position = Merkez(d);
            }
        if (v.buzlar != null)
            for (int i = 0; i < v.buzlar.Length; i++)
            {
                var d = v.buzlar[i];
                var go = new GameObject("Buz " + (i + 1));
                go.transform.SetParent(tasarim, false);
                go.transform.position = Merkez(d);
                go.AddComponent<Buz>().boyut = new Vector2Int(d.w, d.h);
                go.transform.position = Merkez(d);
            }
        if (v.yiginlar != null)
            for (int i = 0; i < v.yiginlar.Length; i++)
            {
                var d = v.yiginlar[i];
                var go = new GameObject("Kar Yigini " + (i + 1));
                go.transform.SetParent(tasarim, false);
                go.transform.position = Merkez(d);
                go.AddComponent<KarYigini>().boyut = new Vector2Int(d.w, d.h);
                go.transform.position = Merkez(d);
            }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    private static Vector3 Merkez(Dik d)
    {
        return new Vector3(d.x - AlanW / 2f + d.w / 2f, AlanH / 2f - d.y - d.h / 2f, 0f);
    }

    // ---------- Yeni level ----------

    [MenuItem("BetaJam3/Yeni Level (açık sahneyi kopyala)", false, 20)]
    private static void YeniLevel()
    {
        var aktif = SceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(aktif.path))
        {
            EditorUtility.DisplayDialog("BetaJam3", "Önce açık sahneyi kaydet.", "Tamam");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        int n = LevelSahneleri().Select(p => LevelNo(p)).DefaultIfEmpty(0).Max() + 1;
        string yol = $"{SahneKlasoru}/Level{n}.unity";
        AssetDatabase.CopyAsset(aktif.path, yol);

        LevelSirasiniGuncelle();
        var sahne = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);

        var kurucu = Object.FindAnyObjectByType<LevelKurucu>();
        if (kurucu != null)
        {
            kurucu.levelAdi = "Level" + n;
            kurucu.ipucu = "";
            EditorUtility.SetDirty(kurucu);
            EditorSceneManager.SaveScene(sahne);
        }
        Debug.Log($"Level{n} oluşturuldu ve Build Settings'e eklendi.");
    }

    // ---------- Odun / kapı ekleme ----------

    [MenuItem("BetaJam3/Odun Ekle", false, 40)]
    private static void OdunEkle()
    {
        var go = new GameObject("Odun");
        go.transform.SetParent(LevelDesignBul(), false);
        go.transform.position = SahneOrtasi();
        go.AddComponent<Odun>();
        Undo.RegisterCreatedObjectUndo(go, "Odun Ekle");
        Selection.activeGameObject = go;
    }

    [MenuItem("BetaJam3/Hedef Kare Ekle", false, 42)]
    private static void HedefEkle()
    {
        var go = new GameObject("Hedef");
        go.transform.SetParent(LevelDesignBul(), false);
        go.transform.position = SahneOrtasi();
        go.AddComponent<Hedef>();
        Undo.RegisterCreatedObjectUndo(go, "Hedef Ekle");
        Selection.activeGameObject = go;
    }

    [MenuItem("BetaJam3/Lazer Ekle", false, 43)]
    private static void IsinEkle()
    {
        var go = new GameObject("Lazer");
        go.transform.SetParent(LevelDesignBul(), false);
        go.transform.position = SahneOrtasi();
        go.AddComponent<Isin>();
        Undo.RegisterCreatedObjectUndo(go, "Lazer Ekle");
        Selection.activeGameObject = go;
    }

    [MenuItem("BetaJam3/Buz Ekle", false, 44)]
    private static void BuzEkle()
    {
        var go = new GameObject("Buz");
        go.transform.SetParent(LevelDesignBul(), false);
        go.transform.position = SahneOrtasi();
        go.AddComponent<Buz>();
        Undo.RegisterCreatedObjectUndo(go, "Buz Ekle");
        Selection.activeGameObject = go;
    }

    [MenuItem("BetaJam3/Kar Yığını Ekle", false, 45)]
    private static void YiginEkle()
    {
        var go = new GameObject("Kar Yigini");
        go.transform.SetParent(LevelDesignBul(), false);
        go.transform.position = SahneOrtasi();
        go.AddComponent<KarYigini>();
        Undo.RegisterCreatedObjectUndo(go, "Kar Yığını Ekle");
        Selection.activeGameObject = go;
    }

    [MenuItem("BetaJam3/Kapı Ekle", false, 41)]
    private static void KapiEkle()
    {
        var go = new GameObject("Kapi");
        go.transform.SetParent(LevelDesignBul(), false);
        go.transform.position = SahneOrtasi();
        go.AddComponent<Door>();
        Undo.RegisterCreatedObjectUndo(go, "Kapı Ekle");
        Selection.activeGameObject = go;
    }

    // ---------- Build Settings ----------

    [MenuItem("BetaJam3/Level Sırasını Güncelle", false, 60)]
    private static void LevelSirasiniGuncelle()
    {
        var leveller = LevelSahneleri().OrderBy(LevelNo).ToList();
        var digerleri = EditorBuildSettings.scenes
            .Where(s => !leveller.Contains(s.path) && !s.path.EndsWith("/SampleScene.unity"))
            .ToList();

        var liste = new List<EditorBuildSettingsScene>();
        liste.AddRange(leveller.Select(p => new EditorBuildSettingsScene(p, true)));
        liste.AddRange(digerleri);
        EditorBuildSettings.scenes = liste.ToArray();

        MenuKurulumu.IlkSahneYap(); // giriş sayfası varsa en başta kalsın
        Debug.Log("Level sırası: " + string.Join(" → ", leveller.Select(Path.GetFileNameWithoutExtension)));
    }

    // ---------- Yardımcılar ----------

    private static IEnumerable<string> LevelSahneleri()
    {
        if (!Directory.Exists(SahneKlasoru)) return Enumerable.Empty<string>();
        return Directory.GetFiles(SahneKlasoru, "Level*.unity")
            .Select(p => p.Replace('\\', '/'))
            .Where(p => LevelNo(p) > 0);
    }

    private static int LevelNo(string yol)
    {
        var m = Regex.Match(Path.GetFileNameWithoutExtension(yol), @"^Level(\d+)$");
        return m.Success ? int.Parse(m.Groups[1].Value) : 0;
    }

    private static Transform LevelDesignBul()
    {
        foreach (var kok in SceneManager.GetActiveScene().GetRootGameObjects())
            if (kok.name == "LevelDesign") return kok.transform;
        return new GameObject("LevelDesign").transform;
    }

    private static IEnumerable<Transform> TumObjeler()
    {
        return SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(k => k.GetComponentsInChildren<Transform>(true))
            .ToList();
    }

    private static Vector3 SahneOrtasi()
    {
        var sv = SceneView.lastActiveSceneView;
        Vector3 p = sv != null ? sv.pivot : Vector3.zero;
        return new Vector3(Mathf.Round(p.x), Mathf.Round(p.y), 0f);
    }
}
