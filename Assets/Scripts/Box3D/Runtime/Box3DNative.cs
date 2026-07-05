using System;
using System.Runtime.InteropServices;

namespace Box3DUnity
{
    internal enum Box3DBodyType
    {
        Static = 0,
        Kinematic = 1,
        Dynamic = 2
    }

    internal static class Box3DNative
    {
        private const string LibraryName = "box3d_unity_v2";

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "b3u_get_version")]
        internal static extern void GetVersion(out int major, out int minor, out int revision);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "b3u_is_double_precision")]
        internal static extern int IsDoublePrecision();

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "b3u_get_byte_count")]
        internal static extern int GetByteCount();

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "b3u_create_world")]
        internal static extern uint CreateWorld(float gravityX, float gravityY, float gravityZ, int workerCount);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "b3u_destroy_world")]
        internal static extern void DestroyWorld(uint worldHandle);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "b3u_world_is_valid")]
        internal static extern int WorldIsValid(uint worldHandle);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "b3u_step_world")]
        internal static extern void StepWorld(uint worldHandle, float timeStep, int subStepCount);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "b3u_get_awake_body_count")]
        internal static extern int GetAwakeBodyCount(uint worldHandle);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "b3u_get_body_count")]
        internal static extern int GetBodyCount(uint worldHandle);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "b3u_get_contact_count")]
        internal static extern int GetContactCount(uint worldHandle);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "b3u_create_box_body")]
        internal static extern ulong CreateBoxBody(
            uint worldHandle,
            int bodyType,
            float positionX,
            float positionY,
            float positionZ,
            float rotationX,
            float rotationY,
            float rotationZ,
            float rotationW,
            float halfExtentX,
            float halfExtentY,
            float halfExtentZ,
            float density,
            float friction,
            float restitution);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "b3u_destroy_body")]
        internal static extern void DestroyBody(ulong bodyHandle);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "b3u_body_is_valid")]
        internal static extern int BodyIsValid(ulong bodyHandle);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "b3u_get_body_transform")]
        internal static extern int GetBodyTransform(
            ulong bodyHandle,
            out float positionX,
            out float positionY,
            out float positionZ,
            out float rotationX,
            out float rotationY,
            out float rotationZ,
            out float rotationW);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "b3u_get_body_transforms")]
        internal static extern int GetBodyTransforms(
            [In] ulong[] bodyHandles,
            int bodyCount,
            [Out] float[] transforms,
            int floatStride);

        internal static bool TryGetVersionString(out string version, out string error)
        {
            try
            {
                GetVersion(out int major, out int minor, out int revision);
                version = $"{major}.{minor}.{revision}";
                error = string.Empty;
                return true;
            }
            catch (Exception exception) when (exception is DllNotFoundException || exception is EntryPointNotFoundException)
            {
                version = string.Empty;
                error = exception.Message;
                return false;
            }
        }
    }
}
