using Anomaly.Core.Kernel;

namespace Anomaly.Core.Tg;

// A host seam, not tg code: tg's SSblackbox writes the round's statistics into its MySQL tables (feedback, legacy_population, death,
// citation, manifest; controllers/subsystem/blackbox.dm) through SSdbcore's queries, which are not translated (rules 13). The server's
// database holds the same tables with tg's columns and takes the rows through this seam. Nothing in the world reads them back (tg's
// community reads them with outside tools), so these are writes only. A world without one (the Core tests) is tg without a database: the
// feedback stays in memory and nothing is written.

/// <summary>A row of tg's <c>feedback</c> table: a feedback variable, its format's version and its data as tg's JSON.</summary>
public sealed record FeedbackRow(string KeyName, string KeyType, int Version, string Json);

/// <summary>The values of ReportDeath's INSERT INTO death (blackbox.dm:338).</summary>
public sealed record DeathRow(string Pod, float X, float Y, float Z, string MapName, string RoundId, string Job, string Special, string Name, string Key,
    string LastAttackerName, string LastAttackerKey, float Brute, float Fire, float Brain, float Oxy, float Tox, float Stamina, string LastWords, bool Suicide);

/// <summary>
/// The values of ReportCitation's INSERT INTO citation ... ON DUPLICATE KEY UPDATE (blackbox.dm:372): a citation already written for the round
/// adds the payment and takes the crime and its description that are not null.
/// </summary>
public sealed record CitationRow(string RoundId, string Citation, string Action, string Sender, string SenderIc, string Recipient, string Crime,
    string CrimeDescription, float Fine, float Paid);

/// <summary>A row of tg's <c>manifest</c> table (ReportRoundstartManifest, ReportManifest).</summary>
public sealed record ManifestRow(string RoundId, string Ckey, string CharacterName, string Job, string Special, bool Latejoin);

/// <summary>The blackbox's tables in a host's database.</summary>
public interface IBlackboxDatabase
{
    /// <summary>Shutdown's MassInsert into feedback (blackbox.dm:117), the time now.</summary>
    void SaveFeedback(string roundId, IReadOnlyList<FeedbackRow> rows);

    /// <summary>CheckPlayerCount's INSERT INTO legacy_population (blackbox.dm:48), the time now.</summary>
    void RecordPopulation(long playerCount, long adminCount, string roundId);

    /// <summary>ReportDeath's INSERT INTO death (blackbox.dm:338), the time of death now.</summary>
    void ReportDeath(DeathRow death);

    /// <summary>ReportCitation's INSERT INTO citation (blackbox.dm:372).</summary>
    void ReportCitation(CitationRow citation);

    /// <summary>The manifest's rows (ReportRoundstartManifest's MassInsert, blackbox.dm:435; ReportManifest's INSERT, :438).</summary>
    void ReportManifest(IReadOnlyList<ManifestRow> rows);
}

/// <summary>The world's blackbox database (none by default).</summary>
public static class BlackboxDatabaseSeam
{
    /// <summary>Installs the world's blackbox database (the host, before the boot; null removes it).</summary>
    public static void Install(World world, IBlackboxDatabase database)
    {
        ArgumentNullException.ThrowIfNull(world);
        world.GetExtension(static _ => new Holder()).Database = database;
    }

    /// <summary>The current world's blackbox database, or null.</summary>
    public static IBlackboxDatabase Current => World.CurrentOrNull?.GetExtension(static _ => new Holder()).Database;

    private sealed class Holder
    {
        internal IBlackboxDatabase Database;
    }
}
