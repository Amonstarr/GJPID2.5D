using UnityEngine;

/// <summary>
/// Bullet 3D dengan Swept Collision (Raycast antar-frame) untuk akurasi tinggi.
/// Aman untuk peluru kecepatan tinggi.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class Bullet3D : MonoBehaviour
{
    [Header("Bullet Settings")]
    public float damage = 10f;
    public float maxLifetime = 5f;               // Hancur otomatis setelah sekian detik
    public float collisionGraceSeconds = 0.01f;  // Waktu toleransi sesaat setelah spawn
    public LayerMask hitLayers;                  // Layer apa saja yang bisa kena (Player + Obstacle)

    // Runtime variables
    private Rigidbody rb;
    private Vector3 previousPosition;
    private float spawnTime;
    private GameObject owner;
    private Collider[] ownerColliders;
    private Collider myCollider;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        myCollider = GetComponent<Collider>();
    }

    void Start()
    {
        spawnTime = Time.time;
        previousPosition = transform.position;

        // Safety: Hancur otomatis jika tidak kena apa-apa
        Destroy(gameObject, maxLifetime);

        // Setup Fisika agar tidak jatuh (Bullet lurus)
        rb.useGravity = false;
        
        // PENTING: Pastikan bullet trigger
        if(myCollider != null) myCollider.isTrigger = true; 
    }

    /// <summary>
    /// Panggil fungsi ini segera setelah Instantiate.
    /// </summary>
    public void Initialize(Vector3 initialDirection, GameObject ownerGameObject = null)
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        
        // Set Kecepatan
        // (Asumsi kecepatan dihandle di luar atau kamu bisa passing speed di sini)
        // Di sini saya asumsikan parameter 'initialDirection' sudah dikali speed
        // Atau kamu bisa ubah parameternya jadi velocity langsung.
        
        // Jika parameter yang masuk adalah DIRECTION (Vector normal), kalikan speed manual di EnemyAI
        // Jika yang masuk VELOCITY, langsung pasang:
        rb.velocity = initialDirection; 

        owner = ownerGameObject;

        // Ignore Collision dengan Owner (Penembak)
        if (owner != null && myCollider != null)
        {
            ownerColliders = owner.GetComponentsInChildren<Collider>();
            foreach (var oc in ownerColliders)
            {
                if (oc != null) Physics.IgnoreCollision(myCollider, oc, true);
            }
        }
    }

    void FixedUpdate()
    {
        // 1. Posisi Sekarang
        Vector3 currentPos = transform.position;

        // Debug Visual (Garis Merah di Scene)
        Debug.DrawLine(previousPosition, currentPos, Color.red, 0.05f);

        // Skip cek jika masih dalam grace period (detik-detik awal spawn)
        if (Time.time - spawnTime < collisionGraceSeconds)
        {
            previousPosition = currentPos;
            return;
        }

        // 2. SWEPT COLLISION: Cek apakah ada benda di antara posisi frame lalu dan sekarang
        Vector3 direction = currentPos - previousPosition;
        float distance = direction.magnitude;

        if (distance > 0f)
        {
            RaycastHit hit;
            // Tembak Raycast dari posisi sebelumnya ke arah posisi sekarang
            if (Physics.Raycast(previousPosition, direction.normalized, out hit, distance, hitLayers))
            {
                // Cek apakah kena Owner?
                if (!IsOwnerCollider(hit.collider))
                {
                    Debug.Log($"[Bullet] Raycast Hit: {hit.collider.name}");
                    HandleHit(hit.collider.gameObject);
                    Destroy(gameObject);
                    return; // Stop eksekusi
                }
            }
        }

        previousPosition = currentPos;
    }

    // Fallback: Jika Raycast gagal tapi Collider Trigger menyentuh sesuatu
    void OnTriggerEnter(Collider other)
    {
        if (Time.time - spawnTime < collisionGraceSeconds) return;
        
        // Cek apakah objek ini ada di Layer Mask target
        if (((1 << other.gameObject.layer) & hitLayers) == 0) return;

        if (!IsOwnerCollider(other))
        {
            Debug.Log($"[Bullet] Trigger Hit: {other.name}");
            HandleHit(other.gameObject);
            Destroy(gameObject);
        }
    }

    // --- Helper Methods ---

    private bool IsOwnerCollider(Collider c)
    {
        if (ownerColliders == null) return false;
        foreach (var oc in ownerColliders)
        {
            if (oc == c) return true;
        }
        return false;
    }

    private void HandleHit(GameObject hitObj)
    {
        // 1. Jika kena Player
        if (hitObj.CompareTag("Player"))
        {
            // --- INI LOG TAMBAHANNYA ---
            Debug.Log($"<color=red>[COMBAT] Awas! Peluru mengenai PLAYER: {hitObj.name}</color>");
            
            // Logic Damage (Tetap pertahankan yang lama)
            hitObj.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
        }
        
        // 2. Jika kena Obstacle / Tembok
        else if (hitObj.CompareTag("Obstacle") || hitObj.layer == LayerMask.NameToLayer("ObstacleLayer"))
        {
            Debug.Log($"[Bullet] Peluru menabrak tembok: {hitObj.name}");
            // Spawn efek debu/ledakan di sini jika mau
        }
    }
}