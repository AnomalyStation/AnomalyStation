using System.IO;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tests.Tools;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Round;

/// <summary>
/// tg's job configuration (configuration.dm's validate_job_config, entries/jobs.dm's load_jobs_from_config, datums/job_configs/): with
/// LOAD_JOBS_FROM_TXT a host's config/jobconfig.toml sets each listed job's positions, playtime, account and character age and, for
/// the heads, the human authority; a commented key keeps the codebase default. Without the TOML the legacy jobs.txt sets the positions.
/// </summary>
public class JobConfigTests
{
    private const string HostToml = """
        [MEDICAL_DOCTOR]
        "Total Positions" = 0
        "Spawn Positions" = 0
        "Playtime Requirements" = 90
        "Required Account Age" = 3

        [CAPTAIN]
        "Human Authority Whitelist Setting" = "NON_HUMANS_ALLOWED"
        "Required Character Age" = 30
        "# Total Positions" = 5

        [HEAD_OF_SECURITY]
        "Human Authority Whitelist Setting" = "ALIENS_ONLY"
        "Required Character Age" = 0

        [COOK]
        "Required Character Age" = 99
        """;

    private static AudioRoom Room(ulong seed, params (string Name, string Text)[] files) => new(9, 9, seed: seed, configure: w =>
    {
        IDmFileSystem fs = DmWorldState.Of(w).Files;
        fs.WriteText("config/config.txt", "FORBID_STATION_TRAITS\nLOAD_JOBS_FROM_TXT\n");
        foreach ((string name, string text) in files)
            fs.WriteText("config/" + name, text);
    });

    private static T Job<T>(AudioRoom r) where T : datum_job => r.In(() => (T)SSjob.get_job_type(typeof(T)));

    [Fact]
    public void The_seven_config_types_are_live()
    {
        foreach (Type type in typeof(datum_job_config_type).Assembly.GetTypes().Where(t => typeof(datum_job_config_type).IsAssignableFrom(t)))
            Assert.False(Attribute.IsDefined(type, typeof(DmInertAttribute), inherit: false), type.Name + " is inert");
    }

    [Fact]
    public void A_hosts_toml_sets_the_listed_jobs_and_wins_over_jobs_txt()
    {
        AudioRoom r = Room(19340, ("jobconfig.toml", HostToml), ("jobs.txt", "Medical Doctor=7,7\nCook=0,0\n"));
        Assert.Equal(0f, r.In(() => SSjob.legacy_mode));

        var doctor = Job<datum_job_doctor>(r);
        Assert.Equal((0f, 0f, 90f, 3f), r.In(() => (doctor.total_positions, doctor.spawn_positions, doctor.exp_requirements, doctor.minimal_player_age)));

        var captain = Job<datum_job_captain>(r);
        Assert.Equal(JOB_AUTHORITY_NON_HUMANS_ALLOWED, r.In(() => captain.human_authority));
        Assert.Equal(30f, r.In(() => Dm.num(captain.required_character_age)));
        Assert.Equal(1f, r.In(() => captain.total_positions)); // the commented key keeps tg's one captain

        // an unknown authority is refused; a character age of 0 opts out (null)
        var hos = Job<datum_job_head_of_security>(r);
        Assert.Equal(JOB_AUTHORITY_HUMANS_ONLY, r.In(() => hos.human_authority));
        Assert.Null(r.In(() => hos.required_character_age));

        // an age past AGE_MAX is logged and the default stays; jobs.txt's Cook=0,0 is not read
        var cook = Job<datum_job_cook>(r);
        Assert.Equal((2f, 2f), r.In(() => (cook.total_positions, cook.spawn_positions)));
        Assert.Null(r.In(() => cook.required_character_age));
        Assert.Equal(0f, r.In(() => Dm.num(SSjob.job_config_datum_singletons[JOB_CONFIG_REQUIRED_CHARACTER_AGE] is datum_job_config_type_required_character_age age ? age.get_current_value(cook) : null)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_human_authority_entry_is_only_for_the_heads()
    {
        AudioRoom r = Room(19341, ("jobs.txt", ""));
        var authority = r.In(() => (datum_job_config_type)SSjob.job_config_datum_singletons[JOB_CONFIG_HUMAN_AUTHORITY]);
        Assert.True(r.In(() => Dm.truthy(authority.validate_entry(SSjob.get_job_type(typeof(datum_job_captain)) as datum_job))));
        Assert.False(r.In(() => Dm.truthy(authority.validate_entry(SSjob.get_job_type(typeof(datum_job_cook)) as datum_job))));
        var positions = r.In(() => (datum_job_config_type)SSjob.job_config_datum_singletons[JOB_CONFIG_TOTAL_POSITIONS]);
        Assert.True(r.In(() => Dm.truthy(positions.validate_entry(SSjob.get_job_type(typeof(datum_job_cook)) as datum_job))));
        Assert.False(r.In(() => Dm.truthy(positions.set_current_value(SSjob.get_job_type(typeof(datum_job_cook)) as datum_job, "many"))));
    }

    [Fact]
    public void Without_the_toml_the_legacy_jobs_txt_sets_the_positions()
    {
        AudioRoom r = Room(19342, ("jobs.txt", "Medical Doctor=0,0\nCook=4,3\n"));
        Assert.Equal(1f, r.In(() => SSjob.legacy_mode));
        var doctor = Job<datum_job_doctor>(r);
        Assert.Equal((0f, 0f), r.In(() => (doctor.total_positions, doctor.spawn_positions)));
        var cook = Job<datum_job_cook>(r);
        Assert.Equal((4f, 3f), r.In(() => (cook.total_positions, cook.spawn_positions)));
        var captain = Job<datum_job_captain>(r);
        Assert.Equal(180f, r.In(() => captain.exp_requirements)); // the TOML-only settings keep their defaults
    }

    [Fact]
    public void Tgs_shipped_toml_comments_every_key_so_it_changes_nothing()
    {
        if (TgClone.Root == null)
            return;
        string tgToml = File.ReadAllText(Path.Combine(TgClone.Root, "config", "jobconfig.toml"));
        AudioRoom r = Room(19343, ("jobconfig.toml", tgToml), ("jobs.txt", "Cook=0,0\n"));
        Assert.Equal(0f, r.In(() => SSjob.legacy_mode));
        var cook = Job<datum_job_cook>(r);
        Assert.Equal((2f, 2f), r.In(() => (cook.total_positions, cook.spawn_positions)));
        var captain = Job<datum_job_captain>(r);
        Assert.Equal((180f, 14f), r.In(() => (captain.exp_requirements, captain.minimal_player_age)));
    }
}
