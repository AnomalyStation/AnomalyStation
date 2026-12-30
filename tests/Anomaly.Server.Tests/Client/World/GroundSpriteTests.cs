using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;
using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Client.Interaction;
using Anomaly.Server.Tests.Protocol;

namespace Anomaly.Server.Tests.Client.World;

public class GroundSpriteTests
{
    private const string Vine = "/obj/structure/spacevine";
    private const string Card = "/obj/item/pai_card";
    private const string Bin = "/obj/item/paper_bin";

    private static PickShape Picture(string type, Raster image, double surface)
    {
        GroundSprite sprite = GroundSprite.For(type);
        double scale = PropKinds.IsItem(type) ? WorldScale.DefaultItemScale : 1;
        var picture = PickShape.FlatPicture(type == Vine ? 41 : 40, PickSurface.Billboard, 4, 3, 1, PickFixture.CentreOf(4), PickFixture.CentreOf(3),
            surface, SpriteRect.OfFlat(32, 32, 0, 0).Times(scale), image, 0, 0, 0f, sprite.Depth);
        picture.OnFloor = sprite.OnFloor;
        return picture;
    }

    [Theory]
    [InlineData(Vine, 0f)]
    [InlineData(Card, 0f)]
    [InlineData(Card, 0.89f)]
    [InlineData(Bin, 0f)]
    [InlineData(Bin, 0.89f)]
    public void Picture_edges_start_at_the_support_and_end_at_the_picked_top(string type, float support)
    {
        var image = Raster.Solid(32, 32, 0xFFFFFFFF);
        PickShape picture = Picture(type, image, support);
        double depth = GroundSprite.For(type).Depth;
        double east = PickFixture.CentreOf(4), north = PickFixture.CentreOf(3);
        PickRay down = PickFixture.RayTo(4, 3, east, north, support);
        Assert.True(picture.TryHit(down, 4, out _, out _, out _, out double up, out _, out _));
        Assert.Equal(support + depth, up, 5);
        bool Side(double height) => picture.TryHit(PickFixture.RayTo(3, 3, east, north, height, eye: height),
            4, out _, out _, out _, out _, out _, out _);
        Assert.True(Side(support + depth / 2));
        Assert.False(Side(support - 0.001));
        Assert.False(Side(support + depth + 0.001));
    }

    [Theory]
    [InlineData("/obj/structure/closet/body_bag")]
    [InlineData("/obj/structure/closet/body_bag/bluespace")]
    public void A_body_bag_lies_flat_by_itself_and_the_morgues_tray_stays_a_model(string bag)
    {
        Assert.True(GroundSprite.For(bag) is { Depth: > 0f, Bulky: true, OnFloor: false });
        Assert.False(StaticPropRule.IsCandidate(bag, hasPos: false));
        Assert.Equal(0f, GroundSprite.For("/obj/structure/closet").Depth);
        Assert.True(StaticPropRule.IsCandidate(GroundSprite.MorgueContentType, hasPos: false)); // the batch draws the sliding tray's model
    }

    [Theory]
    [InlineData("morgue_tray")]
    [InlineData("crematorium_tray")]
    [InlineData("station_bed")]
    public void A_bag_lies_along_its_tray_and_a_body_sliding_in_keeps_its_head_where_it_lay(string model)
    {
        const float yaw = 0.7f, quarter = MathF.PI / 2;
        Assert.Equal(PlayerSpritePose.HeadYaw(0, model, yaw) + quarter, PlayerSpritePose.BagYaw(model, yaw), 5);
        foreach (int angle in new[] { 90, 270 })
        {
            byte lying = (byte)(PostureBits.Lying | (angle / 90) << PostureBits.AngleShift);
            float turn = angle == 90 ? quarter : -quarter; // as its appearance's matrix gives it
            float difference = PlayerSpritePose.Yaw(lying, 0, model, yaw) - PlayerSpritePose.BagYaw(model, yaw, turn);
            Assert.Equal(0f, MathF.IEEERemainder(difference, MathF.Tau), 4);
        }
        Assert.Equal(0f, PlayerSpritePose.BagYaw(null, yaw)); // on the floor
    }

