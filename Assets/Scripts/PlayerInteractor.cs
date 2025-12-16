using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Settings")]
    public float interactRadius = 2.0f; // Jarak jangkauan tangan player
    public KeyCode interactKey = KeyCode.E;
    public LayerMask npcLayer; // Agar kita cuma mendeteksi NPC, bukan tembok

    void Update()
    {
        if (Input.GetKeyDown(interactKey))
        {
            TryInteract();
        }
    }

    void TryInteract()
    {
        // 1. Buat bola deteksi imajiner di sekitar player (3D)
        Collider[] hits = Physics.OverlapSphere(transform.position, interactRadius, npcLayer);

        NPCFollower nearestNPC = null;
        float minDistance = float.MaxValue;

        // 2. Cari NPC terdekat dari semua yang terdeteksi
        foreach (var hit in hits)
        {
            NPCFollower npc = hit.GetComponent<NPCFollower>();
            // Cek di parent jika collider ada di child
            if (npc == null) npc = hit.GetComponentInParent<NPCFollower>();

            if (npc != null && !npc.isFollowing) // Hanya pilih yang belum ikut
            {
                float dist = Vector3.Distance(transform.position, npc.transform.position);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    nearestNPC = npc;
                }
            }
        }

        // 3. Jika ketemu, aktifkan NPC tersebut
        if (nearestNPC != null)
        {
            nearestNPC.isFollowing = true;
            Debug.Log("Kamu merekrut: " + nearestNPC.name);
            // Di sini kamu bisa panggil Sound Effect atau Animasi 'Wave'
        }
    }

    // Untuk visualisasi jarak di Scene Editor (Lingkaran Kuning)
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}