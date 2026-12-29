using UnityEngine;

namespace Oktopus.QuestLab
{
    public sealed class QuestLabMetrics : MonoBehaviour
    {
        float elapsed, worst;
        int frames;
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            elapsed += dt;
            worst = Mathf.Max(worst, dt);
            frames++;
            if (elapsed < 5f) return;
            Debug.Log($"[QuestLab] Unity cadence: {frames / elapsed:F1} FPS, mean {1000 * elapsed / frames:F2} ms, worst {1000 * worst:F2} ms");
            elapsed = worst = 0f;
            frames = 0;
        }
    }
}
