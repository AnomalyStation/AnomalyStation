using System.Globalization;
using System.Linq;
using Microsoft.Data.Sqlite;
using Anomaly.Core.Tg;

namespace Anomaly.Server.Admin;

// The queries of tg's ban and unban panels (sql_ban_system.dm: create_ban, unban_panel, unban, reban, edit_ban, ban_log,
// can_place_additional_admin_ban) on the host's `ban` table, with tg's columns, conditions and order (rules 13). tg's
// `NOW() + INTERVAL n UNIT` is computed here from the host's clock; the table has no computer id columns (the port's clients have none).
public sealed partial class ServerDatabase
{
    // tg's `INTERVAL n UNIT` added to a time; null when the result is out of range (MySQL's NULL)
    private static string PlusInterval(DateTime t, double n, string interval)
    {
        try
        {
            return Time(interval switch
            {
                "SECOND" => t.AddSeconds(n),
                "HOUR" => t.AddHours(n),
                "DAY" => t.AddDays(n),
                "WEEK" => t.AddDays(n * 7),
                "MONTH" => t.AddMonths(checked((int)Math.Round(n))),
                "YEAR" => t.AddYears(checked((int)Math.Round(n))),
                _ => t.AddMinutes(n),
            });
        }
        catch (Exception e) when (e is ArgumentException or OverflowException)
        {
            return null;
        }
    }

    /// <inheritdoc cref="IAdminSql.BanPlayer"/>
    public BanPlayerRow BanPlayer(string ckey, long? banId)
        => Failed(() =>
        {
            using SqliteCommand c = Command("SELECT byond_key, ip, (SELECT bantime FROM ban WHERE id = $id) FROM player WHERE ckey = $ckey",
                ("$ckey", ckey), ("$id", banId));
            using SqliteDataReader r = c.ExecuteReader();
            if (!r.Read())
                return new BanPlayerRow(false, null, null, null);
            return new BanPlayerRow(true, r.IsDBNull(0) ? null : r.GetString(0), r.IsDBNull(1) ? null : r.GetString(1), r.IsDBNull(2) ? null : r.GetString(2));
        });

    /// <inheritdoc cref="IAdminSql.CreateBans"/>
    public bool CreateBans(BanNew ban, IReadOnlyList<string> roles)
        => Failed(() =>
        {
            DateTime now = _now();
            string expires = ban.Duration is double d ? PlusInterval(now, d, ban.Interval) : null;
            if (ban.Duration != null && expires == null)
                return false;
            using SqliteTransaction tx = _connection.BeginTransaction();
            foreach (string role in roles)
            {
                Execute("""
                    INSERT INTO ban (bantime, round_id, role, expiration_time, applies_to_admins, reason, ckey, ip, a_ckey, a_ip, who, adminwho)
                    VALUES ($now, $round, $role, $expires, $admins, $reason, $ckey, $ip, $a_ckey, $a_ip, $who, $adminwho)
                    """,
                    ("$now", Time(now)), ("$round", ban.RoundId), ("$role", role), ("$expires", expires), ("$admins", ban.AppliesToAdmins ? 1 : 0),
                    ("$reason", ban.Reason), ("$ckey", ban.Ckey), ("$ip", ban.Ip), ("$a_ckey", ban.AdminCkey), ("$a_ip", ban.AdminIp),
                    ("$who", ban.Who), ("$adminwho", ban.AdminWho));
            }
            tx.Commit();
            return true;
        });

    private const string BanSearchWhere = "($ckey IS NULL OR ckey = $ckey) AND ($a_ckey IS NULL OR a_ckey = $a_ckey) AND ($ip IS NULL OR ip = $ip)";

    /// <inheritdoc cref="IAdminSql.CountBans"/>
    public long? CountBans(BanSearch search)
        => Failed<long?>(() => (long)Scalar("SELECT COUNT(id) FROM ban WHERE " + BanSearchWhere,
            ("$ckey", search.Ckey), ("$a_ckey", search.AdminCkey), ("$ip", search.Ip)));

