using UnityEngine;

namespace StudioKarya.ARVR
{
    /// <summary>
    /// Komponen pada setiap sub-bagian model 3D agar dapat dipisahkan secara halus
    /// saat fitur Exploded View (Bedah 3D) aktif.
    /// </summary>
    public class ExplodablePart : MonoBehaviour
    {
        public string partName;
        public Vector3 baseLocalPos;
        public Vector3 explodeOffset;
        public Vector3 baseLocalEuler;
        public Vector3 explodeEulerOffset;

        private float currentFactor = 0f;
        private bool initialized = false;

        public void Initialize(string name, Vector3 offset, Vector3 eulerOffset = default)
        {
            partName = name;
            baseLocalPos = transform.localPosition;
            baseLocalEuler = transform.localEulerAngles;
            explodeOffset = offset;
            explodeEulerOffset = eulerOffset;
            initialized = true;
        }

        private void Awake()
        {
            if (!initialized)
            {
                baseLocalPos = transform.localPosition;
                baseLocalEuler = transform.localEulerAngles;
                initialized = true;
            }
        }

        public void ApplyExplode(float targetFactor)
        {
            if (!initialized) return;
            currentFactor = Mathf.Lerp(currentFactor, Mathf.Clamp01(targetFactor), 12f * Time.deltaTime);
            transform.localPosition = baseLocalPos + explodeOffset * currentFactor;
            if (explodeEulerOffset.sqrMagnitude > 0.001f)
            {
                transform.localRotation = Quaternion.Euler(baseLocalEuler + explodeEulerOffset * currentFactor);
            }
        }

        public void SnapExplode(float factor)
        {
            if (!initialized) return;
            currentFactor = Mathf.Clamp01(factor);
            transform.localPosition = baseLocalPos + explodeOffset * currentFactor;
            if (explodeEulerOffset.sqrMagnitude > 0.001f)
            {
                transform.localRotation = Quaternion.Euler(baseLocalEuler + explodeEulerOffset * currentFactor);
            }
        }
    }
}
