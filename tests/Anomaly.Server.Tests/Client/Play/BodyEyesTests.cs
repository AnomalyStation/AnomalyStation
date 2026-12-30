using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Client.Render;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>D346: a possessed body that is not a human's sees from its picture's height; a human keeps D157's standing eye.</summary>
public class BodyEyesTests
{
    private static float Settle(CameraLayer layer, bool lying)
    {
        float up = 0f;
        for (int i = 0; i < 240; i++)
            up = layer.Update(1.0 / 120, lying, 0f, false).Up;
        return up;
    }

    [Fact]
    public void A_human_keeps_the_standing_eye_whatever_it_wears_and_a_monkey_sees_lower()
    {
        Assert.Null(BodyEyes.For("/mob/living/carbon/human", 1.45f));
        Assert.Null(BodyEyes.For("/mob/living/carbon/human", 1.75f)); // a tall hat
        Assert.Equal(0.9f * BodyEyes.EyeShare, BodyEyes.For("/mob/living/carbon/human/species/monkey", 0.9f).Value, 4);
        Assert.Null(BodyEyes.For("/mob/dead/observer", 1.4f));
        Assert.Null(BodyEyes.For("/mob/living/basic/pet/dog/corgi", 0f)); // no picture measured
    }

    [Fact]
    public void A_dwarf_sees_from_the_standing_eye_scaled_by_his_body_whatever_his_hair()
    {
        // tg's dwarf height cuts 5 of the human's 29 rows (the Gnome filters): the eye is 24/29 of the standing eye, about 1.08 m, whether
        // the picture's top is a bald head (1.2 m), Bedhead, an afro or a tall hat
        float expected = CameraLayer.StandingEye * 24 / 29;
        foreach (float top in new[] { 1.2f, 1.3f, 1.4f, 1.45f, 1.7f })
            Assert.Equal(expected, BodyEyes.For("/mob/living/carbon/human", top, heightCut: 5).Value, 4);
        Assert.InRange(expected, 1.05f, 1.1f);
        // tg's shortest human height (Cut_Torso 1, Cut_Legs 1) a little lower; no height filter: the standing eye option, whatever the hair
        Assert.Equal(CameraLayer.StandingEye * 27 / 29, BodyEyes.For("/mob/living/carbon/human", 1.4f, heightCut: 2).Value, 4);
        Assert.Null(BodyEyes.For("/mob/living/carbon/human", 1.2f));
        Assert.Null(BodyEyes.For("/mob/living/carbon/human", 1.75f));
        // a dwarf with tg's dwarfism (DV931: 10 rows cut), bald, 19 rows tall: 19/29 of the standing eye
        Assert.Equal(CameraLayer.StandingEye * 19 / 29, BodyEyes.For("/mob/living/carbon/human", 0.95f, heightCut: 10).Value, 4);
        Assert.Equal(CameraLayer.StandingEye * 19 / 29, BodyEyes.For("/mob/living/carbon/human", 1.3f, heightCut: 10).Value, 4);
        // a monkey's own height filters do not make it a short human: it keeps the small body's rule
        Assert.Equal(0.9f * BodyEyes.EyeShare, BodyEyes.For("/mob/living/carbon/human/species/monkey", 0.9f, heightCut: 6).Value, 4);
    }

