using UnityEngine;

public class KeepAudioAlive : MonoBehaviour
{
    private static KeepAudioAlive instance;
    private AudioSource audioSource;

    // Properti static untuk mengambil AudioSource yang aktif
    public static AudioSource InstanceAudioSource
    {
        get { return instance != null ? instance.audioSource : null; }
    }

    void Awake()
    {
        // Jika sudah ada instance lain yang hidup (dari scene sebelumnya)
        if (instance != null && instance != this)
        {
            // Nonaktifkan objek ini segera agar tidak terpilih oleh pencarian/sistem Unity
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        instance = this;
        audioSource = GetComponent<AudioSource>();

        // Lepaskan dari parent (Main Camera) agar DontDestroyOnLoad bisa bekerja
        transform.SetParent(null);

        // Pertahankan objek ini agar tidak hancur saat ganti/restart scene
        DontDestroyOnLoad(gameObject);
    }
}
