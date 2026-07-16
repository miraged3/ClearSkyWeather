using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using Windows.ApplicationModel.Background;
using WinRT;

namespace ClearSky.Weather;

internal static partial class ComServer
{
    public const uint ClsctxLocalServer = 4;
    public const uint RegclsMultipleUse = 1;
    public const uint SOk = 0;
    private const uint ClassENoAggregation = 0x80040110;
    private const uint ENoInterface = 0x80004002;
    private const string IidIUnknown = "00000000-0000-0000-C000-000000000046";
    private const string IidIClassFactory = "00000001-0000-0000-C000-000000000046";

    [LibraryImport("ole32.dll")]
    internal static partial int CoRegisterClassObject(
        ref Guid classId,
        [MarshalAs(UnmanagedType.Interface)] IClassFactory objectAsUnknown,
        uint executionContext,
        uint flags,
        out uint registrationToken);

    [LibraryImport("ole32.dll")]
    internal static partial int CoRevokeClassObject(uint registrationToken);

    [GeneratedComInterface]
    [Guid(IidIClassFactory)]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal partial interface IClassFactory
    {
        [PreserveSig]
        uint CreateInstance(IntPtr objectAsUnknown, in Guid interfaceId, out IntPtr objectPointer);

        [PreserveSig]
        uint LockServer([MarshalAs(UnmanagedType.Bool)] bool lockServer);
    }

    [GeneratedComClass]
    internal sealed partial class BackgroundTaskFactory : IClassFactory
    {
        public uint CreateInstance(
            IntPtr objectAsUnknown,
            in Guid interfaceId,
            out IntPtr objectPointer)
        {
            if (objectAsUnknown != IntPtr.Zero)
            {
                objectPointer = IntPtr.Zero;
                return ClassENoAggregation;
            }

            if (interfaceId != typeof(WeatherAlertBackgroundTask).GUID &&
                interfaceId != new Guid(IidIUnknown))
            {
                objectPointer = IntPtr.Zero;
                return ENoInterface;
            }

            objectPointer = MarshalInterface<IBackgroundTask>.FromManaged(
                new WeatherAlertBackgroundTask());
            return SOk;
        }

        public uint LockServer(bool lockServer) => SOk;
    }
}
