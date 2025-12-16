using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(Rigidbody))]
public class EnemyAI : MonoBehaviour
{
    // Mengubah Vertical menjadi Z (Depth) untuk 3D Top-Down
    public enum PatrolMode { Idle, PatrolX, PatrolZ }

    [Header("Behavior")]
    public PatrolMode patrolMode = PatrolMode.Idle;
    public float patrolDistance = 3f;
    public float patrolSpeed = 2f;
    public float patrolPause = 1.0f;

    [Header("Detection")]
    public float detectionRadius = 8f;
    // targetLayer DIHAPUS karena kita sekarang pakai Tag saja
    
    [Header("Companion Requirement")]
    [Tooltip("Jika true, musuh hanya akan menyerang jika Player membawa NPC.")]
    public bool requireCompanion = true; 
    public float companionCheckRadius = 3.0f; 

    [Header("Shooting")]
    public GameObject bulletPrefab;      
    public Transform muzzle;             
    public float bulletSpeed = 12f;
    public float fireCooldown = 1.5f;
    public float awareDelay = 0.5f;      

    [Header("Visuals")]
    public SpriteRenderer spriteRenderer; 
    public Animator animator;
    public bool originalFacesLeft = true;

    // Internal State
    private bool isAware = false;
    private bool canShoot = true;
    private Transform playerTransform;
    private Rigidbody rb;
    private Vector3 startPosition;
    private float patrolTimer = 0f;
    private int patrolDir = 1;
    private Coroutine awareCoroutine;
    

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation; 
        startPosition = transform.position;

        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void OnEnable()
    {
        patrolDir = 1;
        patrolTimer = 0f;
        isAware = false;
    }

    void Update()
    {
        HandleDetection();
        HandleVisuals();
    }

    void FixedUpdate()
    {
        if (!isAware)
        {
            HandlePatrol();
        }
        else
        {
            rb.velocity = Vector3.zero;
        }
    }

    // ---------------------------------------------------------
    // 1. LOGIC PATROL
    // ---------------------------------------------------------
    void HandlePatrol()
    {
        if (patrolMode == PatrolMode.Idle)
        {
            UpdateAnimator(0);
            return;
        }

        Vector3 moveVel = Vector3.zero;

        if (patrolMode == PatrolMode.PatrolX)
        {
            float left = startPosition.x - patrolDistance;
            float right = startPosition.x + patrolDistance;
            float nextX = transform.position.x + (patrolDir * patrolSpeed * Time.fixedDeltaTime);

            if (nextX > right || nextX < left)
            {
                StartCoroutine(PatrolPause());
                moveVel = Vector3.zero;
            }
            else
            {
                if(patrolTimer <= 0) moveVel = new Vector3(patrolDir * patrolSpeed, rb.velocity.y, 0);
            }
        }
        else if (patrolMode == PatrolMode.PatrolZ)
        {
            float back = startPosition.z - patrolDistance;
            float forward = startPosition.z + patrolDistance;
            float nextZ = transform.position.z + (patrolDir * patrolSpeed * Time.fixedDeltaTime);

            if (nextZ > forward || nextZ < back)
            {
                StartCoroutine(PatrolPause());
                moveVel = Vector3.zero;
            }
            else
            {
                if (patrolTimer <= 0) moveVel = new Vector3(0, rb.velocity.y, patrolDir * patrolSpeed);
            }
        }

        rb.velocity = moveVel;
        UpdateAnimator(moveVel.magnitude);
    }

    IEnumerator PatrolPause()
    {
        if (patrolTimer > 0) yield break;
        patrolTimer = patrolPause;
        
        rb.velocity = new Vector3(0, rb.velocity.y, 0);
        UpdateAnimator(0);
        yield return new WaitForSeconds(patrolPause);
        patrolDir *= -1; 
        patrolTimer = 0;
    }

