using Microsoft.Data.Sqlite;
using Anomaly.Core.Tg;

namespace Anomaly.Server.Admin;

// The blackbox's tables (controllers/subsystem/blackbox.dm): tg's queries with tg's columns; the server's address is 0 as in the other
// tables (the port has no world.internet_address), its port this database's; a world built without a map config (a test room) has no
// map name and writes ''. A write that fails is dropped, as tg's failed query.
public sealed partial class ServerDatabase : IBlackboxDatabase
{
    private static long? RoundNumber(string roundId) => long.TryParse(roundId, out long round) ? round : null;

    // tg's smallint and int columns take a number rounded
    private static long Whole(float value) => (long)MathF.Round(value, MidpointRounding.AwayFromZero);

    /// <inheritdoc/>
    public void SaveFeedback(string roundId, IReadOnlyList<FeedbackRow> rows)
    {
        // MassInsert with ignore_errors: a row that fails is skipped, the others are written
        string now = Now();
        using SqliteTransaction tx = _connection.BeginTransaction();
        foreach (FeedbackRow row in rows)
            Failed(() => Execute("INSERT INTO feedback (datetime, round_id, key_name, key_type, version, json) VALUES ($now, $round, $key, $type, $version, $json)",
                ("$now", now), ("$round", RoundNumber(roundId)), ("$key", row.KeyName), ("$type", row.KeyType), ("$version", row.Version), ("$json", row.Json)));
        tx.Commit();
    }

    /// <inheritdoc/>
    public void RecordPopulation(long playerCount, long adminCount, string roundId)
        => Failed(() => Execute("""
            INSERT INTO legacy_population (playercount, admincount, time, server_ip, server_port, round_id)
            VALUES ($players, $admins, $now, 0, $port, $round)
            """, ("$players", playerCount), ("$admins", adminCount), ("$now", Now()), ("$port", Port), ("$round", RoundNumber(roundId))));

    /// <inheritdoc/>
    public void ReportDeath(DeathRow d)
        => Failed(() => Execute("""
            INSERT INTO death (pod, x_coord, y_coord, z_coord, mapname, server_ip, server_port, round_id, tod, job, special, name, byondkey, laname, lakey,
                bruteloss, fireloss, brainloss, oxyloss, toxloss, staminaloss, last_words, suicide)
            VALUES ($pod, $x, $y, $z, IFNULL($map, ''), 0, $port, $round, $now, $job, $special, $name, $key, $laname, $lakey, $brute, $fire, $brain, $oxy, $tox, $stamina,
                $last_words, $suicide)
            """, ("$pod", d.Pod), ("$x", Whole(d.X)), ("$y", Whole(d.Y)), ("$z", Whole(d.Z)), ("$map", d.MapName), ("$port", Port), ("$round", RoundNumber(d.RoundId)),
            ("$now", Now()), ("$job", d.Job), ("$special", d.Special), ("$name", d.Name), ("$key", d.Key), ("$laname", d.LastAttackerName),
            ("$lakey", d.LastAttackerKey), ("$brute", Whole(d.Brute)), ("$fire", Whole(d.Fire)), ("$brain", Whole(d.Brain)), ("$oxy", Whole(d.Oxy)),
            ("$tox", Whole(d.Tox)), ("$stamina", Whole(d.Stamina)), ("$last_words", d.LastWords), ("$suicide", d.Suicide ? 1 : 0)));

    /// <inheritdoc/>
    public void ReportCitation(CitationRow c)
        // tg's ON DUPLICATE KEY UPDATE paid = paid + VALUES(paid), crime = IF(VALUES(crime) IS NOT NULL, ...), crime_desc likewise; a new row
        // without a crime (a payment's or an edit's report of a citation never written) breaks crime's NOT NULL and fails, as tg's
        => Failed(() => Execute("""
            INSERT INTO citation (server_ip, server_port, round_id, citation, action, sender, sender_ic, recipient, crime, crime_desc, fine, paid, timestamp)
            VALUES (0, $port, $round, $citation, $action, IFNULL($sender, ''), IFNULL($sender_ic, ''), IFNULL($recipient, ''), $crime, $desc, $fine, $paid, $now)
            ON CONFLICT (round_id, server_ip, server_port, citation) DO UPDATE SET
                paid = paid + excluded.paid,
                crime = IFNULL($crime, crime),
                crime_desc = IFNULL($desc, crime_desc)
            """, ("$port", Port), ("$round", RoundNumber(c.RoundId)), ("$citation", c.Citation), ("$action", c.Action), ("$sender", c.Sender),
            ("$sender_ic", c.SenderIc), ("$recipient", c.Recipient), ("$crime", c.Crime), ("$desc", c.CrimeDescription), ("$fine", Whole(c.Fine)),
            ("$paid", Whole(c.Paid)), ("$now", Now())));

    /// <inheritdoc/>
    public void ReportManifest(IReadOnlyList<ManifestRow> rows)
    {
        using SqliteTransaction tx = _connection.BeginTransaction();
        foreach (ManifestRow m in rows)
            Failed(() => Execute("""
                INSERT INTO manifest (server_ip, server_port, round_id, ckey, character_name, job, special, latejoin)
                VALUES (0, $port, $round, $ckey, $name, $job, $special, $latejoin)
                """, ("$port", Port), ("$round", RoundNumber(m.RoundId)), ("$ckey", m.Ckey), ("$name", m.CharacterName), ("$job", m.Job),
                ("$special", m.Special), ("$latejoin", m.Latejoin ? 1 : 0)));
        tx.Commit();
    }
}
