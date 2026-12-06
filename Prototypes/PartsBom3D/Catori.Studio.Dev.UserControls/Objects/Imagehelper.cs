using Catori.Studio.Dev.Data.Objects;

namespace Catori.Studio.Dev.UserControls.Objects
{
    internal class Imagehelper
    {
        public static string GetImagePath(string filename)
        {
            string thisImage = "";
            try
            {
                if (filename != null && filename.StartsWith(GlobalAllApps.ImageFolder) == false)
                {
                    try
                    {
                        filename = System.IO.Path.Combine(GlobalAllApps.ImageFolder, filename);
                        thisImage = filename;
                    }
                    catch (Exception)
                    {
                        throw;
                    }
                }
            }
            catch (Exception ex)
            {

                throw;
            }
            if (thisImage != null && thisImage != "")
                return thisImage;
            else
                return filename;
        }
    }
}