    [Theory]
    [InlineData(Card)]
    [InlineData(Bin)]
    public void A_visible_item_wins_at_the_tabletop_but_a_gap_exposes_the_table_and_never_the_vine_underneath(string type)
    {
        var world = new PickFixture();
        world.AddPiece(30, RenderKind.Table, 4, 3, 0);
        foreach (PickShape piece in world.Static[(4, 3, 1)])
            piece.Yields = true;
        var picker = new WorldPicker(world);
        PickRay down = PickFixture.RayTo(4, 3, PickFixture.CentreOf(4), PickFixture.CentreOf(3), 0);
        world.Moving.Add(Picture(Vine, Raster.Solid(32, 32, 0xFFFFFFFF), 0));
        Assert.Equal(30, picker.Pick(down, exclude: 1).Id);
        var image = Raster.Solid(32, 32, 0xFFFFFFFF);
        world.Moving.Add(Picture(type, image, WorldGeometry.TableTop));
        PickHit hit = picker.Pick(down, exclude: 1);
        Assert.Equal(40, hit.Id);
        Assert.Equal((double)WorldGeometry.TableTop + GroundSprite.For(type).Depth, hit.HitUp, 5);
        for (int x = 14; x <= 17; x++)
            for (int y = 14; y <= 17; y++)
                image.Set(x, y, 0);
        Assert.Equal(30, picker.Pick(down, exclude: 1).Id);
    }

    [Theory]
    [InlineData(Vine, 0.056f, false)]
    [InlineData("/obj/item/paper", 0.003f, true)]
    [InlineData("/obj/item/paper/guides/jobs/hydroponics", 0.003f, true)]
    [InlineData("/obj/item/paper/fluff/gateway", 0.003f, true)]
    [InlineData("/obj/item/paper/pamphlet/gateway", 0.003f, true)]
    [InlineData("/obj/item/clipboard", 0.013f, true)]
    [InlineData("/obj/item/folder/red", 0.006f, true)]
    [InlineData("/obj/item/folder/syndicate/blue", 0.006f, true)]
    [InlineData("/obj/item/newspaper", 0.005f, true)]
    [InlineData("/obj/item/disk/computer/medical", 0.012f, true)]
    [InlineData("/obj/item/disk/nuclear", 0.012f, true)]
    [InlineData("/obj/item/circuitboard/mecha/ripley/main", 0.016f, true)]
    [InlineData("/obj/item/circuitboard/aicore", 0.016f, true)]
    [InlineData("/obj/item/card/id", 0.004f, true)]
    [InlineData("/obj/item/card/id/advanced/gold", 0.004f, true)]
    [InlineData(Card, 0.018f, true)]
    [InlineData(Bin, 0.065f, true)]
    [InlineData(Bin + "/construction", 0.065f, true)]
    [InlineData(Bin + "/carbon", 0.065f, true)]
    public void The_entity_layer_owns_the_picture_at_spawn_and_after_motion(string type, float depth, bool restsOnFurniture)
    {
        Assert.False(StaticPropRule.IsCandidate(type, hasPos: false));
        Assert.False(StaticPropRule.IsCandidate(type, hasPos: true));
        Assert.Equal(restsOnFurniture, PropKinds.IsItem(type)); // the entity layer's TryRest gate
        Assert.Equal(restsOnFurniture, PropKinds.StandsOnTable(type));
        GroundSprite sprite = GroundSprite.For(type);
        Assert.Equal(!restsOnFurniture, sprite.OnFloor);
        Assert.Equal(depth, sprite.RestingDepth(WorldLookMode.Auto, false, false, false));
        Assert.Equal(depth, sprite.RestingDepth(WorldLookMode.Floor, false, false, false));
        Assert.Equal(0f, sprite.RestingDepth(WorldLookMode.Billboard, false, false, false));
    }

    [Theory]
    [InlineData(Card, true)]
    [InlineData(Bin, true)]
    [InlineData("/obj/item/flashlight/lamp", false)]
    public void Only_ground_sprites_defer_support_until_the_drawn_arc_lands(string type, bool defer)
    {
        var world = new ReplicaWorld();
        world.Apply(Msg.FlatMap(16, 16));
        var arc = new FlightArc(10, 3.75f, 3f, 1, 8f, 0.25f, 0f, -4f, 0f);
        world.Apply(Msg.Snapshot(10, 0, 0, new[] { type }, Msg.State(4, 0, 4, 3) with { Flight = arc }));
        world.Apply(Msg.Delta(11));
        FlightArc landing = FlightArc.Rest(12, 4.25f, 3f, 1, 0f);
        world.Apply(Msg.Delta(12, changed: new[] { new EntityChange { Id = 4, Mask = NetField.Flight, Flight = landing } }));
        Assert.True(world.TryGet(4, out ReplicaEntity entity));
        Assert.False(entity.IsThrown);
        Assert.Equal(landing, entity.State.Flight);
        Assert.Equal(arc, entity.FlightAt(11));

        var poses = new PoseSource(world, null);
        poses.BeginFrame(11, 1 / 60.0);
        Assert.True(poses.TryGetPose(entity, out RenderPose pose));
        Assert.Equal((4f, 3f), (pose.X, pose.Y)); // Directly over a tile centre, still in the air.
        Assert.True(pose.Rise > 0f);
        GroundSprite sprite = GroundSprite.For(entity.TypePath);
        GroundMotion motion = sprite.Motion(entity, 11);
        bool flying = motion == GroundMotion.Flight;
        Assert.Equal(defer, flying);
        Assert.Equal(!defer, sprite.CanUseSupport(entity.State, true, motion, out bool slot));
        Assert.Equal(!defer, slot);
        Assert.Equal(0f, sprite.RestingDepth(WorldLookMode.Auto, false, false, flying));
        Assert.Equal(0f, sprite.RestingDepth(WorldLookMode.Floor, false, false, flying));

        poses.BeginFrame(12, 1 / 60.0);
        Assert.True(poses.TryGetPose(entity, out pose));
        Assert.Equal(4.25f, pose.X);
        motion = sprite.Motion(entity, 12);
        flying = motion == GroundMotion.Flight;
        Assert.False(flying);
        Assert.True(sprite.CanUseSupport(entity.State, false, motion, out slot));
        Assert.True(slot);
        Assert.Equal(sprite.Depth, sprite.RestingDepth(WorldLookMode.Auto, false, false, flying));
    }