    [Theory]
    [InlineData(0.6f, 0.6f, 0.53f)] // a corgi
    [InlineData(1.45f, 1.5f, 1.3f)] // a human
    [InlineData(1.75f, 1.5f, 1.3f)] // in a tall hat
    [InlineData(2.4f, 1.8f, 1.85f)] // a creature taller than the walls
    public void On_a_table_or_a_higher_structure_a_body_ends_under_the_ceiling_and_its_eye_stays_in_it(float top, float tall, float eye)
    {
        foreach (float height in new[] { WorldScale.TableTop, 1.3f, 1.95f })
        {
            (float fit, float sink) = BodyEyes.CeilingFit(top, tall, height, stands: true, covered: true);
            Assert.InRange(fit, 0.01f, 1f);
            float drawn = height - sink + top * fit;
            Assert.True(drawn <= Math.Max(WorldScale.WallHeight, height + BodyEyes.MinRoom) + 1e-4f);
            Assert.True(fit == 1f && sink == 0f || drawn >= WorldScale.WallHeight - 1e-4f, "it fills the room up to the ceiling");
            float at = eye + BodyEyes.RiseOn(height - sink, eye, fit, covered: true);
            Assert.True(at <= WorldScale.WallHeight - BodyEyes.UnderCeiling + 1e-4f);
            // in the open it keeps its height and its eye rises as much as its feet
            Assert.Equal((1f, 0f), BodyEyes.CeilingFit(top, tall, height, stands: true, covered: false));
            Assert.Equal(height, BodyEyes.RiseOn(height, eye, 1f, covered: false), 4);
        }
        Assert.Equal((1f, 0f), BodyEyes.CeilingFit(top, tall, 0f, stands: true, covered: true)); // on the floor
    }

    [Theory]
    [InlineData(1.45f)]
    [InlineData(1.6f)] // the hair of a tall one, a helmet
    [InlineData(1.75f)] // a tall hat
    public void One_who_flies_up_to_the_ceiling_is_drawn_whole(float top)
    {
        const float tall = 1.5f;
        float room = WorldScale.WallHeight - tall; // its feet get no higher
        for (float feet = 0f; feet <= room; feet += 0.01f)
            foreach (bool stands in new[] { false, true }) // (one who steps over something low as well)
            {
                (float fit, float sink) = BodyEyes.CeilingFit(top, tall, feet, stands, covered: true);
                Assert.Equal(1f, fit);
                Assert.InRange(sink, 0f, Math.Max(0f, top - tall) + 1e-4f);
                Assert.True(feet - sink >= 0f && feet - sink + top <= Math.Max(WorldScale.WallHeight, top) + 1e-4f);
            }
        // somebody else moves it higher than it could get by itself (a throw's arc): whole all the same
        Assert.Equal(1f, BodyEyes.CeilingFit(top, tall, 1.2f, stands: false, covered: true).Share);
        // from there up onto a crate it is pressed little by little, without a jump of its picture's feet or head
        (float Share, float Sink) last = BodyEyes.CeilingFit(top, tall, room, true, true);
        for (float feet = room; feet < 1.5f; feet += 0.01f)
        {
            (float Share, float Sink) now = BodyEyes.CeilingFit(top, tall, feet, true, true);
            Assert.InRange(now.Share, last.Share - 0.015f, last.Share + 1e-4f);
            Assert.InRange(now.Sink, last.Sink - 0.012f, last.Sink + 1e-4f);
            last = now;
        }
        Assert.InRange(last.Share, 0.48f / top, 0.52f / top); // from the crate to the ceiling
    }

    [Theory]
    [InlineData(0.5f, 0.65f, 0.65f)]
    [InlineData(1.25f, 1.625f, 1.625f)]
    [InlineData(2f, 2.6f, 1.85f)] // under a ceiling the eye stays in the room
    public void Who_is_made_larger_or_smaller_sees_from_as_much_higher_or_lower(float size, float open, float covered)
    {
        const string human = "/mob/living/carbon/human", corgi = "/mob/living/basic/pet/dog/corgi";
        Assert.Equal(open, BodyEyes.For(human, 1.45f * size, covered: false, size: size).Value, 4);
        Assert.Equal(covered, BodyEyes.For(human, 1.45f * size, covered: true, size: size).Value, 4);
        Assert.Equal(open * 24 / 29, BodyEyes.For(human, 1.2f * size, covered: false, heightCut: 5, size: size).Value, 4); // a dwarf
        Assert.Equal(1.2f * size * BodyEyes.EyeShare, BodyEyes.For(corgi, 1.2f * size, covered: false, size: size).Value, 4);
    }

