using UnityEngine;

// Arka plan resmi. Her şeyin arkasında, ekranın ortasında durur ve 160x90 piksellik ekranı kaplar.
// Resmin 160x90 piksel çizilirse birebir (piksel piksel) görünür.
// Farklı boyuttaysa "Ekrani Kapla" açıkken ekrana sığacak şekilde büyütülür/küçültülür.
[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
public class ArkaPlan : MonoBehaviour
{
    public int sahneGenislik = 160;
    public int sahneYukseklik = 90;
    public int pixelsPerUnit = 1;
    [Tooltip("Resim 160x90 değilse ekranı tam kaplayacak şekilde ölçeklensin mi?")]
    public bool ekraniKapla = true;
    [Tooltip("Ne kadar küçükse o kadar arkada çizilir")]
    public int sira = -100;

    private void Update()
    {
        var sr = GetComponent<SpriteRenderer>();
        sr.sortingOrder = sira;
        transform.position = new Vector3(0f, 0f, 10f);

        if (sr.sprite == null) return;

        if (ekraniKapla)
        {
            Vector2 resim = sr.sprite.bounds.size; // dünya birimi
            float ppu = Mathf.Max(1, pixelsPerUnit);
            Vector2 ekran = new Vector2(sahneGenislik / ppu, sahneYukseklik / ppu);
            var olcek = new Vector3(ekran.x / resim.x, ekran.y / resim.y, 1f);
            if (transform.localScale != olcek) transform.localScale = olcek;
        }
        else if (transform.localScale != Vector3.one)
        {
            transform.localScale = Vector3.one;
        }
    }
}