    [Theory]
    [InlineData("/obj/item/paper")]
    [InlineData("/obj/item/card/id/advanced")]
    [InlineData(Card)]
    [InlineData(Bin)]
    public void A_pulled_item_keeps_its_flat_picks_as_the_drawn_point_crosses_a_table_and_is_released(string type)
    {
        var world = new ReplicaWorld();
        world.Apply(Msg.FlatMap(16, 16));
        world.Apply(Msg.Snapshot(10, 0, 0, new[] { type, "/mob/living/carbon/human" },
            Msg.State(4, 0, 4, 3, glide: 8) with { Mount = 5 }, Msg.State(5, 1, 5, 3, glide: 8)));
        Assert.True(world.TryGet(4, out ReplicaEntity item));
        var poses = new PoseSource(world, null);
        var sprite = GroundSprite.For(type);
        var image = Raster.Solid(32, 32, 0xFFFFFFFF);
        var rect = SpriteRect.OfFlat(32, 32, 0, 0).Times(WorldScale.DefaultItemScale);

        float Frame(int tick, double dt, int expectedTile)
        {
            poses.BeginFrame(tick, dt);
            Assert.True(poses.TryGetPose(item, out RenderPose drawn));
            Assert.Null(poses.DrawnMount(item));
            int x = (int)MathF.Round(drawn.X);
            Assert.Equal(expectedTile, x);
            bool centred = MathF.Abs(drawn.X - x) < 0.02f;
            GroundMotion motion = sprite.Motion(item, tick);
            Assert.Equal(GroundMotion.None, motion);
            Assert.True(sprite.CanUseSupport(item.State, centred, motion, out bool slot));
            Assert.Equal(centred, slot);
            float depth = sprite.RestingDepth(WorldLookMode.Auto, false, false, motion == GroundMotion.Flight, item.State);
            Assert.Equal(sprite.Depth, depth);
            // A table on tile 5 raises the picture while the pick remains at its interpolated X.
            float support = x == 5 ? WorldGeometry.TableTop : 0f;
            double east = TileSpace.WorldX(drawn.X), north = -TileSpace.WorldZ(drawn.Y);
            var scene = new PickFixture();
            scene.AddPiece(30, RenderKind.Table, 5, 3, 0);
            scene.Moving.Add(PickShape.FlatPicture(item.Id, PickSurface.Billboard, x, 3, 1, east, north,
                support + GroundSettling.Contact, rect, image, 0, 0, depth: depth));
            PickHit hit = new WorldPicker(scene).Pick(new PickRay(east, north, 1.2, 1, 0, 0, -1, 4), exclude: 1);
            Assert.Equal(item.Id, hit.Id);
            Assert.Equal(x, hit.X);
            Assert.Equal(east, hit.HitEast, 5);
            Assert.Equal(support + GroundSettling.Contact + depth, hit.HitUp, 5);
            return drawn.X;
        }

        Assert.Equal(4f, Frame(10, 0.05, 4));
        world.Apply(Msg.Delta(11, changed: new[] { Msg.Move(4, 5, 3, 11), Msg.Move(5, 6, 3, 11) }));
        Assert.Equal(5, item.State.Mount);
        Assert.Equal(5, item.State.X);
        Assert.InRange(Frame(11, 0.1, 4), 4.02f, 4.49f);
        world.Apply(Msg.Delta(12));
        Assert.InRange(Frame(12, 0.1, 5), 4.51f, 4.98f);
        world.Apply(Msg.Delta(13, changed: new[] { new EntityChange { Id = 4, Mask = NetField.Mount, Mount = 0 } }));
        Assert.Equal(0, item.State.Mount);
        Assert.InRange(Frame(13, 0.05, 5), 4.51f, 4.98f);
        world.Apply(Msg.Delta(14));
        Assert.Equal(5f, Frame(14, 0.6, 5));
    }

