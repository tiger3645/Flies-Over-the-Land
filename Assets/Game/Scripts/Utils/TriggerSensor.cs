using UnityEngine;

namespace Game.Utils
{
    public class TriggerSensor : MonoBehaviour
    {
        int activeColliders;
        float disableTimer;

        public bool State() => disableTimer <= 0f && activeColliders > 0;

        public void Disable(float duration)
        {
            disableTimer = duration;
        }

        void Update()
        {
            if (disableTimer > 0f) disableTimer -= Time.deltaTime;
        }

        void OnTriggerEnter2D(Collider2D _) => activeColliders++;
        void OnTriggerExit2D(Collider2D _) => activeColliders = Mathf.Max(0, activeColliders - 1);
    }
}
