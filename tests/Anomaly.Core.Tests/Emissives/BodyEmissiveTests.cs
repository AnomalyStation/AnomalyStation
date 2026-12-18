using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Emissives;

/// <summary>
/// The emissive overlays of bodies, organs and worn things: a limb blocks the light behind it, the eyes glow or block, the
/// hazard vest's stripes and the ethereal's tunic carry their emissive twin on the worn appearance.
/// </summary>
public class BodyEmissiveTests
{
    private static float[] Matrix(object color) => Dm.each(color as DmList).Select(Dm.num).ToArray();

    private static float[] Row(float r, float g, float b, float a) =>
        new float[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, a, r, g, b, 0 };

    private static List<image> OnEmissivePlane(object list) =>
        Dm.each(list as DmList).OfType<image>().Where(i => i.plane == EMISSIVE_PLANE).ToList();

    [Fact]
    public void ALimbBlocksTheLightBehindItAndItsAuxiliaryHand()
    {
        var r = new AudioRoom(6, 6, seed: 21060);
        var bob = r.Dummy(2, 2);
        r.In(() =>
        {
            var arm = (obj_item_bodypart)bob.get_bodypart(BODY_ZONE_R_ARM);
            var all = Dm.each(Waiting.NoSleep(arm.get_limb_icon(FALSE)) as DmList).OfType<image>().ToList();
            var blockers = all.Where(i => i.plane == EMISSIVE_PLANE).ToList();
            Assert.Equal(2, blockers.Count); // the arm and its hand
            Assert.All(blockers, b => Assert.Equal(Row(0, 0, 0, 1), Matrix(b.color)));

            // a dropped limb faces south, blocker included (_bodyparts.dm:1389)
            var dropped = Dm.each(Waiting.NoSleep(arm.get_limb_icon(TRUE)) as DmList).OfType<image>().Where(i => i.plane == EMISSIVE_PLANE).ToList();
            Assert.Equal(2, dropped.Count);
            Assert.All(dropped, b => Assert.Equal(SOUTH, b.dir));
        });
        Assert.Empty(r.Room.RuntimeText);
    }

    [Fact]
    public void EyesGlowWhenLuminescentAndBlockOtherwise()
    {
        var r = new AudioRoom(6, 6, seed: 21061);
        r.In(() =>
        {
            var eyes = Dm.@new<obj_item_organ_eyes>();
            var left = (mutable_appearance)mutable_appearance("icons/mob/human/human_face.dmi", "eyes_l");
            var right = (mutable_appearance)mutable_appearance("icons/mob/human/human_face.dmi", "eyes_r");

            var plain = OnEmissivePlane(eyes.get_emissive_overlays(left, right, eyes));
            Assert.Equal(2, plain.Count);
            Assert.All(plain, b => Assert.Equal(Row(0, 0, 0, 1), Matrix(b.color)));

            eyes.add_organ_trait(TRAIT_LUMINESCENT_EYES);
            var bloom = OnEmissivePlane(eyes.get_emissive_overlays(left, right, eyes));
            Assert.Equal(2, bloom.Count);
            Assert.All(bloom, b => Assert.Equal(Row(1, 0, 0, 1), Matrix(b.color)));
        });
    }

    [Fact]
    public void WornStripesAndGlowsTakeTheirEmissiveTwinButNotInHand()
    {
        var r = new AudioRoom(6, 6, seed: 21062);
        r.In(() =>
        {
            var spot = locate(2, 2, 1);
            string file = "icons/mob/clothing/suits/utility.dmi";
            var vest = Dm.@new<obj_item_clothing_suit_hazardvest>(spot);
            var standing = (mutable_appearance)mutable_appearance(file, vest.icon_state);

            var worn = OnEmissivePlane(vest.worn_overlays(standing, FALSE, file));
            var stripe = Assert.Single(worn, i => i.icon_state == vest.icon_state + "-emissive");
            Assert.Equal(Row(0, 0, 1, 1), Matrix(stripe.color)); // specular
            Assert.Single(worn, i => i.icon_state == vest.icon_state); // the item's own blocker (carbon_update_icons.dm:360)

            var held = OnEmissivePlane(vest.worn_overlays(standing, TRUE, file));
            Assert.DoesNotContain(held, i => i.icon_state.EndsWith("-emissive"));

            var tunic = Dm.@new<obj_item_clothing_under_ethereal_tunic>(spot);
            var tunicWorn = OnEmissivePlane(tunic.worn_overlays((mutable_appearance)mutable_appearance("i.dmi", "eth_tunic"), FALSE, "i.dmi"));
            Assert.Contains(tunicWorn, i => i.icon_state == "eth_tunic_emissive" && Matrix(i.color).SequenceEqual(Row(1, 0, 0, 1)));

            var fireSuit = Dm.@new<obj_item_clothing_suit_utility_fire>(spot);
            var cerulean = OnEmissivePlane(fireSuit.worn_overlays((mutable_appearance)mutable_appearance(file, fireSuit.icon_state), FALSE, file, BODYSHAPE_CERULEAN));
            Assert.Contains(cerulean, i => i.icon_state.EndsWith("-emissive") && Convert.ToString(i.icon).Contains("cerulean_suit"));
        });
    }

    [Fact]
    public void AFireOverlayGlowsAndAHandcuffBlocks()
    {
        var r = new AudioRoom(6, 6, seed: 21063);
        var bob = r.Dummy(2, 2);
        r.In(() =>
        {
            var fire = (mutable_appearance)mutable_appearance("icons/mob/effects/onfire.dmi", "fire", -1);
            var glow = (mutable_appearance)bob.make_fire_emissive(fire);
            Assert.Equal(EMISSIVE_PLANE, glow.plane);
            Assert.Equal("fire", glow.icon_state);

            var cuffs = Dm.@new<obj_item_restraints_handcuffs>(locate(2, 2, 1));
            bob.handcuffed = cuffs;
            bob.update_worn_handcuffs();
            var overlay = (mutable_appearance)((DmList)bob.overlays_standing)[HANDCUFF_LAYER];
            Assert.Single(OnEmissivePlane(overlay.overlays));
        });
        Assert.Empty(r.Room.RuntimeText);
    }
}