    [Fact]
    public void Move_pulled_glides_a_folder_while_its_puller_stands_and_a_buckled_rider_remains_a_hosted_picture()
    {
        const string type = "/obj/item/folder/red";
        var world = new ReplicaWorld();
        world.Apply(Msg.FlatMap(16, 16));
        world.Apply(Msg.Snapshot(10, 0, 0, new[] { type, "/mob/living/carbon/human" },
            Msg.State(4, 0, 4, 3, glide: 8) with { Mount = 5 }, Msg.State(5, 1, 5, 3)));
        Assert.True(world.TryGet(4, out ReplicaEntity item));
        var poses = new PoseSource(world, null);
        poses.BeginFrame(10, 0.3);
        Assert.True(poses.TryGetPose(item, out _));
        var sprite = GroundSprite.For(type);
        world.Apply(Msg.Delta(11, changed: new[] { Msg.Move(4, 4, 4, 11) }));
        poses.BeginFrame(11, 0.05);
        Assert.True(poses.TryGetPose(item, out RenderPose drawn));
        Assert.Equal(4f, drawn.X);
        Assert.InRange(drawn.Y, 3.01f, 3.49f); // on its way, still over the tile it left
        Assert.True(sprite.CanUseSupport(item.State, false, sprite.Motion(item, 11), out bool slot));
        Assert.False(slot);
        Assert.Equal(sprite.Depth, sprite.RestingDepth(WorldLookMode.Auto, false, false, false, item.State));
        Assert.Equal(0f, sprite.RestingDepth(WorldLookMode.Auto, true, false, false, item.State));
        Assert.Equal(0f, sprite.RestingDepth(WorldLookMode.Auto, false, true, false, item.State));
        EntityState rider = item.State with { Posture = PostureBits.Encode(false, 0, buckled: true) };
        Assert.Equal(0f, sprite.RestingDepth(WorldLookMode.Auto, false, false, false, rider));
        Assert.False(sprite.CanUseSupport(rider, false, GroundMotion.None, out _));
        Assert.False(GroundSprite.For("/obj/item/flashlight/lamp").CanUseSupport(item.State, false, GroundMotion.None, out _));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(12f)]
    public void A_friction_slide_keeps_depth_and_uses_the_table_without_snapping_to_a_slot_until_landing(float lift)
    {
        var world = new ReplicaWorld();
        world.Apply(Msg.FlatMap(16, 16));
        var slide = new FlightArc(10, 4, 3, 1, lift, 0.25f, 0, 0, 0, RampTicks: 2);
        world.Apply(Msg.Snapshot(10, 0, 0, new[] { Card }, Msg.State(4, 0, 4, 3) with { Flight = slide }));
        Assert.True(world.TryGet(4, out ReplicaEntity item));
        var sprite = GroundSprite.For(Card);
        Assert.Equal(GroundMotion.Slide, sprite.Motion(item, 10));
        world.Apply(Msg.Delta(11));
        var rest = FlightArc.Rest(12, 4.25f, 3f, 1, lift);
        world.Apply(Msg.Delta(12, changed: new[] { new EntityChange { Id = 4, Mask = NetField.Flight, Flight = rest } }));
        foreach (int tick in new[] { 10, 11, 12 })
        {
            GroundMotion motion = sprite.Motion(item, tick);
            Assert.Equal(tick == 12 ? GroundMotion.None : GroundMotion.Slide, motion);
            Assert.True(sprite.CanUseSupport(item.State, tick == 10, motion, out bool slot));
            Assert.Equal(tick == 12, slot);
            Assert.Equal(sprite.Depth, sprite.RestingDepth(WorldLookMode.Auto, false, false, motion == GroundMotion.Flight, item.State));
        }
    }

    [Theory]
    [InlineData(Card, 0f, true)]
    [InlineData(Card, 12f, true)]
    [InlineData(Card, 4f, false)]
    [InlineData("/obj/item/wrench", 12f, true)]
    [InlineData("/obj/item/wrench", 4f, false)]
    [InlineData("/obj/item/wrench", 20f, false)]
    public void What_floats_at_a_height_of_its_own_lies_on_nothing(string type, float lift, bool rests)
    {
        EntityState state = Msg.State(4, 0, 4, 3) with { Flight = FlightArc.Rest(10, 4f, 3f, 1, lift) };
        Assert.Equal(rests, GroundSprite.For(type).CanUseSupport(state, true, GroundMotion.None, out bool slot));
        Assert.Equal(rests, slot);
    }

