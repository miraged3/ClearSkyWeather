using Windows.Storage;

namespace ClearSky.Weather.Services;

internal static class AppBackgroundStorage
{
    private const string CustomBackgroundFileName = "custom-background.jpg";
    private const string PendingBackgroundFileName = "custom-background.pending.jpg";

    public static async Task<StorageFile?> GetCustomBackgroundFileAsync() =>
        await ApplicationData.Current.LocalFolder.TryGetItemAsync(CustomBackgroundFileName)
            as StorageFile;

    public static Task<StorageFile> CreatePendingBackgroundFileAsync() =>
        ApplicationData.Current.LocalFolder.CreateFileAsync(
            PendingBackgroundFileName,
            CreationCollisionOption.ReplaceExisting).AsTask();

    public static Task CommitBackgroundFileAsync(StorageFile pendingFile) =>
        pendingFile.RenameAsync(
            CustomBackgroundFileName,
            NameCollisionOption.ReplaceExisting).AsTask();

    public static async Task DeleteCustomBackgroundFileAsync()
    {
        var file = await GetCustomBackgroundFileAsync();
        if (file is not null)
        {
            await file.DeleteAsync(StorageDeleteOption.PermanentDelete);
        }
    }
}
