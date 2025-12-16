using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerPathRecorder : MonoBehaviour
{
    [Header("Recording Settings")]
    public int bufferSize = 2048;           // Kapasitas rekaman
    public float minRecordDistance = 0.05f; // Rekam tiap gerak 0.05 unit
    public bool startRecording = true;

    // Data Buffer
    private Vector3[] posBuffer;
    private float[] distBuffer;
    private int writeIndex = 0;
    private Vector3 lastRecordedPos;
    private int filled = 0;

    void Awake()
    {
        // Inisialisasi Buffer
        posBuffer = new Vector3[bufferSize];
        distBuffer = new float[bufferSize];
        lastRecordedPos = transform.position;

        // Isi awal buffer dengan posisi start
        for (int i = 0; i < bufferSize; i++)
        {
            posBuffer[i] = lastRecordedPos;
            distBuffer[i] = 0f;
        }
    }

    void FixedUpdate()
    {
        if (!startRecording) return;

        Vector3 currentPos = transform.position;
        float moved = Vector3.Distance(currentPos, lastRecordedPos);

        // Jika player bergerak cukup jauh, rekam posisi baru
        if (moved >= minRecordDistance)
        {
            posBuffer[writeIndex] = currentPos;

            // Tambahkan jarak 'moved' ke semua data lama di buffer
            for (int i = 0; i < filled; i++)
            {
                int idx = (writeIndex - i - 1);
                if (idx < 0) idx += bufferSize;
                distBuffer[idx] += moved;
            }
            distBuffer[writeIndex] = 0f; // Data terbaru jaraknya 0

            lastRecordedPos = currentPos;
            
            // Majukan index (berputar jika mentok)
            writeIndex = (writeIndex + 1) % bufferSize;
            if (filled < bufferSize) filled++;
        }
    }

    // Fungsi yang akan dipanggil oleh NPC
    public bool TryGetPositionAtDistanceBack(float metersBack, out Vector3 result)
    {
        result = posBuffer[(writeIndex - 1 + bufferSize) % bufferSize]; // Default ke posisi terbaru
        if (filled == 0 || metersBack <= 0f) return true;

        int newestIdx = (writeIndex - 1 + bufferSize) % bufferSize;
        int targetIdx = newestIdx;

        // Mundur ke belakang mencari jarak yang sesuai
        for(int i = 0; i < filled; i++)
        {
            int idx = (newestIdx - i + bufferSize) % bufferSize;
            if (distBuffer[idx] >= metersBack)
            {
                targetIdx = idx;
                break;
            }
        }
        
        // Opsional: Bisa ditambahkan Lerp (Interpolasi) agar lebih halus,
        // tapi untuk setup awal, mengambil raw index sudah cukup.
        result = posBuffer[targetIdx];
        return true;
    }
    
    public float GetTotalRecordedDistance()
    {
         if (filled <= 0) return 0;
         int oldestIdx = (writeIndex - filled + bufferSize) % bufferSize;
         return distBuffer[oldestIdx];
    }
}