    [Theory]
    [InlineData(false, 0f)] // A level, frictionless arc can still be a throw in zero gravity.
    [InlineData(true, 25f)] // tg's thrown bit takes precedence.
    public void Throws_still_defer_depth_and_furniture(bool thrown, float ramp)
    {
        var world = new ReplicaWorld();
        world.Apply(Msg.FlatMap(16, 16));
        var arc = new FlightArc(10, 4, 3, 1, 0, 0.25f, 0, 0, 0, RampTicks: ramp);
        world.Apply(Msg.Snapshot(10, 0, 0, new[] { Card },
            Msg.State(4, 0, 4, 3, flagsOf: thrown ? EntityFlags.Thrown : EntityFlags.None) with { Flight = arc }));
        Assert.True(world.TryGet(4, out ReplicaEntity item));
        var sprite = GroundSprite.For(Card);
        GroundMotion motion = sprite.Motion(item, 10);
        Assert.Equal(GroundMotion.Flight, motion);
        Assert.False(sprite.CanUseSupport(item.State, true, motion, out bool slot));
        Assert.False(slot);
        Assert.Equal(0f, sprite.RestingDepth(WorldLookMode.Floor, false, false, motion == GroundMotion.Flight, item.State));
    }

    [Theory]
    [InlineData(Card)]
    [InlineData(Bin)]
    public void A_visual_shelf_or_flight_keeps_its_own_placement_until_the_item_rests(string type)
    {
        GroundSprite sprite = GroundSprite.For(type);
        Assert.Equal(0f, sprite.RestingDepth(WorldLookMode.Auto, visual: true, onSlot: false, inFlight: false));
        Assert.Equal(0f, sprite.RestingDepth(WorldLookMode.Auto, visual: false, onSlot: true, inFlight: false));
        Assert.Equal(0f, sprite.RestingDepth(WorldLookMode.Auto, visual: false, onSlot: false, inFlight: true));
        Assert.True(sprite.RestingDepth(WorldLookMode.Auto, false, false, false) > 0f);
    }

