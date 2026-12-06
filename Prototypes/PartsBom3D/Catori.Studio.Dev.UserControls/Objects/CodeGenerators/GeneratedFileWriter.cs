using System.IO;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class GeneratedFileWriter
{
    public static void Write(string filePath, string fileContent)
    {
        string temporaryFile = filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(filePath))!);
            File.WriteAllText(temporaryFile, fileContent);
            File.Move(temporaryFile, filePath, true);
            GenerationRunLog.Current?.WriteInfo($"Written file: {filePath}");
        }
        catch (Exception exception)
        {
            exception.Data["Output"] = filePath;
            throw;
        }
        finally
        {
            if (File.Exists(temporaryFile))
            {
                try
                {
                    File.Delete(temporaryFile);
                }
                catch (Exception exception)
                {
                    CodeGenCommon.LogFailure("Removing temporary generated file " + temporaryFile, exception);
                }
            }
        }
    }
}
