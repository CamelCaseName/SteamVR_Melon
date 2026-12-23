using Il2CppInterop.Runtime;
using UnityEngine;

namespace Valve.VR.InteractionSystem
{
    public static class Extensions
    {

        public static T GetComponent<T>(this GameObject o) where T : Component
        {
            return o.GetComponent(Il2CppType.Of<T>())?.Cast<T>();
        }

        public static T GetComponent<T>(this Transform o) where T : Component
        {
            return o.GetComponent(Il2CppType.Of<T>())?.Cast<T>();
        }

        public static T GetComponent<T>(this Behaviour o) where T : Component
        {
            return o.GetComponent(Il2CppType.Of<T>())?.Cast<T>();
        }

        public static T GetComponent<T>(this MonoBehaviour o) where T : Component
        {
            return o.GetComponent(Il2CppType.Of<T>())?.Cast<T>();
        }

        public static T GetComponent<T>(this Component o) where T : Component
        {
            return o.GetComponent(Il2CppType.Of<T>())?.Cast<T>();
        }
    }
}

namespace Valve.VR
{
    public static class Extensions
    {

        public static T GetComponent<T>(this GameObject o) where T : Component
        {
            return o.GetComponent(Il2CppType.Of<T>()).Cast<T>();
        }

        public static T GetComponent<T>(this Transform o) where T : Component
        {
            return o.GetComponent(Il2CppType.Of<T>()).Cast<T>();
        }

        public static T GetComponent<T>(this Behaviour o) where T : Component
        {
            return o.GetComponent(Il2CppType.Of<T>()).Cast<T>();
        }

        public static T GetComponent<T>(this MonoBehaviour o) where T : Component
        {
            return o.GetComponent(Il2CppType.Of<T>()).Cast<T>();
        }

        public static T GetComponent<T>(this Component o) where T : Component
        {
            return o.GetComponent(Il2CppType.Of<T>()).Cast<T>();
        }
    }
}

namespace HPVR
{
    public static class Extensions
    {

        public static T GetComponent<T>(this GameObject o) where T : Component
        {
            return o.GetComponent(Il2CppType.Of<T>()).Cast<T>();
        }

        public static T GetComponent<T>(this Transform o) where T : Component
        {
            return o.GetComponent(Il2CppType.Of<T>()).Cast<T>();
        }

        public static T GetComponent<T>(this Behaviour o) where T : Component
        {
            return o.GetComponent(Il2CppType.Of<T>()).Cast<T>();
        }

        public static T GetComponent<T>(this MonoBehaviour o) where T : Component
        {
            return o.GetComponent(Il2CppType.Of<T>()).Cast<T>();
        }

        public static T GetComponent<T>(this Component o) where T : Component
        {
            return o.GetComponent(Il2CppType.Of<T>()).Cast<T>();
        }
    }
}