    [Theory]
    [InlineData("/obj/item/flashlight/lamp")]
    [InlineData("/obj/item/flashlight/lamp/green")]
    [InlineData("/obj/item/seeds/kudzu")]
    [InlineData("/obj/machinery/hydroponics")]
    [InlineData("/obj/item/kirbyplants/organic/applebush")]
    [InlineData("/obj/item/paperplane")]
    [InlineData("/obj/item/paper/crumpled/muddy")]
    [InlineData("/obj/item/paper/holy_writ")]
    [InlineData("/obj/item/paper/fluff/ruins/tram_syndicate/blueprints")]
    [InlineData("/obj/item/paper/pamphlet/ruin/originalcontent/treeside")]
    [InlineData("/obj/item/paper/ruins/derelict_sulaco/birthday")]
    [InlineData("/obj/item/paper/valentine")]
    [InlineData("/obj/item/folder/biscuit/confidential")]
    [InlineData("/obj/item/folderish")]
    [InlineData("/obj/item/diskette")]
    [InlineData("/obj/item/circuitboard_case")]
    [InlineData("/obj/item/card/id_holder")]
    [InlineData("/obj/item/card/emag")]
    [InlineData("/obj/item/aicard")]
    [InlineData("/obj/item/ai_module")]
    [InlineData("/obj/item/modular_computer/laptop")]
    [InlineData("/obj/item/radio/intercom")]
    [InlineData("/obj/item/photo")]
    [InlineData(Bin + "/triage")]
    [InlineData(Bin + "/triage/major")]
    [InlineData(Bin + "/bundlenatural")]
    [InlineData(Bin + "/carbon/other")]
    [InlineData(Bin + "/other")]
    [InlineData(Card + "/other")]
    [InlineData(Vine + "/other")]
    [InlineData(Vine + "s")]
    public void Other_props_keep_their_existing_static_route(string type)
    {
        Assert.Equal(0f, GroundSprite.For(type).Depth);
        Assert.True(StaticPropRule.IsCandidate(type, hasPos: false));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.89f)]
    public void Eight_folders_at_one_point_settle_in_stable_layer_order_with_pickable_caps_and_edges(float support)
    {
        var pile = new GroundSettling();
        float depth = GroundSprite.For("/obj/item/folder/red").Depth;
        var rect = SpriteRect.OfFlat(32, 32, 0, 0).Times(WorldScale.DefaultItemScale);
        var image = Raster.Solid(32, 32, 0xFFFFFFFF);
        GroundSettling.Offset[] Frame(IEnumerable<int> ids)
        {
            pile.Clear();
            foreach (int id in ids)
                pile.Add(id, (4, 3, 1), support, 0, 0, rect, image, depth, id == 10 ? 4f : 3f);
            return pile.Resolve().ToArray();
        }

        var ids = Enumerable.Range(10, 8);
        var offsets = Frame(ids);
        Assert.Equal(new long[] { 11, 12, 13, 14, 15, 16, 17, 10 }, offsets.Select(o => o.Id));
        Assert.Equal(offsets, Frame(ids.Reverse()));
        Assert.Equal(offsets[..7], Frame(ids.Skip(1)));
        Assert.Equal(offsets, Frame(ids));
        Assert.Equal(8, offsets.Select(o => o.East).Distinct().Count());
        Assert.Equal(8, offsets.Select(o => o.North).Distinct().Count());

        var world = new PickFixture();
        double east = PickFixture.CentreOf(4), north = PickFixture.CentreOf(3);
        for (int i = 0; i < offsets.Length; i++)
        {
            var placed = offsets[i];
            Assert.InRange(Math.Abs(placed.East), 0, 1.5 * rect.PixelSize);
            Assert.InRange(Math.Abs(placed.North), 0, 1.5 * rect.PixelSize);
            Assert.Equal(GroundSettling.Contact + i * (depth + GroundSettling.Contact), placed.Lift, 6);
            world.Moving.Add(PickShape.FlatPicture(placed.Id, PickSurface.Billboard, 4, 3, 1, east + placed.East,
                north + placed.North, support + placed.Lift, rect, image, 0, 0, depth: depth));
        }
        var picker = new WorldPicker(world);
        PickRay down = PickFixture.RayTo(4, 3, east, north, 0);
        PickHit top = picker.Pick(down, exclude: 1);
        Assert.Equal(10, top.Id);
        Assert.Equal((4, 3, 1), (top.X, top.Y, top.Z));
        Assert.Equal(support + offsets[^1].Lift + depth, top.HitUp, 5);
        world.Moving.Reverse();
        Assert.Equal(top.Id, picker.Pick(down, exclude: 1).Id);
        foreach (var placed in offsets)
        {
            double up = support + placed.Lift + depth / 2;
            PickHit side = picker.Pick(PickFixture.RayTo(3, 3, east, north + placed.North, up, eye: up), exclude: 1);
            Assert.Equal(placed.Id, side.Id);
            Assert.Equal(east + placed.East + rect.Left, side.HitEast, 5);
        }
    }

    [Fact]
    public void Mixed_edges_keep_the_sheet_above_the_device_and_excess_bins_only_add_a_bounded_lift()
    {
        var pile = new GroundSettling();
        var image = Raster.Solid(32, 32, 0xFFFFFFFF);
        var rect = SpriteRect.OfFlat(32, 32, 0, 0).Times(WorldScale.DefaultItemScale);
        void Add(int id, string type) => pile.Add(id, (4, 3, 1), 0, 0, 0, rect, image, GroundSprite.For(type).Depth, 3);
        Add(10, "/obj/item/paper");
        Add(11, Card);
        Add(12, Bin);
        var offsets = pile.Resolve();
        Assert.Equal(new long[] { 12, 11, 10 }, offsets.Select(o => o.Id));
        Assert.True(offsets[1].Lift > offsets[0].Lift + GroundSprite.For(Bin).Depth);
        Assert.True(offsets[2].Lift > offsets[1].Lift + GroundSprite.For(Card).Depth);
        pile.Clear();
        for (int i = 0; i < 200; i++)
            Add(100 + i, Bin);
        Add(10, "/obj/item/paper");
        offsets = pile.Resolve();
        for (int i = 1; i < 200; i++)
            Assert.True(offsets[i].Lift > offsets[i - 1].Lift);
        Assert.True(offsets[^1].Lift > offsets[^2].Lift + GroundSprite.For(Bin).Depth);
        Assert.True(offsets[^1].Lift + GroundSprite.For("/obj/item/paper").Depth < 0.1f);
    }

    [Fact]
    public void Trimmed_ID_cards_respect_scale_authored_offsets_tile_edges_and_appearance_changes()
    {
        const string type = "/obj/item/card/id/advanced";
        var looks = new WorldLooks();
        looks.Set("/obj/item/card/id", new WorldLook(Scale: 0.7f));
        var rect = SpriteRect.OfFlat(32, 32, 0, 0).Times(WorldScale.DefaultItemScale * looks.Find(type).Size);
        var pile = new GroundSettling();
        var card = Raster.Solid(32, 32, 0);
        for (int x = 12; x < 20; x++)
            for (int y = 14; y < 18; y++)
                card.Set(x, y, 0xFFFFFFFF);
        void Add(int id, float east, Raster image) => pile.Add(id, (4, 3, 1), 0f, east, -0.99f, rect, image, GroundSprite.For(type).Depth, 3);
        Add(10, -0.15f, card);
        Add(11, 0.15f, card);
        Add(12, 0.15f, Raster.Solid(32, 32, 0));
        var separate = pile.Resolve();
        Assert.Equal(2, separate.Count);
        Assert.All(separate, o =>
        {
            Assert.Equal((0f, 0f), (o.East, o.North));
            Assert.Equal(GroundSettling.Contact, o.Lift, 6);
        });
        pile.Clear();
        Add(10, -0.15f, Raster.Solid(32, 32, 0xFFFFFFFF));
        Add(11, 0.15f, card);
        var shifted = pile.Resolve()[1];
        Assert.True(shifted.Lift > GroundSettling.Contact);
        Assert.InRange(shifted.North - 0.99f, -1f, 1f);
        Assert.InRange(Math.Abs(shifted.East), 0, 1.5 * rect.PixelSize);
        pile.Clear();
        Add(11, 0.15f, card);
        Assert.Equal(new GroundSettling.Offset(11, 0, 0, GroundSettling.Contact), Assert.Single(pile.Resolve()));
    }

    [Fact]
    public void Floor_items_clear_only_local_layers_and_remain_pickable_over_a_high_static_decal()
    {
        var pile = new GroundSettling();
        var image = Raster.Solid(32, 32, 0xFFFFFFFF);
        var rect = SpriteRect.OfFlat(32, 32, 0, 0).Times(WorldScale.DefaultItemScale);
        float depth = GroundSprite.For("/obj/item/paper").Depth;
        var cell = (4, 3, 1);
        void Add(int id, float support) => pile.Add(id, cell, support, 0, 0, rect, image, depth, 3);
        Add(10, 0f);
        Add(11, 0.89f);
        float high = FloorLayers.LiftOf(31);
        var world = new PickFixture();
        double east = PickFixture.CentreOf(4), north = PickFixture.CentreOf(3);
        var placed = new Placed(30, PlacedKind.FloorDecal, default, 4, 3, 1, 0, 0, high, 0, 0, default, default, null);
        var decal = PickShape.FloorDecal(placed, east, north, new ComposedRaster { Image = image }, null, null);
        world.AddStatic(decal);
        Assert.Equal(decal.Up, GroundSettling.StaticDecalTop(placed, 255, 0), 6);
        Assert.Equal(0f, GroundSettling.StaticDecalTop(placed, 0, 0));
        Assert.Equal(0f, GroundSettling.StaticDecalTop(placed, 255, 1));
        Assert.Equal(0f, GroundSettling.StaticDecalTop(placed with { Kind = PlacedKind.Piece }, 255, 0));
        Assert.True(GroundSettling.Contact + GroundSprite.For(Vine).Depth > decal.Up);
        int reads = 0;
        var offsets = pile.Resolve(at =>
        {
            reads++;
            Assert.Equal(cell, at);
            return GroundSettling.StaticDecalTop(placed, 255, 0);
        });
        Assert.Equal(1, reads);
        Assert.Equal(decal.Up + GroundSettling.Contact, offsets[0].Lift, 6);
        Assert.Equal(GroundSettling.Contact, offsets[1].Lift);
        world.Moving.Add(PickShape.FlatPicture(10, PickSurface.Billboard, 4, 3, 1, east, north, offsets[0].Lift, rect, image, 0, 0, depth: depth));
        Assert.Equal(10, new WorldPicker(world).Pick(PickFixture.RayTo(4, 3, east, north, 0), exclude: 1).Id);

        pile.NoteFloor((5, 3, 1), 0.08f, image);
        pile.NoteFloor(cell, 0.08f, Raster.Solid(32, 32, 0));
        pile.NoteFloor(cell, 0.04f, image);
        pile.NoteFloor(cell, 0.02f, image);
        Assert.Equal(0.041f, pile.Resolve()[0].Lift, 6);
        Assert.Equal(GroundSettling.Contact, pile.Resolve()[1].Lift);
        pile.Clear(); // The decal is gone or hidden on the next frame.
        Add(10, 0f);
        Assert.Equal(GroundSettling.Contact, Assert.Single(pile.Resolve()).Lift);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_fading_floor_layer_returns_to_downward_picks_only_when_it_is_drawn(bool live)
    {
        var opaque = new AnimatedVars { Mask = AnimatedVar.Alpha, Alpha = 255 };
        var track = new AnimationTrack
        {
            StartTick = 100,
            Start = opaque with { Alpha = 0 },
            Steps = new[] { new AnimationStep(3, 0, 0, 0, opaque) },
        };
        var fadeIn = new EntityAnimation { Tracks = new[] { track } };
        var root = new AppearanceEntry();
        var image = Raster.Solid(32, 32, 0xFFFFFFFF);
        var full = SpriteRect.OfFlat(32, 32, 0, 0);
        var sheet = full.Times(WorldScale.DefaultItemScale);
        float depth = GroundSprite.For("/obj/item/paper").Depth;
        float high = FloorLayers.LiftOf(31);
        var placed = new Placed(30, PlacedKind.FloorDecal, default, 4, 3, 1, 0, 0, high, 0, 0, default, default, null);
        var down = new PickRay(PickFixture.CentreOf(4), PickFixture.CentreOf(3), 1.2, 1, 0, 0, -1, 4);
        var beside = down with { OriginEast = down.OriginEast + 0.75 };
        var pile = new GroundSettling();
        foreach (int tick in new[] { 100, 103, 106 })
        {
            AnimationPlayback.TryEvaluate(fadeIn, tick, 20, AnimatedBase.Of(root), out AnimatedLook look);
            float opacity = (float)Math.Min(look.Alpha, 1);
            var world = new PickFixture();
            pile.Clear();
            pile.Add(10, (4, 3, 1), 0, 0, 0, sheet, image, depth, 3);
            float decalTop = 0f;
            if (live)
            {
                if (GroundSettling.LayerVisible(root.Alpha, opacity))
                {
                    pile.NoteFloor((4, 3, 1), high, image);
                    PickShape layer = PickShape.FlatPicture(30, PickSurface.Billboard, 4, 3, 1,
                        down.OriginEast, down.OriginNorth, high, full, image, 0, 0);
                    layer.OnFloor = true;
                    layer.SpriteOpacity = opacity;
                    world.Moving.Add(layer);
                }
            }
            else
            {
                decalTop = GroundSettling.StaticDecalTop(placed, root.Alpha, 1f - opacity);
                if (decalTop > 0f)
                    world.AddStatic(PickShape.FloorDecal(placed, down.OriginEast, down.OriginNorth,
                        new ComposedRaster { Image = image }, null, root));
            }

            var picker = new WorldPicker(world);
            // The centre and the uncovered margin switch from bare turf to the decal as it appears.
            Assert.Equal(tick == 100 ? 0 : 30, picker.Pick(down, exclude: 1).Id);
            float lift = Assert.Single(pile.Resolve(_ => decalTop)).Lift;
            Assert.Equal(tick == 100 ? GroundSettling.Contact : high + (live ? 0 : 0.004f) + GroundSettling.Contact, lift, 6);
            var paper = PickShape.FlatPicture(10, PickSurface.Billboard, 4, 3, 1, down.OriginEast, down.OriginNorth,
                lift, sheet, image, 0, 0, depth: depth);
            world.Moving.Add(paper);
            Assert.Equal(10, picker.Pick(down, exclude: 1).Id);
            Assert.Equal(tick == 100 ? 0 : 30, picker.Pick(beside, exclude: 1).Id);
            world.Moving.Remove(paper);
            world.AddPiece(40, RenderKind.Table, 4, 3, 0);
            foreach (PickShape piece in world.Static[(4, 3, 1)])
                piece.Yields = piece.Surface == PickSurface.Piece;
            Assert.Equal(40, picker.Pick(down, exclude: 1).Id);
        }
    }

    [Fact]
    public void The_pAI_actor_is_still_a_mob_and_an_unknown_type_has_no_depth()
    {
        const string actor = "/mob/living/silicon/pai";
        Assert.False(StaticPropRule.IsCandidate(actor, hasPos: false));
        Assert.Equal(0f, GroundSprite.For(actor).Depth);
        Assert.Equal(0f, GroundSprite.For(null).Depth);
    }

    [Fact]
    public void The_nearest_tuned_mode_can_override_the_default_without_changing_entity_ownership()
    {
        var looks = new WorldLooks();
        const string type = Bin + "/carbon";
        GroundSprite sprite = GroundSprite.For(type);
        float Depth() => sprite.RestingDepth(looks.Find(type).Mode, false, false, false);
        looks.Set(Bin, new WorldLook(WorldLookMode.Billboard));
        Assert.Equal(0f, Depth());
        Assert.False(StaticPropRule.IsCandidate(type, hasPos: false));
        looks.Set(type, new WorldLook(WorldLookMode.Floor));
        Assert.Equal(sprite.Depth, Depth());
        looks.Set(type, default);
        Assert.Equal(0f, Depth());
        looks.Set(Bin, default);
        Assert.Equal(sprite.Depth, Depth());
    }
}
