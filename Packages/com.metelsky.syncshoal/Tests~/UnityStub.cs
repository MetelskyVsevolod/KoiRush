using System;

// Just enough of UnityEngine to run SyncPose without the editor. This does not replace a Play Mode test.
namespace UnityEngine
{
    public sealed class SerializeField : Attribute
    {
    }

    public sealed class DisallowMultipleComponent : Attribute
    {
    }

    public struct Vector3
    {
        public float x;

        public Vector3(float x)
        {
            this.x = x;
        }
    }

    public struct Quaternion
    {
    }

    public struct Pose
    {
        public Vector3 position;
        public Quaternion rotation;

        public Pose(Vector3 position, Quaternion rotation)
        {
            this.position = position;
            this.rotation = rotation;
        }
    }

    public sealed class GameObject
    {
        public bool activeSelf = true;

        public void SetActive(bool value)
        {
            activeSelf = value;
        }
    }

    public sealed class Transform
    {
        public Transform parent;
        public Vector3 position;
        public Quaternion rotation;
        public readonly GameObject gameObject = new GameObject();

        public bool IsChildOf(Transform other)
        {
            return this == other || (parent != null && parent.IsChildOf(other));
        }

        public void SetPositionAndRotation(Vector3 newPosition, Quaternion newRotation)
        {
            position = newPosition;
            rotation = newRotation;
        }
    }

    public class MonoBehaviour
    {
        public bool enabled = true;
        public readonly Transform transform = new Transform();
        public bool isActiveAndEnabled => enabled;
    }

    public static class Debug
    {
        public static int errors;

        public static void LogError(string message, object context)
        {
            errors++;
        }
    }
}
