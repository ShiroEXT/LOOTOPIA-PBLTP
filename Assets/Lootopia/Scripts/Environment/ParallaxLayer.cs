using UnityEngine;

namespace Lootopia
{
    public class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private float factorX = 0.5f;
        [SerializeField] private float factorY = 0.5f;

        private Transform camTransform;
        private Vector3 startPos;
        private Vector3 camStartPos;
        private bool initialized;

        private void Start()
        {
            TryInitialize();
        }

        private void LateUpdate()
        {
            if (!initialized)
            {
                TryInitialize();
                if (!initialized) return;
            }

            Vector3 camDelta = camTransform.position - camStartPos;
            transform.position = new Vector3(
                startPos.x + camDelta.x * factorX,
                startPos.y + camDelta.y * factorY,
                startPos.z
            );
        }

        private void TryInitialize()
        {
            var cam = UnityEngine.Camera.main;
            if (cam == null) return;
            camTransform = cam.transform;
            startPos = transform.position;
            camStartPos = camTransform.position;
            initialized = true;
        }
    }
}
