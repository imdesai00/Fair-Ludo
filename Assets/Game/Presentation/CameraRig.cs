using Ludo.Logic.Geometry;
using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>
    /// Tilted perspective camera that drifts toward the active player's corner each turn.
    /// Deliberately NOT Cinemachine: the whole behaviour is CameraFraming (tested maths) + two SmoothDamps,
    /// and it avoids a package dependency and its build size. The pose maths is independent of this class, so a
    /// Cinemachine virtual-camera backend could be added later without touching the rules or the framing.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        const float SmoothTime = 0.65f;

        Camera cam;
        int focusSeat = -1;
        Vector3 position, lookPoint, positionVelocity, lookVelocity;

        public void Attach(Camera camera)
        {
            cam = camera;
            cam.orthographic = false;
            cam.fieldOfView = CameraFraming.VerticalFovDegrees;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 140f;
            Overview();
            Snap();
        }

        public void Overview() => focusSeat = -1;

        public void FocusSeat(int seat) => focusSeat = seat;

        void Snap()
        {
            CameraPose pose = CurrentTarget();
            position = ToUnity(pose.Position);
            lookPoint = ToUnity(pose.LookAt);
            Apply();
        }

        CameraPose CurrentTarget() => CameraFraming.ForSeat(Mathf.Max(0.1f, cam.aspect), Mathf.Max(focusSeat, 0), focusSeat >= 0);

        static Vector3 ToUnity(Vec3 v) => new Vector3(v.X, v.Y, v.Z);

        void LateUpdate()
        {
            if (cam == null) return;
            CameraPose pose = CurrentTarget();
            Vector3 targetPos = ToUnity(pose.Position), targetLook = ToUnity(pose.LookAt);

            if (MotionSettings.Reduce)
            {
                position = targetPos;
                lookPoint = targetLook;
            }
            else
            {
                position = Vector3.SmoothDamp(position, targetPos, ref positionVelocity, SmoothTime);
                lookPoint = Vector3.SmoothDamp(lookPoint, targetLook, ref lookVelocity, SmoothTime);
            }
            Apply();
        }

        void Apply()
        {
            cam.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookPoint - position, Vector3.up));
        }
    }
}
