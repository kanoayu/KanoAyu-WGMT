using UnityEngine;

namespace KanoAyuWGMT.Core
{
    public static class PhysicsCompat
    {
        public static Vector3 GetVelocity(Rigidbody body)
        {
            if (body == null)
            {
                return Vector3.zero;
            }

#if UNITY_6000_0_OR_NEWER
            return body.linearVelocity;
#else
            return body.velocity;
#endif
        }

        public static void SetVelocity(Rigidbody body, Vector3 velocity)
        {
            if (body == null)
            {
                return;
            }

#if UNITY_6000_0_OR_NEWER
            body.linearVelocity = velocity;
#else
            body.velocity = velocity;
#endif
        }

        public static void SetDrag(Rigidbody body, float dragValue)
        {
            if (body == null)
            {
                return;
            }

#if UNITY_6000_0_OR_NEWER
            body.linearDamping = dragValue;
#else
            body.drag = dragValue;
#endif
        }

        public static void SetAngularDrag(Rigidbody body, float dragValue)
        {
            if (body == null)
            {
                return;
            }

#if UNITY_6000_0_OR_NEWER
            body.angularDamping = dragValue;
#else
            body.angularDrag = dragValue;
#endif
        }

        public static T FindFirst<T>() where T : Object
        {
#if UNITY_2022_2_OR_NEWER
            return Object.FindFirstObjectByType<T>();
#else
            return Object.FindObjectOfType<T>();
#endif
        }
    }
}
