using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg;

/// <summary>Pet Day's pet designer (pet_designer.dm): the finished pet comes in its carrier, in the player's hands.</summary>
public class PetDesignerTests
{
    [Fact]
    public void The_customized_pet_comes_named_in_a_carrier_in_the_players_hands()
    {
        var r = new AudioRoom(9, 9, seed: 19140);
        r.Step(20); // a second of ticks
        var bob = r.Join(4, 4, "Bob");
        r.In(() =>
        {
            var customization = Dm.@new<datum_pet_customization>(bob.client);
            Assert.Same(customization, GLOB.customized_pets[REF(bob.client)]);
            customization.selected_path = typeof(mob_living_basic_pet_cat);
            customization.custom_name = "Whiskers";
            customization.pet_carrier = "Red";
            customization.pet_gender = "female";

            Waiting.NoSleep(customization.create_pet(bob, bob.client));

            var carrier = Dm.each<object>(bob.held_items).OfType<obj_item_pet_carrier>().Single();
            var pet = Assert.IsType<mob_living_basic_pet_cat>(Assert.Single(Dm.each<object>(carrier.occupants)));
            Assert.Equal("Whiskers", pet.name);
            Assert.Equal("female", pet.gender);
            Assert.Null(GLOB.customized_pets[REF(bob.client)]); // used up
        });
    }

    // The carrier comes closed: the menu's one entry opens it and puts the pet on the tile the player aims at; a locked one offers nothing.
    [Fact]
    public void Release_pet_lets_the_pet_out_of_the_carrier_where_the_player_aims()
    {
        (AudioRoom r, mob_living_carbon_human bob, obj_item_pet_carrier carrier, mob_living pet) = PetDay(19141);
        r.In(() =>
        {
            carrier.locked = 1;
            Assert.DoesNotContain(RadialExtras.Of(bob, carrier), e => e.Kind == RadialExtra.Release);
            carrier.locked = 0;
            Assert.Contains((RadialExtra.Release, "Release pet"), RadialExtras.Of(bob, carrier));
        });
        r.Command(() => RadialExtras.Pick(bob.client, carrier, "Release pet"));
        r.Step(2);
        r.In(() =>
        {
            Assert.Same(locate(5, 4, 1), pet.loc);
            Assert.True(Dm.truthy(carrier.open));
            Assert.Equal(0, Dm.length(carrier.occupants));
            Assert.True(Dm.truthy(bob.is_holding(carrier)));
            Assert.DoesNotContain(RadialExtras.Of(bob, carrier), e => e.Kind == RadialExtra.Release);
        });
        r.AssertNoRuntimes();
    }

    // The Tab inventory's drag from the hand onto the floor: a closed carrier is dropped with its pet, an open one lets it out and stays held.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_carrier_dragged_from_the_hand_onto_the_floor_unloads_only_when_open(bool open)
    {
        (AudioRoom r, mob_living_carbon_human bob, obj_item_pet_carrier carrier, mob_living pet) = PetDay(19142);
        r.In(() => carrier.open = open ? 1 : 0);
        r.Command(() => CarriedStorages.Move(bob.client, carrier.dm_id, MoveTarget.Floor, 0, 0));
        r.Step(2);
        r.In(() =>
        {
            Assert.Equal(open, Dm.truthy(bob.is_holding(carrier)));
            Assert.Same(open ? locate(5, 4, 1) : carrier, pet.loc);
        });
        r.AssertNoRuntimes();
    }

    // Bob with his finished pet in its closed carrier in his hands, aiming at the floor tile east of him
    private static (AudioRoom R, mob_living_carbon_human Bob, obj_item_pet_carrier Carrier, mob_living Pet) PetDay(ulong seed)
    {
        var r = new AudioRoom(9, 9, seed: seed);
        r.Step(20);
        var bob = r.Join(4, 4, "Bob");
        r.Step(20);
        obj_item_pet_carrier carrier = null;
        r.In(() =>
        {
            var customization = Dm.@new<datum_pet_customization>(bob.client);
            customization.selected_path = typeof(mob_living_basic_pet_cat);
            Waiting.NoSleep(customization.create_pet(bob, bob.client));
            carrier = Dm.each<object>(bob.held_items).OfType<obj_item_pet_carrier>().Single();
            ClientSeam.Hover(bob.client, locate(5, 4, 1) as turf);
        });
        return (r, bob, carrier, r.In(() => carrier.occupants[1] as mob_living));
    }

    [Fact]
    public void The_window_data_lists_the_species_their_pets_and_the_carriers()
    {
        var r = new AudioRoom(9, 9, seed: 19140);
        r.Step(20);
        var bob = r.Join(4, 4, "Bob");
        r.In(() =>
        {
            var customization = Dm.@new<datum_pet_customization>(bob.client);
            string json = Dm.json_encode(Waiting.NoSleep(customization.ui_data(bob)));
            Assert.Contains("\"pet_types\":[\"Dog\",\"Cat\",\"Fox\",\"Vermin\",\"Bird\"]", json);
            Assert.Contains("{\"pet_specie\":\"Dog\",\"pet_name\":\"corgi\"", json);
            Assert.Contains("{\"carrier_color\":\"Blue\"", json);
        });
    }
}
