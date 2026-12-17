using System.Net;
using System.Net.Sockets;
using Microsoft.Data.Sqlite;
using Anomaly.Core.Tg;

namespace Anomaly.Server.Admin;

// The queries of tg's permissions panel (permissionedit.dm) and of the admins' database load (admin_ranks.dm: load_admin_ranks,
// load_admins, sync_admins_with_db) on the host's admin, admin_ranks and admin_log tables, with tg's columns and conditions (rules 13).
public sealed partial class ServerDatabase
{
    // MySQL's INET_ATON: an IPv4 address as its number; anything else (IPv6, none) is 0, as the column is NOT NULL
    private static long InetAton(string ip)
    {
        if (!IPAddress.TryParse(ip, out IPAddress address))
            return 0;
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();
        if (address.AddressFamily != AddressFamily.InterNetwork)
            return 0;
        byte[] b = address.GetAddressBytes();
        return ((long)b[0] << 24) | ((long)b[1] << 16) | ((long)b[2] << 8) | b[3];
    }

    /// <inheritdoc cref="IAdminSql.Admins"/>
    public List<AdminRow> Admins()
        => Failed(() =>
        {
            var rows = new List<AdminRow>();
            using SqliteCommand c = Command("""
                SELECT ckey, IFNULL((SELECT byond_key FROM player WHERE player.ckey = admin.ckey), ckey), rank, feedback
                FROM admin ORDER BY rank
                """);
            using SqliteDataReader r = c.ExecuteReader();
            while (r.Read())
                rows.Add(new AdminRow(r.GetString(0), r.GetString(1), r.GetString(2), r.IsDBNull(3) ? null : r.GetString(3)));
            return rows;
        });

    /// <inheritdoc cref="IAdminSql.AdminRanks"/>
    public List<AdminRankRow> AdminRanks()
        => Failed(() =>
        {
            var rows = new List<AdminRankRow>();
            using SqliteCommand c = Command("SELECT rank, flags, exclude_flags, can_edit_flags FROM admin_ranks");
            using SqliteDataReader r = c.ExecuteReader();
            while (r.Read())
                rows.Add(new AdminRankRow(r.GetString(0), r.GetInt64(1), r.GetInt64(2), r.GetInt64(3)));
            return rows;
        });

    /// <inheritdoc cref="IAdminSql.AddAdmin"/>
    public bool AddAdmin(string ckey)
        => Failed(() => Execute("INSERT INTO admin (ckey, rank) VALUES ($ckey, 'NEW ADMIN')", ("$ckey", ckey)) == 1);

    /// <inheritdoc cref="IAdminSql.RemoveAdmin"/>
    public bool RemoveAdmin(string ckey)
        => Failed(() => Execute("DELETE FROM admin WHERE ckey = $ckey", ("$ckey", ckey)) >= 0);

    /// <inheritdoc cref="IAdminSql.SetAdminRank"/>
    public bool SetAdminRank(string ckey, string rank)
        => Failed(() => Execute("UPDATE admin SET rank = $rank WHERE ckey = $ckey", ("$rank", rank), ("$ckey", ckey)) >= 0);

    /// <inheritdoc cref="IAdminSql.AddAdminRank"/>
    public bool AddAdminRank(AdminRankRow rank)
        => Failed(() => Execute("INSERT INTO admin_ranks (rank, flags, exclude_flags, can_edit_flags) VALUES ($rank, $flags, $exclude, $edit)",
            ("$rank", rank.Rank), ("$flags", rank.Flags), ("$exclude", rank.ExcludeFlags), ("$edit", rank.CanEditFlags)) == 1);

    /// <inheritdoc cref="IAdminSql.RemoveAdminRank"/>
    public bool RemoveAdminRank(string rank)
        => Failed(() => Execute("DELETE FROM admin_ranks WHERE rank = $rank", ("$rank", rank)) >= 0);

    /// <inheritdoc cref="IAdminSql.SetAdminRankFlags"/>
    public bool SetAdminRankFlags(string rank, string column, long flags)
    {
        // the column is a name in the statement, never a value: only the table's three
        if (column is not ("flags" or "exclude_flags" or "can_edit_flags"))
            return false;
        return Failed(() => Execute("UPDATE admin_ranks SET " + column + " = $flags WHERE rank = $rank", ("$flags", flags), ("$rank", rank)) >= 0);
    }

