using UnityEngine;

namespace IronCaravan.Runtime
{
    // Vagonun 3D modelini aktif kavisli/dallanan ray hattı üzerinde konumlandıran ince MonoBehaviour.
    public sealed class WagonView : MonoBehaviour
    {
        public void SetDistance(float distance)
        {
            SteppeTrackNetwork.SampleActiveRoute(distance, out Vector3 pos, out Quaternion rot);
            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
