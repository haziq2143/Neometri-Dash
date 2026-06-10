using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem; 
using System.Collections; 

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float forwardSpeed = 5f;
    public float jumpForce = 12f;
    
    [Header("Ground Check")]
    public Transform groundCheck;
    public LayerMask groundLayer;
    public float checkRadius = 0.2f;

    [Header("Visual Rotation Object")]
    public Transform visualObject; 
    public float rotationSpeed = 360f;

    [Header("Audio System")]
    public AudioSource bgmMain;      // Seret objek BGM_Utama ke sini
    public AudioSource sfxGameOver;  // Seret objek SFX_Kalah ke sini
    public float restartDelay = 3.5f; // Jeda waktu dengerin lagu kalah (3.5 detik)

    private Rigidbody2D rb;
    private bool isGrounded;
    private float visualRotationZ = 0f;
    private bool isDead = false;     // Kunci sakral status kematian

    [Header("Level Progress")]
    public float finishX = 0f; // Koordinat X finish (0 = auto-calculate)

    [Header("Visual Effects")]
    public ParticleSystem dustParticles; // Bisa diseret prefab partikel, jika null akan dibuat otomatis
    public Color dustColor = new Color(0.48f, 0.35f, 0.2f, 0.9f); // Warna debu/tanah (bisa diatur di Inspector)

    [Header("Game Over Menu UI")]
    public Sprite retryIcon;       // Taruh icon ulangi (bulat panah putar) di sini
    public Sprite mainMenuIcon;    // Taruh icon home/menu di sini
    public string mainMenuSceneName = "MainMenu"; // Nama scene menu utama

    [Header("Aset Karakter Teman-Teman")]
    public RuntimeAnimatorController[] daftarKarakterSkins; 
    
    // TAMBAHKAN INI: Untuk nampung gambar preview datar masing-masing karakter
    public Sprite[] daftarGambarSkins; 

    private Animator playerAnimator;
    private SpriteRenderer playerSpriteRenderer; // Untuk akses gambar player
    private Animator anim; // Tetap pertahankan variabel anim agar animasi lompat/landing tidak error
    private int idDipilih = 0; // Menyimpan ID karakter terpilih

    private float startX;
    private bool isFinished = false;
    private UnityEngine.UI.Text progressTextLegacy;
    private RectTransform progressBarFill;
    private GameObject gameOverPanelInstance;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        isDead = false; // Pastikan pas hidup lagi, kunciannya terbuka
        isFinished = false; // Reset status kemenangan
        
        // Ambil komponen Animator dari player atau anak-anaknya
        playerAnimator = GetComponent<Animator>();
        if (playerAnimator == null)
        {
            playerAnimator = GetComponentInChildren<Animator>();
        }
        anim = playerAnimator; // Sinkronkan ke variabel anim agar sisa animasi tidak error/rusak

        // Ambil komponen SpriteRenderer.
        // Kita prioritaskan objek anak yang visual (visualObject) atau di dalam children, menghindari dummy di root.
        if (visualObject != null)
        {
            playerSpriteRenderer = visualObject.GetComponent<SpriteRenderer>();
        }
        if (playerSpriteRenderer == null)
        {
            Transform visualChild = transform.Find("Visual");
            if (visualChild != null)
            {
                playerSpriteRenderer = visualChild.GetComponent<SpriteRenderer>();
            }
        }
        if (playerSpriteRenderer == null)
        {
            // Cari di dalam anak-anak saja (tanpa menyentuh root)
            foreach (Transform child in transform)
            {
                playerSpriteRenderer = child.GetComponentInChildren<SpriteRenderer>(true);
                if (playerSpriteRenderer != null) break;
            }
        }
        if (playerSpriteRenderer == null)
        {
            // Fallback terakhir ke root jika tidak ada di anak-anak
            playerSpriteRenderer = GetComponent<SpriteRenderer>();
        }

        // Mengambil ID karakter yang sukses diklik dari Main Menu (default ke 0)
        idDipilih = PlayerPrefs.GetInt("SkinTerpilih", PlayerPrefs.GetInt("KarakterTerpilih", 0));
        Debug.Log("PlayerController: Mencoba memuat karakter ID = " + idDipilih);

        // 1. Jreeeng! Ganti seluruh otak animasi player sesuai ID
        if (playerAnimator != null)
        {
            if (daftarKarakterSkins != null && idDipilih < daftarKarakterSkins.Length)
            {
                if (daftarKarakterSkins[idDipilih] != null)
                {
                    playerAnimator.runtimeAnimatorController = daftarKarakterSkins[idDipilih];
                    Debug.Log("PlayerController: Sukses memuat Animator Controller index " + idDipilih + " (" + daftarKarakterSkins[idDipilih].name + ")");
                }
                else
                {
                    Debug.LogWarning("PlayerController: Animator Controller di index " + idDipilih + " bernilai NULL!");
                }
            }
            else
            {
                Debug.LogWarning("PlayerController: Gagal memuat Animator Controller! Array daftarKarakterSkins kosong atau index " + idDipilih + " tidak ditemukan (Length: " + (daftarKarakterSkins != null ? daftarKarakterSkins.Length : 0) + ")");
            }
        }
        else
        {
            Debug.LogError("PlayerController: Komponen Animator TIDAK DITEMUKAN di Player atau anak objeknya!");
        }

        // 2. Jreeeng Kedua! Ganti gambar sprite awalnya biar gak wujud kotak putih lagi
        if (playerSpriteRenderer != null)
        {
            if (daftarGambarSkins != null && idDipilih < daftarGambarSkins.Length)
            {
                if (daftarGambarSkins[idDipilih] != null)
                {
                    playerSpriteRenderer.sprite = daftarGambarSkins[idDipilih];
                    Debug.Log("PlayerController: Sukses memuat Sprite awal index " + idDipilih + " (" + daftarGambarSkins[idDipilih].name + ")");
                }
                else
                {
                    Debug.LogWarning("PlayerController: Sprite di index " + idDipilih + " bernilai NULL!");
                }
            }
            else
            {
                Debug.LogWarning("PlayerController: Gagal memuat Sprite awal! Array daftarGambarSkins kosong atau index " + idDipilih + " tidak ditemukan (Length: " + (daftarGambarSkins != null ? daftarGambarSkins.Length : 0) + ")");
            }
        }
        else
        {
            Debug.LogError("PlayerController: Komponen SpriteRenderer TIDAK DITEMUKAN di Player!");
        }

        // Jalankan diagnosa per 1 detik untuk memantau perubahan sprite
        StartCoroutine(DiagnoseSpriteRenderer());

        // Buat UI Progress otomatis
        CreateProgressUI();

        // Hitung batas X garis finish secara otomatis
        startX = transform.position.x;
        if (finishX <= startX)
        {
            float maxPositionX = startX + 50f; // Default fallback

            // Cari dari Tilemap terluas
            var tilemaps = FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsSortMode.None);
            foreach (var tm in tilemaps)
            {
                BoundsInt bounds = tm.cellBounds;
                Vector3 maxCellWorld = tm.CellToWorld(bounds.max);
                if (maxCellWorld.x > maxPositionX)
                {
                    maxPositionX = maxCellWorld.x;
                }
            }

            // Cari dari SpriteRenderer lain (Lantai/Rintangan)
            var renderers = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
            foreach (var sr in renderers)
            {
                if (sr.gameObject.CompareTag("Obstacle") || sr.gameObject.name.Contains("Lantai"))
                {
                    float rightBound = sr.bounds.max.x;
                    if (rightBound > maxPositionX)
                    {
                        maxPositionX = rightBound;
                    }
                }
            }

            finishX = maxPositionX;
        }

        // Jika sfxGameOver null atau menunjuk ke objek yang sudah tidak aktif/hancur, ambil dari static instance yang selamat
        if (KeepAudioAlive.InstanceAudioSource != null)
        {
            sfxGameOver = KeepAudioAlive.InstanceAudioSource;
        }

        // Buat sistem partikel debu otomatis
        CreateDustParticleSystem();

        // Pastikan musik utama langsung main pas game mulai/restart
        if (bgmMain != null && !bgmMain.isPlaying)
        {
            bgmMain.Play();
        }
    }

    void Update()
    {
        // Jika karakter sudah mati/kalah, kita hentikan semua perintah di bawah ini (karakter tidak bisa bergerak/lompat)
        if (isDead) return; 

        // 1. Rekam dulu status "apakah frame sebelumnya karakter menapak di tanah?" sebelum kita perbarui datanya.
        // Ini ibarat mengambil foto kondisi sesaat yang lalu.
        bool wasGroundedLastFrame = isGrounded;

        // Gerakkan karakter maju secara konstan (ke kanan) sesuai kecepatan yang ditentukan
        rb.linearVelocity = new Vector2(forwardSpeed, rb.linearVelocity.y);

        // Periksa kondisi sekarang: Gambar lingkaran kecil di kaki karakter untuk mendeteksi apakah menyentuh lantai.
        // Jika bersentuhan dengan lantai, status isGrounded bernilai TRUE (ya, di tanah). Jika melayang, bernilai FALSE (di udara).
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, checkRadius, groundLayer);

        // --- DETEKSI KONDISI BARU MENDARAT ---
        // Logikanya: Jika SEKARANG menyentuh tanah DAN KEMARIN (frame lalu) melayang di udara,
        // itu tandanya karakter baru saja mendarat di lantai!
        if (isGrounded && !wasGroundedLastFrame)
        {
            if (anim != null)
            {
                // Matikan/batalkan sisa-sisa perintah lompat (agar tidak mengganggu animasi mendarat)
                anim.ResetTrigger("isJumping");
                // Panggil animasi landing/mendarat (seperti jeli yang gepeng saat menyentuh tanah)
                anim.SetTrigger("isLanding");
            }
        }

        // --- PENGENDALI ANIMASI JALAN (WALK) ---
        // Hanya jalankan jika menapak tanah DAN tidak sedang bergerak naik (tidak sedang meloncat)
        if (isGrounded && rb.linearVelocity.y <= 0.1f && anim != null)
        {
            var stateInfo = anim.GetCurrentAnimatorStateInfo(0);
            if (!stateInfo.IsName("Player_Walk") && !stateInfo.IsName("Player_Jump") && !stateInfo.IsName("Player_Land"))
            {
                anim.Play("Player_Walk");
            }
        }

        // Deteksi apakah tombol spasi di keyboard sedang ditekan
        bool jumpHeld = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
        // Deteksi apakah klik mouse/layar sentuh sedang ditekan
        bool mouseHeld = Pointer.current != null && Pointer.current.press.isPressed;

        // --- DETEKSI PERINTAH LOMPAT ---
        // Jika tombol lompat ditekan DAN karakter sedang berdiri kokoh di atas tanah/lantai
        if ((jumpHeld || mouseHeld) && isGrounded)
        {
            // Berikan gaya dorong vertikal ke atas agar karakter melompat ke udara
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);

            if (anim != null) 
            {
                // Bersihkan draf/perintah mendarat sebelumnya agar tidak rebutan/bertabrakan
                anim.ResetTrigger("isLanding"); 
                // Jalankan animasi lompat melar seperti jeli ditarik!
                anim.SetTrigger("isJumping");   
            }
        }

        transform.rotation = Quaternion.identity; 

        if (visualObject != null)
        {
            if (!isGrounded)
            {
                visualRotationZ -= rotationSpeed * Time.deltaTime;
                visualObject.localRotation = Quaternion.Euler(0f, 0f, visualRotationZ);
            }
            else
            {
                visualRotationZ = Mathf.Round(visualRotationZ / 90f) * 90f;
                visualObject.localRotation = Quaternion.Euler(0f, 0f, visualRotationZ);
            }
        }

        // Hitung persentase progres level
        if (finishX > startX)
        {
            float progress = Mathf.Clamp01((transform.position.x - startX) / (finishX - startX));
            int percentage = Mathf.FloorToInt(progress * 100f);

            if (progressTextLegacy != null)
            {
                progressTextLegacy.text = percentage + "%";
            }

            // Update lebar progress bar fill secara real-time (maksimal 400px)
            if (progressBarFill != null)
            {
                progressBarFill.sizeDelta = new Vector2(progress * 400f, 0f);
            }

            // Jika sampai ke ujung / 100%
            if (progress >= 1.0f)
            {
                TriggerWin();
            }
        }

        // Kelola jalannya partikel debu tanah
        if (dustParticles != null)
        {
            if (isGrounded && !isDead)
            {
                if (!dustParticles.isPlaying)
                {
                    dustParticles.Play();
                }
            }
            else
            {
                if (dustParticles.isPlaying)
                {
                    dustParticles.Stop();
                }
            }
        }
    }

    void LateUpdate()
    {
        // Paksa pasang sprite terpilih di LateUpdate secara selektif agar animasi frame-by-frame tetap jalan 
        // dan tidak ter-reset ke kotak putih (Square) oleh Write Default Values Animator.
        if (playerSpriteRenderer != null && daftarGambarSkins != null && idDipilih < daftarGambarSkins.Length)
        {
            Sprite currentSprite = playerSpriteRenderer.sprite;
            if (currentSprite != null)
            {
                string spriteName = currentSprite.name;
                
                // 1. Jika sprite di-reset oleh Animator ke "Square" (kotak putih default editor)
                if (spriteName == "Square")
                {
                    if (daftarGambarSkins[idDipilih] != null)
                    {
                        playerSpriteRenderer.sprite = daftarGambarSkins[idDipilih];
                    }
                }
                // 2. Jika kita memilih KingCube (idDipilih != 0) tapi Animator memutar clip default (Sprite-0001)
                else if (idDipilih != 0 && spriteName.StartsWith("Sprite-0001"))
                {
                    if (daftarGambarSkins[idDipilih] != null)
                    {
                        playerSpriteRenderer.sprite = daftarGambarSkins[idDipilih];
                    }
                }
                // 3. Jika kita memilih Default (idDipilih == 0) tapi Animator memutar clip KingCube (kingcube1)
                else if (idDipilih == 0 && spriteName.StartsWith("kingcube1"))
                {
                    if (daftarGambarSkins[idDipilih] != null)
                    {
                        playerSpriteRenderer.sprite = daftarGambarSkins[idDipilih];
                    }
                }
            }
        }
    }

    void FixedUpdate()
    {
        if (isDead) return; // JIKA SUDAH MATI, SENSOR LASER DIKUNCI!

        float laserLength = 0.55f;
        RaycastHit2D hitAhead = Physics2D.Raycast(transform.position, Vector2.right, laserLength, groundLayer);
        Debug.DrawRay(transform.position, Vector2.right * laserLength, Color.cyan);

        if (hitAhead.collider != null)
        {
            TriggerGameOver();
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead) return; // JIKA SUDAH MATI, TABRAKAN BERIKUTNYA DICUEKIN!

        if (collision.gameObject.CompareTag("Obstacle"))
        {
            TriggerGameOver();
        }
    }

    private void TriggerGameOver()
    {
        // Gembok Utama: Kalau variabel isDead sudah true, STOP jangan jalankan kode di bawah lagi!
        if (isDead) return; 

        isDead = true; // Kunci pintunya sekarang!
        
        // Hentikan fisik player biar gak maju-maju lagi nabrak duri lain
        rb.linearVelocity = Vector2.zero; 
        rb.bodyType = RigidbodyType2D.Static; 

        // 1. Matikan musik utama seketika pas mati
        if (bgmMain != null && bgmMain.isPlaying)
        {
            bgmMain.Stop();
        }

        // 2. Putar suara kalah (Sekarang aman gak bakal ke-restart tiap frame!)
        if (sfxGameOver != null)
        {
            sfxGameOver.Play();
        }

        // 3. Tampilkan Menu Game Over (Tidak lagi restart otomatis)
        ShowGameOverMenu();
    }

    IEnumerator RestartWithDelay()
    {
        yield return new WaitForSeconds(restartDelay);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void TriggerWin()
    {
        if (isFinished) return;
        isFinished = true;
        isDead = true; // Kunci gerakan & input

        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Static;

        // Matikan BGM Utama
        if (bgmMain != null && bgmMain.isPlaying)
        {
            bgmMain.Stop();
        }

        if (progressTextLegacy != null)
        {
            progressTextLegacy.text = "100%";
            progressTextLegacy.color = Color.green; // Warna hijau kemenangan
            progressTextLegacy.fontSize = 32; // Perbesar teks sedikit
        }

        // Warnai progress bar menjadi hijau kemenangan penuh
        if (progressBarFill != null)
        {
            progressBarFill.sizeDelta = new Vector2(400f, 0f);
            var fillImage = progressBarFill.GetComponent<UnityEngine.UI.Image>();
            if (fillImage != null)
            {
                fillImage.color = Color.green;
            }
        }

        // Buat UI "LEVEL COMPLETED!" di tengah layar
        CreateWinUI();

        // Restart level setelah jeda kemenangan
        StartCoroutine(RestartWithDelay());
    }

    private void CreateProgressUI()
    {
        if (progressTextLegacy != null) return;

        // Cari atau buat Canvas
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasGO = new GameObject("ProgressCanvas");
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        }

        // --- 1. Teks Persentase ---
        GameObject textGO = new GameObject("ProgressText");
        textGO.transform.SetParent(canvas.transform, false);

        progressTextLegacy = textGO.AddComponent<UnityEngine.UI.Text>();
        progressTextLegacy.text = "0%";
        progressTextLegacy.fontSize = 28; // Diperkecil sedikit agar proporsional dengan bar
        progressTextLegacy.alignment = TextAnchor.UpperCenter;
        progressTextLegacy.color = Color.white;

        // Ambil Font runtime bawaan Unity agar tidak perlu setup manual
        progressTextLegacy.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (progressTextLegacy.font == null)
        {
            progressTextLegacy.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        progressTextLegacy.fontStyle = FontStyle.Bold;

        // Beri bayangan/outline hitam agar kontras di semua kondisi background
        var outline = textGO.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        // Atur posisi anchor di atas-tengah layar
        RectTransform textRect = progressTextLegacy.rectTransform;
        textRect.anchorMin = new Vector2(0.5f, 1f);
        textRect.anchorMax = new Vector2(0.5f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.anchoredPosition = new Vector2(0f, -20f);
        textRect.sizeDelta = new Vector2(300f, 60f);

        // --- 2. Background Progress Bar ---
        GameObject bgBarGO = new GameObject("ProgressBarBackground");
        bgBarGO.transform.SetParent(canvas.transform, false);

        var bgImage = bgBarGO.AddComponent<UnityEngine.UI.Image>();
        bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.6f); // Semi transparan gelap

        RectTransform bgRect = bgBarGO.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0.5f, 1f);
        bgRect.anchorMax = new Vector2(0.5f, 1f);
        bgRect.pivot = new Vector2(0.5f, 1f);
        bgRect.anchoredPosition = new Vector2(0f, -65f); // Posisi bar di bawah teks
        bgRect.sizeDelta = new Vector2(400f, 12f); // Lebar bar 400px, tinggi 12px

        // Beri outline hitam pada background bar
        var bgOutline = bgBarGO.AddComponent<UnityEngine.UI.Outline>();
        bgOutline.effectColor = Color.black;
        bgOutline.effectDistance = new Vector2(1.5f, -1.5f);

        // --- 3. Fill Progress Bar (Bar Pengisi) ---
        GameObject fillBarGO = new GameObject("ProgressBarFill");
        fillBarGO.transform.SetParent(bgBarGO.transform, false);

        var fillImage = fillBarGO.AddComponent<UnityEngine.UI.Image>();
        fillImage.color = new Color(0f, 1f, 0.8f, 1f); // Warna toska / cyan premium

        progressBarFill = fillBarGO.GetComponent<RectTransform>();
        progressBarFill.anchorMin = new Vector2(0f, 0f); // Menempel di kiri-bawah parent
        progressBarFill.anchorMax = new Vector2(0f, 1f); // Menempel sampai kiri-atas parent
        progressBarFill.pivot = new Vector2(0f, 0.5f); // Pivot di kiri tengah
        progressBarFill.anchoredPosition = Vector2.zero;
        progressBarFill.sizeDelta = new Vector2(0f, 0f); // Lebar awal 0
    }

    private void CreateWinUI()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas != null)
        {
            GameObject winTextGO = new GameObject("WinText");
            winTextGO.transform.SetParent(canvas.transform, false);

            var winText = winTextGO.AddComponent<UnityEngine.UI.Text>();
            winText.text = "LEVEL COMPLETED!";
            winText.fontSize = 64;
            winText.alignment = TextAnchor.MiddleCenter;
            winText.color = new Color(1f, 0.84f, 0f); // Warna Emas Premium
            winText.font = progressTextLegacy.font;
            winText.fontStyle = FontStyle.Bold;

            var outline = winTextGO.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(3f, -3f);

            RectTransform rect = winText.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(700f, 150f);
        }
    }

    private void CreateDustParticleSystem()
    {
        if (dustParticles != null) return;

        // Buat GameObject baru untuk partikel debu
        GameObject particleGO = new GameObject("PlayerDustParticles");
        particleGO.transform.SetParent(transform, false);
        
        // Taruh di bagian belakang bawah player (kotak berukuran 1x1)
        particleGO.transform.localPosition = new Vector3(-0.5f, -0.5f, 0f);

        dustParticles = particleGO.AddComponent<ParticleSystem>();

        // --- Atur Material Renderer agar TIDAK PINK ---
        var psRenderer = dustParticles.GetComponent<ParticleSystemRenderer>();
        if (psRenderer != null)
        {
            // Coba ambil material default bawaan Unity
            Material mat = Resources.GetBuiltinResource<Material>("Default-Particle.mat");
            if (mat == null)
            {
                // Fallback: Buat material baru dengan shader Sprite/UI default yang pasti ada di game 2D/URP
                Shader spriteShader = Shader.Find("Sprites/Default");
                if (spriteShader == null)
                {
                    spriteShader = Shader.Find("UI/Default");
                }
                
                if (spriteShader != null)
                {
                    mat = new Material(spriteShader);
                }
            }
            psRenderer.sharedMaterial = mat;
        }

        // Set Main Module
        var main = dustParticles.main;
        main.duration = 1f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f); // Kecepatan lempar lebih bertenaga
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f); // Ukuran serpihan tanah bervariasi
        main.startColor = dustColor; // Menggunakan warna yang diset di Inspector
        main.gravityModifier = 0.8f; // Tarik gravitasi ke bawah (agar partikel melengkung jatuh ke tanah)
        main.simulationSpace = ParticleSystemSimulationSpace.World; // partikel tertinggal di world space

        // Set Emission Module
        var emission = dustParticles.emission;
        emission.enabled = true;
        emission.rateOverTime = 22f; // Jumlah semburan debu lebih padat

        // Set Shape Module
        var shape = dustParticles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 25f; // Kerucut sedikit melebar agar menyebar ke atas & bawah
        shape.radius = 0.05f;
        shape.rotation = new Vector3(0f, -90f, 0f); // Tembak ke arah kiri (belakang player)

        // Set Limit Velocity Over Lifetime (agar partikel melambat saat di udara)
        var limit = dustParticles.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.drag = 1f;

        // Set Color Over Lifetime (memudar perlahan dari warna pilihan ke transparan)
        var colorOverLifetime = dustParticles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] { new GradientColorKey(dustColor, 0.0f), new GradientColorKey(dustColor, 1.0f) },
            new GradientAlphaKey[] { new GradientAlphaKey(dustColor.a, 0.0f), new GradientAlphaKey(0.0f, 1.0f) }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        // Set Rotation Over Lifetime (agar serpihan tanah berputar acak)
        var rot = dustParticles.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-360f, 360f); // Berputar liar

        // Hentikan agar tidak otomatis langsung play
        dustParticles.Stop();
    }

    private void ShowGameOverMenu()
    {
        // Pastikan cursor terlihat dan tidak terkunci agar bisa mengklik tombol
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Cari atau buat EventSystem agar tombol UI bisa mendeteksi klik
        var eventSystem = FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemGO = new GameObject("EventSystem");
            eventSystemGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystemGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        if (gameOverPanelInstance != null)
        {
            gameOverPanelInstance.SetActive(true);
            return;
        }

        // Cari atau buat Canvas
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasGO = new GameObject("ProgressCanvas");
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
        }

        // Pastikan Canvas memiliki GraphicRaycaster agar interaksi klik terdeteksi
        if (canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
        {
            canvas.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        }

        // 1. Buat Panel Background (Gelap transparan)
        gameOverPanelInstance = new GameObject("GameOverPanel");
        gameOverPanelInstance.transform.SetParent(canvas.transform, false);

        var panelImage = gameOverPanelInstance.AddComponent<UnityEngine.UI.Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.75f); // Gelap 75% premium

        RectTransform panelRect = gameOverPanelInstance.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.sizeDelta = Vector2.zero;

        // 2. Teks "GAME OVER"
        GameObject titleGO = new GameObject("GameOverTitle");
        titleGO.transform.SetParent(gameOverPanelInstance.transform, false);

        var titleText = titleGO.AddComponent<UnityEngine.UI.Text>();
        titleText.text = "GAME OVER";
        titleText.fontSize = 72;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = new Color(1f, 0.2f, 0.2f); // Merah neon menyala
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (titleText.font == null) titleText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        titleText.fontStyle = FontStyle.Bold;

        var titleOutline = titleGO.AddComponent<UnityEngine.UI.Outline>();
        titleOutline.effectColor = Color.black;
        titleOutline.effectDistance = new Vector2(3f, -3f);

        RectTransform titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0.5f, 0.65f);
        titleRect.anchorMax = new Vector2(0.5f, 0.65f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.anchoredPosition = Vector2.zero;
        titleRect.sizeDelta = new Vector2(600f, 150f);

        // 3. Tombol Ulangi (Retry Button)
        GameObject retryButtonGO = new GameObject("RetryButton");
        retryButtonGO.transform.SetParent(gameOverPanelInstance.transform, false);

        var retryImage = retryButtonGO.AddComponent<UnityEngine.UI.Image>();
        // Jika tidak ada icon dari user, buat tombol bulat abu-abu
        retryImage.color = retryIcon == null ? new Color(0.3f, 0.3f, 0.3f, 0.9f) : Color.white;
        if (retryIcon != null)
        {
            retryImage.sprite = retryIcon;
        }

        var retryButton = retryButtonGO.AddComponent<UnityEngine.UI.Button>();
        retryButton.onClick.AddListener(RestartGame);

        // Animasi hover tombol sederhana (Color block transition)
        retryButton.targetGraphic = retryImage;
        var retryColors = retryButton.colors;
        retryColors.normalColor = Color.white;
        retryColors.highlightedColor = new Color(0.85f, 0.85f, 0.85f);
        retryColors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        retryButton.colors = retryColors;

        RectTransform retryRect = retryButtonGO.GetComponent<RectTransform>();
        retryRect.anchorMin = new Vector2(0.5f, 0.4f);
        retryRect.anchorMax = new Vector2(0.5f, 0.4f);
        retryRect.pivot = new Vector2(0.5f, 0.5f);
        retryRect.anchoredPosition = new Vector2(-100f, 0f); // Geser ke kiri
        retryRect.sizeDelta = new Vector2(100f, 100f);

        // Teks fallback jika icon kosong
        if (retryIcon == null)
        {
            GameObject retryTextGO = new GameObject("Text");
            retryTextGO.transform.SetParent(retryButtonGO.transform, false);
            var btnText = retryTextGO.AddComponent<UnityEngine.UI.Text>();
            btnText.text = "Retry";
            btnText.fontSize = 24;
            btnText.alignment = TextAnchor.MiddleCenter;
            btnText.color = Color.white;
            btnText.font = titleText.font;
            btnText.fontStyle = FontStyle.Bold;
            
            var textOutline = retryTextGO.AddComponent<UnityEngine.UI.Outline>();
            textOutline.effectColor = Color.black;
            textOutline.effectDistance = new Vector2(1.5f, -1.5f);

            RectTransform txtRect = btnText.rectTransform;
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.sizeDelta = Vector2.zero;
        }

        // 4. Tombol Menu Utama (Main Menu Button)
        GameObject menuButtonGO = new GameObject("MainMenuButton");
        menuButtonGO.transform.SetParent(gameOverPanelInstance.transform, false);

        var menuImage = menuButtonGO.AddComponent<UnityEngine.UI.Image>();
        menuImage.color = mainMenuIcon == null ? new Color(0.3f, 0.3f, 0.3f, 0.9f) : Color.white;
        if (mainMenuIcon != null)
        {
            menuImage.sprite = mainMenuIcon;
        }

        var menuButton = menuButtonGO.AddComponent<UnityEngine.UI.Button>();
        menuButton.onClick.AddListener(GoToMainMenu);

        menuButton.targetGraphic = menuImage;
        var menuColors = menuButton.colors;
        menuColors.normalColor = Color.white;
        menuColors.highlightedColor = new Color(0.85f, 0.85f, 0.85f);
        menuColors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        menuButton.colors = menuColors;

        RectTransform menuRect = menuButtonGO.GetComponent<RectTransform>();
        menuRect.anchorMin = new Vector2(0.5f, 0.4f);
        menuRect.anchorMax = new Vector2(0.5f, 0.4f);
        menuRect.pivot = new Vector2(0.5f, 0.5f);
        menuRect.anchoredPosition = new Vector2(100f, 0f); // Geser ke kanan
        menuRect.sizeDelta = new Vector2(100f, 100f);

        // Teks fallback jika icon kosong
        if (mainMenuIcon == null)
        {
            GameObject menuTextGO = new GameObject("Text");
            menuTextGO.transform.SetParent(menuButtonGO.transform, false);
            var btnText = menuTextGO.AddComponent<UnityEngine.UI.Text>();
            btnText.text = "Menu";
            btnText.fontSize = 24;
            btnText.alignment = TextAnchor.MiddleCenter;
            btnText.color = Color.white;
            btnText.font = titleText.font;
            btnText.fontStyle = FontStyle.Bold;

            var textOutline = menuTextGO.AddComponent<UnityEngine.UI.Outline>();
            textOutline.effectColor = Color.black;
            textOutline.effectDistance = new Vector2(1.5f, -1.5f);

            RectTransform txtRect = btnText.rectTransform;
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.sizeDelta = Vector2.zero;
        }
    }

    private void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void GoToMainMenu()
    {
        if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
        else
        {
            Debug.LogWarning("Scene Menu Utama '" + mainMenuSceneName + "' belum didaftarkan di Build Settings! Kembali ke restart scene...");
            RestartGame();
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, checkRadius);
        }
    }

    private string GetGameObjectPath(GameObject obj)
    {
        string path = obj.name;
        GameObject current = obj;
        while (current.transform.parent != null)
        {
            current = current.transform.parent.gameObject;
            path = current.name + "/" + path;
        }
        return path;
    }

    private IEnumerator DiagnoseSpriteRenderer()
    {
        yield return new WaitForSeconds(1.0f);
        if (playerSpriteRenderer != null)
        {
            Debug.Log("DIAGNOSTIC: Nama Sprite saat ini pada playerSpriteRenderer = " + (playerSpriteRenderer.sprite != null ? playerSpriteRenderer.sprite.name : "null"));
            
            // Periksa juga apakah ada SpriteRenderer lain di hierarki player yang mungkin menimpa tampilan
            SpriteRenderer[] allRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            if (allRenderers.Length > 1)
            {
                Debug.LogWarning("DIAGNOSTIC WARNING: Menemukan " + allRenderers.Length + " SpriteRenderer di objek Player! Ada kemungkinan SpriteRenderer lain yang aktif menghalangi tampilan.");
                foreach (var sr in allRenderers)
                {
                    Debug.Log(" - GameObject: " + GetGameObjectPath(sr.gameObject) + " | Sprite: " + (sr.sprite != null ? sr.sprite.name : "null") + " | Active: " + sr.gameObject.activeInHierarchy + " | Enabled: " + sr.enabled);
                }
            }
        }
        else
        {
            Debug.LogError("DIAGNOSTIC ERROR: playerSpriteRenderer bernilai null!");
        }

        if (playerAnimator != null)
        {
            Debug.Log("DIAGNOSTIC: Animator Controller saat ini = " + (playerAnimator.runtimeAnimatorController != null ? playerAnimator.runtimeAnimatorController.name : "null"));
        }
        else
        {
            Debug.LogError("DIAGNOSTIC ERROR: playerAnimator bernilai null!");
        }
    }
}