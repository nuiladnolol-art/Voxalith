namespace Voxalith.Shared;

/// <summary>Writable user data is shared across installed versions, never relative to the current exe.</summary>
internal sealed class UserDataPaths(string applicationData) {
    public static UserDataPaths Current { get; } =
        new(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));

    public string Root { get; } = Path.Combine(applicationData, "Voxalith");
    public string LegacyRoot { get; } = Path.Combine(applicationData, "VoxelFrame");
    public string Saves => Path.Combine(Root, "saves");
    public string LegacySaves => Path.Combine(LegacyRoot, "saves");
    public string Screenshots => Path.Combine(Root, "screenshots");
    public string LauncherConfig => Path.Combine(Root, "launcher.json");

    // Opening the folder before first launch must not create an empty target
    // that prevents the game's existing VoxelFrame save migration.
    public string SavesToOpen =>
        !Directory.Exists(Saves) && Directory.Exists(LegacySaves) ? LegacySaves : Saves;

    public string ConfigToRead(string? previousInstallRoot = null) {
        if (File.Exists(LauncherConfig)) return LauncherConfig;
        if (previousInstallRoot != null) {
            string previous = Path.Combine(previousInstallRoot, "saves", "launcher.json");
            if (File.Exists(previous)) return previous;
        }
        return Path.Combine(SavesToOpen, "launcher.json");
    }
}
