using Anomaly.Client.Shared.Tgui;
using Anomaly.Client.Shared.Tgui.Interfaces;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Tgui;

/// <summary>
/// The Quirks page's customization popup (tg's QuirkPopper: a Floating under the cog that a click opens, its right edge on the cog's) and the
/// iconned dropdowns it holds (FeatureIconnedDropdownInput: a choice's picture before its name), without the engine.
/// </summary>
public class PreferencesQuirkPopperTests
{
    private const string Json = "{\"window\":0,\"active_slot\":1,\"character_profiles\":[\"Bob\",null],\"name_to_use\":\"real_name\",\"selected_quirks\":[\"Prosthetic Limb\"],"
        + "\"default_quirk_balance\":0,\"species_disallowed_quirks\":[],"
        + "\"constant_data\":{\"quirks\":{\"max_positive_quirks\":6,\"points_enabled\":false,\"quirk_blacklist\":[],\"quirk_info\":{\"Prosthetic Limb\":{\"name\":\"Prosthetic Limb\","
        + "\"icon\":\"fa-wheelchair\",\"description\":\"One of your limbs is a prosthetic.\",\"value\":-3,\"customizable\":1,\"customization_options\":[\"chipped\"]}}},"
        + "\"chipped\":{\"choices\":[\"a\",\"b\"],\"display_names\":{\"a\":\"Alpha\",\"b\":\"Beta\"},\"icons\":{\"a\":[\"icons/obj/a.dmi\",\"alpha\"]}}},"
        + "\"character_preferences\":{\"misc\":{\"gender\":\"male\"},\"manually_rendered_features\":{\"chipped\":\"a\"}}}";

    private static UiNode Render(TguiLocalState local)
    {
        var context = new TguiContext(1, "PreferencesMenu", "PreferencesMenu", 2, UiValue.FromJson(Json), (_, _) => { }, local);
        return PreferencesMenu.Render(context);
    }

    [Fact]
    public void A_selected_customizable_quirk_floats_its_options_under_the_cog_on_a_click()
    {
        var local = new TguiLocalState();
        local.Set("page", "Quirks and Personality");
        UiNode popper = Render(local).Walk().Single(n => n.Kind == UiKind.Floating && n.Key == "quirkPopper:Prosthetic Limb");
        Assert.True(popper.ClickOpen);
        Assert.False(popper.Open);
        Assert.Equal("cog", popper.Children.Single().Icon);

        popper.OnOpenChange(true); // the player's click on the cog
        popper = Render(local).Walk().Single(n => n.Kind == UiKind.Floating && n.Key == "quirkPopper:Prosthetic Limb");
        Assert.True(popper.Open);
        Assert.True(popper.Children.Single().Selected);
        Assert.Contains(popper.Content().Walk(), n => n.Kind == UiKind.LabeledItem && n.Key == "chipped");
        Assert.DoesNotContain(popper.Content().Walk(), n => n.Scrollable); // the popup is as tall as its content, and a scrolled box has no height of its own
    }

    [Fact]
    public void An_iconned_dropdown_gives_each_choice_with_an_icon_its_picture()
    {
        var local = new TguiLocalState();
        local.Set("page", "Quirks and Personality");
        local.Set("quirkCustomize:Prosthetic Limb", true);
        UiNode popper = Render(local).Walk().Single(n => n.Kind == UiKind.Floating);
        UiNode dropdown = popper.Content().Walk().Single(n => n.Kind == UiKind.Dropdown && n.Key == "chipped");
        Assert.Equal(new[] { "Alpha", "Beta" }, dropdown.Options);
        Assert.Equal(("icons/obj/a.dmi", "alpha"), dropdown.OptionIcons[0]);
        Assert.Null(dropdown.OptionIcons[1]);
    }
}
