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

        /// <summary>Set from Settings > Advanced.</summary>
        public CameraFraming.FocusStyle Style = CameraFraming.FocusStyle.Gentle;
        bool pointMode;
        Vector3 pointTarget;
        float pointZoom = 1f;
        float pointPitch = CameraFraming.PitchDegrees;
        float shakeUntil, shakeStrength;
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

        public void Overview() { focusSeat = -1; pointMode = false; }

        public void FocusSeat(int seat) { focusSeat = seat; pointMode = false; }

        /// <summary>Look at an arbitrary spot (the podium stage). zoom 1 = fit the board width.</summary>
        public void ShowPoint(float x, float z, float zoom, float pitchDegrees = CameraFraming.PitchDegrees)
        {
            pointMode = true;
            pointPitch = pitchDegrees;
            pointTarget = new Vector3(x, 0f, z);
            pointZoom = zoom;
        }

        /// <summary>A short, small camera kick. Ignored under Reduce motion.</summary>
        public void Shake(float strength, float seconds)
        {
            if (MotionSettings.Reduce) return;
            shakeStrength = strength;
            shakeUntil = Time.unscaledTime + seconds;
        }

        void Snap()
        {
            CameraPose pose = CurrentTarget();
            position = ToUnity(pose.Position);
            lookPoint = ToUnity(pose.LookAt);
            Apply();
        }

        CameraPose CurrentTarget()
        {
            float aspect = Mathf.Max(0.1f, cam.aspect);
            return pointMode
                ? CameraFraming.Compute(aspect, pointTarget.x, pointTarget.z, pointZoom, pointPitch)
                : CameraFraming.ForSeat(aspect, Mathf.Max(focusSeat, 0), focusSeat >= 0 ? Style : CameraFraming.FocusStyle.None);
        }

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
            Vector3 offset = Vector3.zero;
            if (Time.unscaledTime < shakeUntil)
            {
                float k = (shakeUntil - Time.unscaledTime) * 20f;
                offset = new Vector3(Mathf.Sin(k * 7.1f), Mathf.Sin(k * 9.3f), 0f) * shakeStrength * Mathf.Min(1f, (shakeUntil - Time.unscaledTime) * 4f);
            }
            cam.transform.SetPositionAndRotation(position + offset, Quaternion.LookRotation(lookPoint - position, Vector3.up));
        }
    }
}
