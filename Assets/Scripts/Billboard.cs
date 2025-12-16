using UnityEngine;

public class Billboard : MonoBehaviour
{
    private Camera mainCam;

    void Start()
    {
        mainCam = Camera.main;
    }

    void LateUpdate()
    {
        // Memaksa rotasi visual sama persis dengan rotasi kamera
        transform.rotation = mainCam.transform.rotation;
    }
}