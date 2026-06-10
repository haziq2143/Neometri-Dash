using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    [Header("Panel UI System")]
    public GameObject mainMenuPanel;       
    public GameObject levelSelectPanel;    
    public GameObject charSelectPanel;     

    void Start()
    {
        // Seting awal pas game baru dibuka
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (charSelectPanel != null) charSelectPanel.SetActive(false);
    }

    // --- FUNGSI UTAMA: KLIK LANGSUNG PILIH SKIN ---
    // Fungsi ini bakal dipanggil sama masing-masing kotak karakter lu
    public void PilihSkinLangsung(int idKarakter)
    {
        PlayerPrefs.SetInt("SkinTerpilih", idKarakter);
        PlayerPrefs.SetInt("KarakterTerpilih", idKarakter); // Simpan ke KarakterTerpilih agar dibaca PlayerController
        PlayerPrefs.Save();
        Debug.Log("Karakter Berhasil Dipilih! ID: " + idKarakter);
        
        // Setelah diklik, langsung tutup panel karakter biar balik ke menu utama
        CloseCharacterSelect();
    }

    // Tetap pertahankan fungsi PilihKarakter lama agar tombol lama (jika ada) tidak error
    public void PilihKarakter(int characterID)
    {
        PilihSkinLangsung(characterID);
    }

    // --- FUNGSI BUKA TUTUP PANEL ---
    public void OpenCharacterSelect() { mainMenuPanel.SetActive(false); charSelectPanel.SetActive(true); }
    public void CloseCharacterSelect() { charSelectPanel.SetActive(false); mainMenuPanel.SetActive(true); }
    public void OpenLevelSelect() { mainMenuPanel.SetActive(false); levelSelectPanel.SetActive(true); }
    public void CloseLevelSelect() { levelSelectPanel.SetActive(false); mainMenuPanel.SetActive(true); }

    // --- FUNGSI LOAD LEVEL ---
    public void LoadLevel1() { SceneManager.LoadScene("Level1"); }
    public void LoadLevel2() { SceneManager.LoadScene("Level2"); }
    public void QuitGame() { Application.Quit(); }
}