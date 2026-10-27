using UnityEngine;
using UnityEngine.InputSystem;

namespace IronCaravan.Runtime
{
    /// <summary>
    /// Slayt 8 ve 9 kurallarına uygun Lokomotif Kontrolcüsü.
    /// Thin MonoBehaviour: Yalnızca klavye girdisi ve görsel pozisyonu yönetir.
    /// Zero-GC: Update içerisinde hiçbir bellek tahsisi (new, LINQ) yapmaz.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class LocomotiveController : MonoBehaviour
    {
        [Header("Hareket Ayarları")]
        [SerializeField] private float speed = 8f;
        [SerializeField] private float currentDistance = 0f;

        [Header("Önbelleğe Alınan Referanslar")]
        [SerializeField] private Rigidbody rb;

        // İleride vagonların lokomotifi takip edebilmesi için mesafe bilgisi (Slayt 13)
        public float CurrentDistance => currentDistance;
        public float Speed => speed;

        private float _verticalInput;

        private void Awake()
        {
            // Slayt 8 kuralı: Referansı bir kez Awake içinde bul ve sakla
            if (rb == null)
            {
                rb = GetComponent<Rigidbody>();
            }

            if (rb != null)
            {
                rb.isKinematic = true;
            }
        }

        private void Update()
        {
            // Slayt 9: Input and game logic inside Update
            // Unity 6 Yeni Input Sistemi (Keyboard.current)
            _verticalInput = 0f;

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                {
                    _verticalInput = 1f;
                }
                else if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                {
                    _verticalInput = -1f;
                }
            }

            // Slayt 7: Zero-GC - sadece saf matematik işlemi
            if (_verticalInput != 0f)
            {
                currentDistance += _verticalInput * speed * Time.deltaTime;
            }
        }

        private void LateUpdate()
        {
            // Slayt 9: LateUpdate visuals / follow
            // Lokomotifi ray hattı (Z ekseni) üzerinde ilerlet
            transform.position = new Vector3(0f, 0.5f, currentDistance);
        }
    }
}
