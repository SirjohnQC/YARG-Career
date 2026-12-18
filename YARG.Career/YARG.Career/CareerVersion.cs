namespace YARG.Career
{
    /// <summary>The career mode's build version, shown on the career page and used for release tags.</summary>
    public static class CareerVersion
    {
        public const string Version = "0.4.0";

        public static string Label => $"YARG Career v{Version}";
    }
}
