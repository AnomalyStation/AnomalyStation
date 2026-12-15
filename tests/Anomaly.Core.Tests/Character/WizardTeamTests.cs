using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Character;

/// <summary>
/// The wizard's last pieces (antagonists/wizard/): the wizard team's round-end report (wizard.dm:450), the minion's "Serve" objective
/// (wizard.dm:68), the Academy's teacher (wizard.dm:382), the roman outfit's helmet pick (artefact.dm:308), the teleport rod's flux
/// flash and the flux status's particles (teleport_rod.dm:129, :171, :181) and the empty shuffle event (shuffle.dm:1).
/// </summary>
public class WizardTeamTests
{
    [Fact]
    public void The_academy_teacher_gets_its_spells_exile_implant_and_objective_and_its_team_report_lists_the_minions()
    {
        var r = new AudioRoom(11, 9, seed: 19484);
        var bob = r.Join(4, 4, "Bob");
        var carl = r.Join(6, 4, "Carl");
        r.Step(Second);
        datum_antagonist_wizard_academy teacher = null;
        datum_antagonist_wizard_minion minion = null;
        datum_team_wizard team = null;
        async DmTask Go()
        {
            teacher = await bob.mind.add_antag_datum(typeof(datum_antagonist_wizard_academy)) as datum_antagonist_wizard_academy;
            team = Dm.@new<datum_team_wizard>(bob.mind);
            team.master_wizard = teacher;
            minion = await carl.mind.add_antag_datum(typeof(datum_antagonist_wizard_minion), team) as datum_antagonist_wizard_minion;
        }
        r.In(() => Waiting.Detach(Go()));
        r.Step(4);
        Assert.False(InertSeam.IsInertType(typeof(datum_antagonist_wizard_academy)));
        Assert.False(InertSeam.IsInertType(typeof(datum_antagonist_wizard_minion)));
        Assert.False(InertSeam.IsInertType(typeof(datum_team_wizard)));
        r.In(() =>
        {
            Assert.NotNull(Dm.locate_type(typeof(datum_action_cooldown_spell_jaunt_ethereal_jaunt), bob.actions));
            Assert.NotNull(Dm.locate_type(typeof(datum_action_cooldown_spell_aoe_magic_missile), bob.actions));
            Assert.NotNull(Dm.locate_type(typeof(datum_action_cooldown_spell_pointed_projectile_fireball), bob.actions));
            Assert.NotNull(Dm.locate_type(typeof(obj_item_implant_exile), bob.implants));
            Assert.Single(Dm.each(teacher.objectives));
            Assert.Equal("Protect Wizard Academy from the intruders", ((datum_objective)teacher.objectives[1]).explanation_text);
            Assert.Same(locate(4, 4, 1), get_turf(bob));

            Assert.Same(team, minion.get_team());
            Assert.Equal(Dm.text("Serve []", bob.mind), ((datum_objective)minion.objectives[1]).explanation_text);

            string report = (string)team.roundend_report();
            Assert.StartsWith("<div class='panel redborder'>", report);
            Assert.Contains($"Wizards/witches of {bob.mind.name} team were:", report);
            string minions = report[report.IndexOf($"{bob.mind.name} apprentices and minions were:", StringComparison.Ordinal)..];
            Assert.Contains(Dm.str(carl.mind.key), minions);
            Assert.DoesNotContain(Dm.str(bob.mind.key), minions);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_roman_outfit_picks_either_helmet()
    {
        var r = new AudioRoom(7, 7, seed: 19485);
        r.In(() =>
        {
            var heads = new HashSet<object>();
            for (int i = 0; i < 20; i++)
            {
                var outfit = Dm.@new<datum_outfit_roman>();
                Waiting.NoSleep(outfit.pre_equip(null, TRUE));
                heads.Add(outfit.head);
            }
            Assert.Equal(new HashSet<object> { typeof(obj_item_clothing_head_helmet_roman), typeof(obj_item_clothing_head_helmet_roman_legionnaire) }, heads);
        });
        Assert.False(InertSeam.IsInertType(typeof(datum_outfit_roman)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_flux_flash_copies_the_direction_and_fades_and_the_flux_status_wears_its_particles()
    {
        var r = new AudioRoom(9, 7, seed: 19486);
        var bob = r.Dummy(4, 4);
        r.In(() =>
        {
            var flash = Dm.@new<obj_effect_temp_visual_teleport_flux>(locate(5, 4, 1), EAST);
            Assert.Equal(EAST, Dm.num(flash.dir));
            Assert.IsType<particles_teleport_flux>(flash.particles);
            Assert.True(Dm.length(flash.filters) > 0);
            Assert.Equal(0f, Dm.num(flash.alpha)); // fading out over its duration
            Assert.False(InertSeam.IsInertType(typeof(obj_effect_temp_visual_teleport_flux)));

            Waiting.NoSleep(bob.apply_status_effect(typeof(datum_status_effect_teleport_flux)));
            var flux = (datum_status_effect)bob.has_status_effect(typeof(datum_status_effect_teleport_flux));
            Assert.NotNull(flux.particle_effect);
            Assert.IsType<particles_teleport_flux>(flux.particle_effect.particles);
            Assert.Equal(50f, Dm.num(flux.particle_effect.alpha)); // set to 200, then animated down to 50 over the flux (the server holds the end value)
            var holder = flux.particle_effect;
            Waiting.NoSleep(bob.apply_status_effect(typeof(datum_status_effect_teleport_flux))); // refreshed: the same particles again
            Assert.Same(holder, flux.particle_effect);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_empty_shuffle_event_is_live()
        => Assert.False(InertSeam.IsInertType(typeof(datum_round_event_wizard_shuffle)));
}
