using UnityEngine;

namespace Lootopia
{
    public class FloatingBob : MonoBehaviour
    {
        [SerializeField] private float amplitude = 0.15f;
        [SerializeField] private float frequency = 2f;
        [SerializeField] private float phaseOffset = 0f;

        private Vector3 startPos;

        private void Start()
        {
            startPos = transform.position;
        }

        private void Update()
        {
            float y = startPos.y + Mathf.Sin(Time.time * frequency + phaseOffset) * amplitude;
            transform.position = new Vector3(startPos.x, y, startPos.z);
        }
    }
}
