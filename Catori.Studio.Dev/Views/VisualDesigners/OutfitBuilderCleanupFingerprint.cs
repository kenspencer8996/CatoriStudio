using System.IO;
using System.Security.Cryptography;

namespace Catori.Studio.Dev.Views.VisualDesigners;

public static class OutfitBuilderCleanupFingerprint
{
    public static string Compute(string projectPath)
    {
        AvatarProject project = AvatarProject.Load(projectPath);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(File.ReadAllBytes(projectPath));
        foreach (AvatarPartDefinition part in project.Parts.Values.OrderBy(part => part.Name))
        {
            if (File.Exists(part.CleanedImagePath))
            {
                hash.AppendData(File.ReadAllBytes(part.CleanedImagePath));
            }
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }
}
