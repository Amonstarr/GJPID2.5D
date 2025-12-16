using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class NPCFollower : MonoBehaviour
{
    // --- STATIC LIST: Untuk mengatur antrian (Snake Mechanic) ---
    public static readonly List<NPCFollower> All = new List<NPCFollower>();

    [Header("Spacing Settings")]
    public float initialDistance = 1.5f; // Jarak NPC pertama dari Player
    public float spacing = 1.2f;         // Jarak antar NPC berikutnya

    [Header("Movement Smoothness")]
    public float smoothTime = 0.15f;     // Semakin besar = semakin lambat/halus
    public float maxSpeed = 10f;
    public float arriveDistance = 0.1f;  // Jarak toleransi berhenti

    [Header("Visuals (2.5D)")]
    public SpriteRenderer spriteRenderer; 
    public Animator animator;
    public string animSpeedParam = "Speed";
    public bool originalFacesLeft = true; // Centang jika gambar aslimu menghadap Kiri

    [Header("State")]
    public bool isFollowing = false; // Aktifkan ini via Inspector atau Script Interaksi

    // --- Internal Variables ---
    private Rigidbody rb;
    private PlayerPathRecorder recorder; // Referensi ke script recorder kamu
    private Vector3 velocityRef = Vector3.zero; // Variabel helper untuk SmoothDamp
    private int spawnIndex = -1; // Urutan antrian NPC ini
    private static int counter = 0; // Penghitung global

    // --- Global Toggle Helper ---
    private static bool globalFollow = false;
    public static void ToggleGlobalFollow(bool state)
    {
        globalFollow = state;
        foreach (var npc in All) if(npc != null) npc.isFollowing = state;
    }

    public static bool IsGlobalFollowing() => globalFollow;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        
        // Setup Fisika 3D agar stabil
        rb.useGravity = true; 
        rb.constraints = RigidbodyConstraints.FreezeRotation; // Wajib: agar tidak terguling

        // Auto-get visual components
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void OnEnable()
    {
        // Daftarkan diri ke antrian saat aktif
        if (!All.Contains(this)) All.Add(this);
        if (spawnIndex < 0) spawnIndex = counter++;
    }

    void OnDisable()
    {
        All.Remove(this);
        if (All.Count == 0) counter = 0;
    }

    void Start()
    {
        // Cari Player dan script Recordernya
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            recorder = player.GetComponent<PlayerPathRecorder>();
            
            // Opsi: Ignore Collision dengan Player agar tidak saling dorong
            Collider playerCol = player.GetComponent<Collider>();
            Collider myCol = GetComponent<Collider>();
            if (playerCol != null && myCol != null)
                Physics.IgnoreCollision(myCol, playerCol);
        }
        else
        {
            Debug.LogWarning("Player tidak ditemukan! Pastikan Player punya Tag 'Player'.");
        }
    }

    void FixedUpdate()
    {
        // Cek syarat jalan: Harus mode follow, ada recorder, dan global follow aktif (opsional)
        // (Kamu bisa hapus '!globalFollow' jika ingin kontrol per-individu)
        if (!isFollowing || recorder == null) 
        {
            StopAnimation();
            return;
        }

        MoveAlongPath();
    }

    void MoveAlongPath()
    {
        // 1. HITUNG JARAK TARGET
        // Rumus: Jarak Awal + (Urutan Antrian * Jarak Spasi)
        float targetDistanceBack = initialDistance + (spawnIndex * spacing);

        // Jangan minta jarak yang lebih panjang dari rekam jejak yang ada
        float totalRecorded = recorder.GetTotalRecordedDistance();
        if (targetDistanceBack > totalRecorded) 
            targetDistanceBack = totalRecorded;

        // 2. MINTA POSISI DARI PLAYER PATH RECORDER
        // Kita panggil fungsi dari script yang kamu kirim
        if (recorder.TryGetPositionAtDistanceBack(targetDistanceBack, out Vector3 targetPos))
        {
            // 3. SEPARATION LOGIC (Agar NPC tidak menumpuk satu sama lain)
            Vector3 separation = Vector3.zero;
            float separationRadius = spacing * 0.7f; // Area tolak-menolak

            foreach (var other in All)
            {
                if (other == null || other == this) continue;

                Vector3 diff = transform.position - other.transform.position;
                
                // PENTING: Abaikan sumbu Y (tinggi) saat separasi
                // Agar NPC tidak terdorong melayang ke udara atau tembus lantai
                diff.y = 0; 

                float sqrMag = diff.sqrMagnitude;
                if (sqrMag > 0 && sqrMag < separationRadius * separationRadius)
                {
                    // Semakin dekat, semakin kuat tolakannya
                    separation += diff.normalized * (separationRadius - Mathf.Sqrt(sqrMag));
                }
            }

            // Gabungkan posisi target dari recorder + gaya tolak menolak
            Vector3 finalDestination = targetPos + separation;

            // 4. EKSEKUSI PERGERAKAN
            PerformMovement(finalDestination);
        }
        else
        {
            StopAnimation();
        }
    }

    void PerformMovement(Vector3 target)
    {
        Vector3 currentPos = transform.position;

        // Cek jarak berhenti (abaikan Y agar tidak jitter di tanjakan)
        float distFlat = Vector3.Distance(new Vector3(currentPos.x, 0, currentPos.z), new Vector3(target.x, 0, target.z));

        if (distFlat <= arriveDistance)
        {
            StopAnimation();
            return; 
        }

        // SmoothDamp: Bergerak halus menuju target
        // Kita gunakan SmoothDamp pada Vector3 agar posisi X,Y,Z terupdate halus
        // Ini akan mengcover Y (lompat/jatuh) mengikuti jejak player juga
        Vector3 newPos = Vector3.SmoothDamp(currentPos, target, ref velocityRef, smoothTime, maxSpeed, Time.fixedDeltaTime);

        // Gerakkan Rigidbody
        rb.MovePosition(newPos);

        // 5. VISUAL (Flip & Animasi)
        Vector3 moveDir = newPos - currentPos;
        UpdateVisuals(moveDir);
    }

    void UpdateVisuals(Vector3 moveDir)
    {
        float speed = moveDir.magnitude / Time.fixedDeltaTime;

        // Set Parameter Animator
        if (animator != null)
            animator.SetFloat(animSpeedParam, speed);

        // Flip Sprite (Hanya berdasarkan sumbu X)
        if (spriteRenderer != null && Mathf.Abs(moveDir.x) > 0.01f)
        {
            bool movingRight = moveDir.x > 0;
            // Logika flip berdasarkan orientasi aset asli
            spriteRenderer.flipX = originalFacesLeft ? movingRight : !movingRight;
        }
    }

    void StopAnimation()
    {
        if (animator != null) animator.SetFloat(animSpeedParam, 0f);
    }
}