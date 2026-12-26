namespace GroceryMart.Web.Infrastructure;

// If the app crashes while STARTING (a wrong setting, an unreachable database ...) the host only shows "500.30".
// This writes checkpoints and the real error to App_Data/startup-log.txt so it can be read in the host's File Manager.
// The folder is outside wwwroot, so the file is never served to browsers. Delete it when you are done.
public static class StartupErrorLog
{
    public static void Write(object? exception) => Append("ERROR " + exception);

    public static void Step(string message) => Append(message);

    private static void Append(string text)
    {
        try
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "App_Data");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "startup-log.txt"), $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC  {text}\r\n");
        }
        catch
        {
            // Writing the diagnosis must never cause a second crash.
        }
    }
}