    /// <inheritdoc cref="IAdminSql.SearchBans"/>
    public List<BanPanelRow> SearchBans(BanSearch search, int skip, int take)
        => Failed(() =>
        {
            var rows = new List<BanPanelRow>();
            using SqliteCommand c = Command("""
                SELECT id, bantime, round_id, role, expiration_time,
                    CAST((julianday(expiration_time) - julianday(bantime)) * 1440 + 0.5 AS INTEGER),
                    expiration_time < $now, applies_to_admins, reason,
                    IFNULL((SELECT byond_key FROM player WHERE player.ckey = ban.ckey), ckey), ip,
                    IFNULL((SELECT byond_key FROM player WHERE player.ckey = ban.a_ckey), a_ckey),
                    edits IS NOT NULL, unbanned_datetime,
                    IFNULL((SELECT byond_key FROM player WHERE player.ckey = ban.unbanned_ckey), unbanned_ckey), unbanned_round_id
                FROM ban
                WHERE
                """ + " " + BanSearchWhere + " ORDER BY id DESC LIMIT $skip, $take",
                ("$ckey", search.Ckey), ("$a_ckey", search.AdminCkey), ("$ip", search.Ip), ("$now", Now()), ("$skip", skip), ("$take", take));
            using SqliteDataReader r = c.ExecuteReader();
            static string S(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : r.GetValue(i) is long l ? l.ToString(CultureInfo.InvariantCulture) : r.GetString(i);
            while (r.Read())
            {
                rows.Add(new BanPanelRow(r.GetInt64(0), S(r, 1), S(r, 2), S(r, 3), S(r, 4), r.IsDBNull(5) ? null : r.GetInt64(5),
                    !r.IsDBNull(6) && r.GetInt64(6) != 0, r.GetInt64(7) != 0, S(r, 8), S(r, 9), S(r, 10), S(r, 11), r.GetInt64(12) != 0,
                    S(r, 13), S(r, 14), S(r, 15)));
            }
            return rows;
        });

    /// <inheritdoc cref="IAdminSql.LiftBan"/>
    public bool LiftBan(long id, string adminCkey, string adminIp, string roundId, string changeMessage)
        => Failed(() =>
        {
            Execute("""
                UPDATE ban SET unbanned_datetime = $now, unbanned_ckey = $a_ckey, unbanned_ip = $a_ip, unbanned_round_id = $round,
                edits = IFNULL(edits, '') || $change WHERE id = $id
                """, ("$now", Now()), ("$a_ckey", adminCkey), ("$a_ip", adminIp), ("$round", roundId), ("$change", changeMessage), ("$id", id));
            return true;
        });

    /// <inheritdoc cref="IAdminSql.Reban"/>
    public bool Reban(long id, string changeMessage)
        => Failed(() =>
        {
            Execute("""
                UPDATE ban SET unbanned_datetime = NULL, unbanned_ckey = NULL, unbanned_ip = NULL, unbanned_round_id = NULL,
                edits = IFNULL(edits, '') || $change WHERE id = $id
                """, ("$change", changeMessage), ("$id", id));
            return true;
        });

    /// <inheritdoc cref="IAdminSql.EditBans"/>
    public bool EditBans(BanEdit edit)
        => Failed(() =>
        {
            string where;
            var args = new List<(string, object)>
            {
                ("$admins", edit.AppliesToAdmins ? 1 : 0), ("$reason", edit.Reason), ("$ckey", edit.Ckey), ("$ip", edit.Ip), ("$change", edit.ChangeMessage),
            };
            if (edit.Mirror)
            {
                where = "bantime = $bantime";
                args.Add(("$bantime", edit.MirrorBanTime ?? ""));
                if (edit.OldCkey != null) { where += " AND ckey = $old_ckey"; args.Add(("$old_ckey", edit.OldCkey)); }
                if (edit.OldIp != null) { where += " AND ip = $old_ip"; args.Add(("$old_ip", edit.OldIp)); }
            }
            else
            {
                where = "id = $id";
                args.Add(("$id", edit.Id));
            }
            using SqliteTransaction tx = _connection.BeginTransaction();
            // expiration_time = IF(:duration IS NULL, NULL, bantime + INTERVAL :duration UNIT), per row
            var times = new List<(long Id, string BanTime)>();
            using (SqliteCommand c = Command("SELECT id, bantime FROM ban WHERE " + where, args.ToArray()))
            using (SqliteDataReader r = c.ExecuteReader())
            {
                while (r.Read())
                    times.Add((r.GetInt64(0), r.GetString(1)));
            }
            foreach ((long id, string bantime) in times)
            {
                string expires = null;
                if (edit.Duration is double d)
                {
                    expires = PlusInterval(DateTime.ParseExact(bantime, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), d, edit.Interval);
                    if (expires == null)
                        return false;
                }
                Execute("""
                    UPDATE ban SET expiration_time = $expires, applies_to_admins = $admins, reason = $reason, ckey = $ckey, ip = $ip,
                    edits = IFNULL(edits, '') || $change WHERE id = $row
                    """, [.. args.Where(a => a.Item1 is "$admins" or "$reason" or "$ckey" or "$ip" or "$change"), ("$expires", expires), ("$row", id)]);
            }
            tx.Commit();
            return true;
        });

    /// <inheritdoc cref="IAdminSql.BanEdits"/>
    public string BanEdits(long id)
        => Failed(() => Scalar("SELECT edits FROM ban WHERE id = $id", ("$id", id)) as string);

    /// <inheritdoc cref="IAdminSql.AdminBanCount"/>
    public long? AdminBanCount(string adminCkey)
        => Failed<long?>(() => (long)Scalar("""
            SELECT COUNT(DISTINCT bantime) FROM ban WHERE a_ckey = $a_ckey AND applies_to_admins = 1 AND unbanned_datetime IS NULL
            AND (expiration_time IS NULL OR expiration_time > $now)
            """, ("$a_ckey", adminCkey), ("$now", Now())));
}
