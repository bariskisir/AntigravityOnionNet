namespace AntigravityOnionNet.Application.Settings
{
    public class DatabaseSettings
    {
        public const string SectionName = "DatabaseSettings";

        public string ConnectionString { get; set; } = "Data Source=antigravity.db";
    }
}
