// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/separatist/nation_creation.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/separatist/nation_creation.dm:15
public static partial class GlobalProcs
{
    // tg: code/modules/antagonists/separatist/nation_creation.dm:15
    public static async DmTask create_separatist_nation(object department = null, float announcement = FALSE, float dangerous = FALSE, float notify_admins = TRUE)
    {
        var jobs_to_revolt = Dm.list();
        var citizens = Dm.list();
        var independent_departments = Dm.list();
        var team_datums = Dm.list();
        foreach (var separatist in Dm.each<datum_antagonist_separatist>(GLOB.antagonists))
        {
            // DEVIATION(DV1368): an assistant has no departments list; its department is the one it names for the preferences
            Dm.combine(independent_departments, separatist.owner?.assigned_role?.departments_list?[1] ?? separatist.owner?.assigned_role?.department_for_prefs);
            Dm.combine(team_datums, separatist.nation);
        }
        if (department == null)
        {
            department = pick(Dm.sub(Dm.list(typeof(datum_job_department_assistant), typeof(datum_job_department_medical),
                typeof(datum_job_department_engineering), typeof(datum_job_department_science), typeof(datum_job_department_cargo),
                typeof(datum_job_department_service), typeof(datum_job_department_security)), independent_departments) as DmList);
            if (department == null)
            {
                if (Dm.truthy(notify_admins))
                    message_admins("Department Revolt could not create a nation, as all the departments are independent! You have created nations, you madman!");
                throw Dm.CRASH("Department Revolt could not create a nation, as all the departments are independent", "code/modules/antagonists/separatist/nation_creation.dm", 34);
            }
        }
        var dept = (datum_job_department)SSjob.get_department_type(department);
        // DEVIATION(DV1368): SSjob files the assistants under the undefined department (job.dm:180), so tg's pick of the assistants
        // runtimes on a null department here; their department takes the joinable jobs that name it for the preferences
        if (dept == null)
        {
            dept = (datum_job_department)Dm.@new((Type)department);
            foreach (var job in Dm.each<datum_job>(SSjob.joinable_occupations))
                if (job.department_for_prefs == (Type)department)
                    Dm.append(ref dept.department_jobs, job);
        }
        foreach (var job in Dm.each<datum_job>(dept.department_jobs))
            if (Dm.length(job.departments_list) <= 1 || Dm.eq(job.departments_list[1], dept.type))
                jobs_to_revolt.Add(job.title);
        var nation = Dm.@new<datum_team_nation>(null, jobs_to_revolt, dept);
        nation.name = dept.generate_nation_name();
        nation.generate_nation_objectives(dangerous, team_datums.len > 0 ? pick(team_datums) as datum_team_nation : null);
        foreach (var citizen in Dm.each<mob_living>(GLOB.player_list))
        {
            if (citizen.mind == null || !Dm.@in(citizen.mind.assigned_role.title, jobs_to_revolt))
                continue;
            citizens.Add(citizen);
            await citizen.mind.add_antag_datum(typeof(datum_antagonist_separatist), nation);
            await nation.add_member(citizen.mind);
            citizen.log_message(Dm.text("was made into a separatist, long live []!", nation.name), LOG_ATTACK, color: "red");
        }
        if (citizens.len == 0)
        {
            qdel(nation);
            if (Dm.truthy(notify_admins))
                message_admins(Dm.text("The nation of [] did not have enough potential members to be created.", nation.name));
            return;
        }
        if (Dm.truthy(notify_admins))
            message_admins(Dm.text("The nation of [] has been formed. Affected jobs are []. Any new crewmembers with these jobs will join the secession.", nation.name, english_list(jobs_to_revolt)));
        if (Dm.truthy(announcement))
            priority_announce(dept is datum_job_department_assistant ? I18n.T("The assistants of the station have risen to form the new independent state of []!", nation.name)
                : I18n.T("The new independent state of [] has formed from the ashes of the [] department!", nation.name, dept.department_name),
                I18n.T("Secession from []", GLOB.station_name), has_important_message: TRUE);
    }
}
