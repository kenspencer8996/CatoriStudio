namespace ViewDesignerUserControls.Objects.Args
{
    public class ClickEventArgs : EventArgs
    {
        public string ButtonName { get; set; }

        public ClickEventArgs(string buttonName)
        {
            ButtonName = buttonName;
        }
    }
}