    /// <inheritdoc cref="IAdminSql.LogAdminChange"/>
    public bool LogAdminChange(string roundId, string adminCkey, string adminIp, string operation, string target, string log)
        => Failed(() => Execute("""
            INSERT INTO admin_log (datetime, round_id, adminckey, adminip, operation, target, log)
            VALUES ($now, $round, $admin, $ip, $operation, $target, $log)
            """, ("$now", Now()), ("$round", long.TryParse(roundId, out long round) ? round : null), ("$admin", adminCkey ?? ""),
            ("$ip", InetAton(adminIp)), ("$operation", operation), ("$target", target ?? ""), ("$log", log ?? "")) == 1);

    // tg's `target LIKE CONCAT('%',:target,'%') AND adminckey LIKE CONCAT('%',:adminckey,'%') AND (:operation IS NULL OR operation = :operation)`
    private const string AdminLogWhere = """
        target LIKE '%' || $target || '%' AND adminckey LIKE '%' || $admin || '%' AND ($operation IS NULL OR operation = $operation)
        """;

    /// <inheritdoc cref="IAdminSql.CountAdminLogs"/>
    public long? CountAdminLogs(AdminLogSearch search)
        => Failed<long?>(() => (long)Scalar("SELECT COUNT(id) FROM admin_log WHERE " + AdminLogWhere,
            ("$target", search.Target ?? ""), ("$admin", search.AdminCkey ?? ""), ("$operation", search.Operation)));

    /// <inheritdoc cref="IAdminSql.SearchAdminLogs"/>
    public List<AdminLogRow> SearchAdminLogs(AdminLogSearch search, int skip, int take)
        => Failed(() =>
        {
            var rows = new List<AdminLogRow>();
            using SqliteCommand c = Command("""
                SELECT datetime, round_id, IFNULL((SELECT byond_key FROM player WHERE player.ckey = admin_log.adminckey), adminckey), operation,
                    IFNULL((SELECT byond_key FROM player WHERE player.ckey = admin_log.target), target), log
                FROM admin_log WHERE
                """ + " " + AdminLogWhere + " ORDER BY datetime DESC, id DESC LIMIT $skip, $take",
                ("$target", search.Target ?? ""), ("$admin", search.AdminCkey ?? ""), ("$operation", search.Operation), ("$skip", skip), ("$take", take));
            using SqliteDataReader r = c.ExecuteReader();
            while (r.Read())
                rows.Add(new AdminLogRow(r.GetString(0), r.IsDBNull(1) ? null : r.GetInt64(1).ToString(System.Globalization.CultureInfo.InvariantCulture),
                    r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5)));
            return rows;
        });

    /// <inheritdoc cref="IAdminSql.SyncAdmins"/>
    public bool SyncAdmins(IReadOnlyList<AdminRankRow> ranks, IReadOnlyList<(string Ckey, string Rank)> admins)
        => Failed(() =>
        {
            using SqliteTransaction t = _connection.BeginTransaction();
            foreach (AdminRankRow rank in ranks)
                Execute("""
                    INSERT INTO admin_ranks (rank, flags, exclude_flags, can_edit_flags) VALUES ($rank, $flags, $exclude, $edit)
                    ON CONFLICT(rank) DO UPDATE SET flags = excluded.flags, exclude_flags = excluded.exclude_flags, can_edit_flags = excluded.can_edit_flags
                    """, ("$rank", rank.Rank), ("$flags", rank.Flags), ("$exclude", rank.ExcludeFlags), ("$edit", rank.CanEditFlags));
            foreach ((string ckey, string rank) in admins)
                Execute("INSERT INTO admin (ckey, rank) VALUES ($ckey, $rank) ON CONFLICT(ckey) DO UPDATE SET rank = excluded.rank",
                    ("$ckey", ckey), ("$rank", rank));
            Execute("UPDATE player SET lastadminrank = (SELECT rank FROM admin WHERE admin.ckey = player.ckey) WHERE ckey IN (SELECT ckey FROM admin)");
            t.Commit();
            return true;
        });

    /// <inheritdoc cref="IAdminSql.SetLastAdminRank"/>
    public bool SetLastAdminRank(string ckey, string rank)
        => Failed(() => Execute("UPDATE player SET lastadminrank = $rank WHERE ckey = $ckey", ("$rank", rank), ("$ckey", ckey)) >= 0);
}