    // ---------------------------------------------------------
    // 2. LOGIC DETECTION (MODIFIKASI: TAG ONLY)
    // ---------------------------------------------------------
    void HandleDetection()
    {
        // 1. Cari Player (OverlapSphere)
        Collider[] hits = Physics.OverlapSphere(transform.position, detectionRadius);
        Transform foundPlayer = null;

        foreach (var hit in hits)
        {
            if (hit.CompareTag("Player"))
            {
                foundPlayer = hit.transform;
                break;
            }
        }

        if (foundPlayer == null)
        {
            StopAware();
            return;
        }

        // 2. Setup Raycast
        Vector3 origin = muzzle != null ? muzzle.position : transform.position;
        // Bidik dada (naik 1 meter) agar aman dari lantai
        Vector3 targetPoint = foundPlayer.position + Vector3.up * 0.5f;
        Vector3 dirToPlayer = (targetPoint - origin).normalized;
        float distToPlayer = Vector3.Distance(origin, targetPoint);

        // Debug Visual
        Debug.DrawLine(origin, targetPoint, Color.yellow);

        RaycastHit hitInfo;
        
        // --- PERUBAHAN UTAMA DI SINI ---
        // Kita HAPUS 'targetLayer'. Sekarang Raycast menabrak SEMUA layer.
        if (Physics.Raycast(origin, dirToPlayer, out hitInfo, detectionRadius))
        {
            // Jika yang pertama kali kena adalah Player...
            if (hitInfo.transform.CompareTag("Player"))
            {
                Debug.DrawLine(origin, hitInfo.point, Color.green);
                
                // Logic Companion Check
                if (requireCompanion && !CheckIfPlayerHasCompanion(foundPlayer)) 
                {
                    StopAware(); return; 
                }

                playerTransform = foundPlayer;
                if (!isAware) 
                {
                     // Debug.Log("Player terlihat! TAG cocok.");
                     awareCoroutine = StartCoroutine(AwareRoutine());
                }
            }
            else
            {
                // Jika kena Tembok, atau Musuh Lain, atau Lantai
                Debug.DrawLine(origin, hitInfo.point, Color.red);
                // Debug.Log($"Pandangan terhalang oleh: {hitInfo.transform.name}");
                StopAware();
            }
        }
        else
        {
            // Raycast Miss (Aneh kalau ini terjadi jika OverlapSphere ketemu)
            StopAware();
        }
    }

    bool CheckIfPlayerHasCompanion(Transform player)
    {
        if (!NPCFollower.IsGlobalFollowing()) return false; 

        foreach (var npc in NPCFollower.All) 
        {
            if (npc == null) continue;
            if (!npc.isFollowing) continue;

            float dist = Vector3.Distance(
                new Vector3(npc.transform.position.x, 0, npc.transform.position.z),
                new Vector3(player.position.x, 0, player.position.z)
            );

            if (dist <= companionCheckRadius) return true; 
        }
        return false;
    }

    void StopAware()
    {
        if (!isAware) return;
        isAware = false;
        playerTransform = null;
        if (awareCoroutine != null) StopCoroutine(awareCoroutine);
    }

    // ---------------------------------------------------------
    // 3. LOGIC SHOOTING
    // ---------------------------------------------------------
    IEnumerator AwareRoutine()
    {
        isAware = true;
        yield return new WaitForSeconds(awareDelay);

        while (isAware && playerTransform != null)
        {
            if (canShoot)
            {
                ShootAtPlayer();
                yield return new WaitForSeconds(fireCooldown); 
            }
            yield return null;
        }
    }

    void ShootAtPlayer()
    {
        if (bulletPrefab == null || muzzle == null) return;

        Vector3 shootDir = (playerTransform.position - muzzle.position).normalized;

        GameObject bullet = Instantiate(bulletPrefab, muzzle.position, Quaternion.LookRotation(shootDir));
        
        Bullet3D bulletScript = bullet.GetComponent<Bullet3D>();
        if (bulletScript != null)
        {
            bulletScript.Initialize(shootDir * bulletSpeed, this.gameObject); 
        }
    }

    // ---------------------------------------------------------
    // 4. VISUALS
    // ---------------------------------------------------------
    void HandleVisuals()
    {
        if (spriteRenderer == null) return;

        float targetX = 0;

        if (isAware && playerTransform != null)
        {
            targetX = playerTransform.position.x - transform.position.x;
        }
        else
        {
            targetX = rb.velocity.x;
        }

        if (Mathf.Abs(targetX) > 0.1f)
        {
            bool facingRight = targetX > 0;
            spriteRenderer.flipX = originalFacesLeft ? facingRight : !facingRight;
        }
    }

    void UpdateAnimator(float speed)
    {
        if (animator != null) animator.SetFloat("Speed", speed);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}