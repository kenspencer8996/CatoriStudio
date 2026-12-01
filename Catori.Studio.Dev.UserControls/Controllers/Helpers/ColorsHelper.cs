using System;
using System.Collections.Generic;
using System.Text;

namespace Catori.Studio.Dev.UserControls.Controllers.Helpers
{
    internal class ColorsHelper

    {  /// <summary>
       /// Loads colors list.
       /// </summary>
        public static List<string> GetColorsList()
        {
            List<string> ColorsList = new List<string>();   
            ColorsList.Add("Black");
            ColorsList.Add("White");
            ColorsList.Add("Gray");
            ColorsList.Add("DarkGray");
            ColorsList.Add("LightGray");
            ColorsList.Add("Red");
            ColorsList.Add("Orange");
            ColorsList.Add("Gold");
            ColorsList.Add("Yellow");
            ColorsList.Add("Green");
            ColorsList.Add("LimeGreen");
            ColorsList.Add("ForestGreen");
            ColorsList.Add("Teal");
            ColorsList.Add("Turquoise");
            ColorsList.Add("Cyan");
            ColorsList.Add("SkyBlue");
            ColorsList.Add("DeepSkyBlue");
            ColorsList.Add("Blue");
            ColorsList.Add("RoyalBlue");
            ColorsList.Add("Navy");
            ColorsList.Add("Purple");
            ColorsList.Add("MediumPurple");
            ColorsList.Add("Magenta");
            ColorsList.Add("HotPink");
            ColorsList.Add("Brown");

            return ColorsList;
        }
    }
}
