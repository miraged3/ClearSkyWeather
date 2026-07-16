using Microsoft.UI.Xaml;

namespace ClearSky.Weather;

public static class Program
{
    private static readonly ManualResetEvent ExitEvent = new(false);
    private static uint _registrationToken;
    private static App? _application;

    [STAThread]
    public static void Main(string[] args)
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();
        if (args.Contains(WeatherAlertBackgroundTask.ServerArgument, StringComparer.Ordinal))
        {
            var serverThread = new Thread(RunBackgroundTaskServer);
            serverThread.SetApartmentState(ApartmentState.MTA);
            serverThread.Start();
            serverThread.Join();
            return;
        }

        Application.Start(_ =>
        {
            var context = new Microsoft.UI.Dispatching.DispatcherQueueSynchronizationContext(
                Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread());
            SynchronizationContext.SetSynchronizationContext(context);
            _application = new App();
        });
    }

    internal static void SignalBackgroundTaskServerExit() => ExitEvent.Set();

    private static void RunBackgroundTaskServer()
    {
        var taskGuid = typeof(WeatherAlertBackgroundTask).GUID;
        var result = ComServer.CoRegisterClassObject(
            ref taskGuid,
            new ComServer.BackgroundTaskFactory(),
            ComServer.ClsctxLocalServer,
            ComServer.RegclsMultipleUse,
            out _registrationToken);
        if (result != ComServer.SOk)
        {
            Environment.ExitCode = result;
            return;
        }

        ExitEvent.WaitOne();
        var revokeResult = ComServer.CoRevokeClassObject(_registrationToken);
        if (revokeResult != ComServer.SOk)
        {
            Environment.ExitCode = revokeResult;
        }
    }
}
