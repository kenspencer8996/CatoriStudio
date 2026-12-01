using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators
{
    public class CodeTemplateEntity
    {
        public string Name { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public string TemplateContent { get; set; } = string.Empty;
       
    }
}
