namespace Catori.Studio.Dev.Data.Objects
{
    public class GlobalAllApps
    {
        public static string ImageFolder = "C:\\Development\\Gaming\\Images";
        public static void WriteDebugInfo(string message)
        {
                System.Diagnostics.Debug.WriteLine(message);
        }
    }
}
