using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController3D : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 6f;
    
    [Header("References")]
    public Transform visualTransform; // Drag object 'Visual' ke sini
    public Animator animator;         // (Opsional) Jika punya animasi

    private Rigidbody rb;
    private Vector3 moveInput;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        // 1. Ambil Input (WASD / Panah)
        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");

        // Normalisasi agar jalan diagonal tidak lebih cepat
        moveInput = new Vector3(x, 0f, z).normalized;

        // 2. Flip Sprite (Visual)
        // Kita membalik scale X dari object Child 'Visual'
        if (visualTransform != null && x != 0)
        {
            // Jika x > 0 (kanan), scale X = -1 (atau 1 tergantung asetmu)
            // Jika x < 0 (kiri), scale X = 1
            float direction = (x > 0) ? -1f : 1f; 
            visualTransform.localScale = new Vector3(direction, 1f, 1f);
        }

        // 3. Update Animasi Speed
        if (animator != null)
        {
            animator.SetFloat("Speed", moveInput.magnitude);
        }
    }

    void FixedUpdate()
    {
        // 4. Gerakkan Rigidbody
        // Kita pertahankan velocity Y (gravitasi) yang sudah ada
        Vector3 velocity = moveInput * moveSpeed;
        velocity.y = rb.velocity.y; 
        
        rb.velocity = velocity;
    }
}