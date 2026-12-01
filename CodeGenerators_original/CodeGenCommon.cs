using System.Runtime.CompilerServices;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators
{
    public class CodeGenCommon
    {
        public static void LogFailure(string context, Exception exception, [CallerMemberName] string callerName = "")
        {
            string message = callerName + ":" + context;
            using var run = GenerationRunLog.Begin();
            GenerationRunLog.Current?.Error(message, exception);
        }
    }
}
