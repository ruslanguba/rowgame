namespace Hourglass.Meta.Save
{
    /// <summary>Where the loaded save came from.</summary>
    public enum SaveLoadOutcome
    {
        /// <summary>Nothing was loaded yet.</summary>
        None = 0,

        /// <summary>No save on this device: a new player.</summary>
        Fresh = 1,

        /// <summary>The latest save, intact.</summary>
        Primary = 2,

        /// <summary>The latest save was damaged; the one before it was loaded instead.</summary>
        Backup = 3,

        /// <summary>A save from before checksums (format of 2026-11-29 and earlier), read once and migrated.</summary>
        Legacy = 4,

        /// <summary>A save exists but nothing in it could be read; the game starts fresh and keeps a copy aside.</summary>
        Unreadable = 5,

        /// <summary>
        /// The save was written by a newer build. It is held untouched and loaded again by a build that can read it;
        /// this one continued from an older copy or started fresh.
        /// </summary>
        NewerVersion = 6,

        /// <summary>
        /// A save held from a newer build was readable again and loaded; whatever the older build saved meanwhile
        /// was replaced.
        /// </summary>
        HeldRestored = 7
    }
}
