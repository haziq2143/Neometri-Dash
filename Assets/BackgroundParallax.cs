using UnityEngine;

public class BackgroundParallax : MonoBehaviour
{
    public Transform cameraTransform;
    [Range(0f, 1f)]
    public float parallaxSpeed = 0.2f; // Kita balik logikanya: 0 = nempel kamera, 1 = diem di tempat

    private float startLocationX;
    private float startCameraX;

    void Start()
    {
        if (cameraTransform == null)
        {
            cameraTransform = Camera.main.transform;
        }
        
        startLocationX = transform.position.x;
        startCameraX = cameraTransform.position.x;
    }

    // WAJIB LateUpdate biar seirama dan satu ritme sama script CameraFollow lu!
    void LateUpdate()
    {
        if (cameraTransform != null)
        {
            // Hitung seberapa jauh kamera sudah berjalan dari titik awal game
            float travelDistance = cameraTransform.position.x - startCameraX;
            
            // Trik murni Geometry Dash: geser posisi background mengikuti kamera, 
            // dikurangi efek parallaxSpeed biar gerakannya agak lambat di belakang.
            float newX = startLocationX + travelDistance * (1f - parallaxSpeed);
            
            transform.position = new Vector3(newX, transform.position.y, transform.position.z);
        }
    }
}