    [Fact]
    public void A_corgi_and_a_mouse_see_from_their_height()
    {
        float corgi = BodyEyes.For("/mob/living/basic/pet/dog/corgi", 0.7f).Value;
        Assert.Equal(0.7f * BodyEyes.EyeShare, corgi, 4);
        Assert.Equal(corgi, BodyEyes.For("/mob/living/basic/pet/dog/corgi", 0.7f, covered: false).Value, 4); // a small body: the same outdoors
        Assert.Equal(BodyEyes.MinEye, BodyEyes.For("/mob/living/basic/mouse", 0.1f).Value, 4);
    }

    [Fact]
    public void A_creature_taller_than_the_walls_sees_from_its_height_in_the_open_and_stays_under_a_ceiling()
    {
        const string drake = "/mob/living/simple_animal/hostile/megafauna/dragon";
        float tall = WorldScale.WallHeight + 1.5f; // a 3.5 m picture at the default 2 m walls
        Assert.Equal(tall * BodyEyes.EyeShare, BodyEyes.For(drake, tall, covered: false).Value, 4);
        Assert.True(BodyEyes.For(drake, tall, covered: false).Value > WorldScale.WallHeight);
        Assert.Equal(WorldScale.WallHeight - BodyEyes.UnderCeiling, BodyEyes.For(drake, tall, covered: true).Value, 4);
        Assert.Equal(BodyEyes.MaxEye, BodyEyes.For(drake, 50f, covered: false).Value, 4); // a picture made absurd by an effect
    }

    [Fact]
    public void What_is_drawn_over_a_body_does_not_count_to_its_height()
    {
        // a cyborg 28 rows tall; typing puts a bubble over its head, which made the picture taller and the camera rise
        var body = new Raster(32, 32);
        for (int row = 4; row < 32; row++)
            body.Set(16, row, 0xFFFFFFFF);
        var library = new IconLibrary(new MemoryIconFiles());
        library.Register("borg.dmi", new FakeIcon().State("robot", 1, 1, body));
        library.Register("talk.dmi", new FakeIcon().Solid("robot0", 0xFFFFFFFF));
        var tables = new TestTables();
        var compositor = new AppearanceCompositor(library);
        TableRef bubble = tables.Add("talk.dmi", "robot0", e => e.PixelZ = 20);
        TableRef quiet = tables.Add("borg.dmi", "robot"), typing = tables.Add("borg.dmi", "robot", e => e.Overlays.Add(bubble));
        int Body(TableRef look)
        {
            Assert.True(compositor.TryCompose(tables, look, ByondDir.South, 0, out ComposedRaster picture));
            return picture.Image.Height - picture.OriginY - compositor.RowsOverRoot(tables, look, picture).Value;
        }
        Assert.Equal(28, Body(quiet));
        Assert.Equal(28, Body(typing));
        // a body made of overlays (a monkey's limbs) has no picture of its own: its body mask measures it
        TableRef limbs = tables.Add(null, null, e => e.Overlays.Add(quiet));
        Assert.True(compositor.TryCompose(tables, limbs, ByondDir.South, 0, out ComposedRaster made));
        Assert.Null(compositor.RowsOverRoot(tables, limbs, made));
    }

    [Fact]
    public void The_camera_layer_eases_to_the_body_eye_and_lies_lower_still()
    {
        var layer = new CameraLayer { BodyEye = 0.6f };
        layer.Reset(false);
        Assert.Equal(0.6f, Settle(layer, false), 3);
        Assert.Equal(BodyEyes.Lying(0.6f), Settle(layer, true), 3);
        Assert.True(BodyEyes.Lying(0.6f) < 0.6f);
        layer.BodyEye = null; // back in the human body
        Assert.Equal(CameraLayer.StandingEye, Settle(layer, false), 3);
    }
}
