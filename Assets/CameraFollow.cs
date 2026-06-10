using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform player;
    public float xOffset = 3f; // Biar posisi player agak di kiri layar

    void LateUpdate()
    {
        if (player != null)
        {
            // Kamera cuma ngikutin koordinat X player, Y dan Z-nya tetap
            transform.position = new Vector3(player.position.x + xOffset, transform.position.y, transform.position.z);
        }
    }
}