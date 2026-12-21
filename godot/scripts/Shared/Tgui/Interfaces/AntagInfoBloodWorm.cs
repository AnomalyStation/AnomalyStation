using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoBloodWorm.tsx: the blood worm's info window
// (/datum/antagonist/blood_worm's ui_name, fed the objectives and the team's blood and reproduction totals by ui_static_data,
// blood_worm_antag.dm:94). Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoBloodWorm
{
    private static readonly (string Label, string Text)[] Powers =
    {
        ("Breathless", "You don't need to breathe. This extends to your hosts as well."),
        ("Blood Consumption", "You can grow by using Leech Blood or Invade Corpse to consume blood, but synthetic blood, such as from monkeys, has a limit. You can see blood levels at a glance using your HUD, and examining targets yields advanced information on their blood."),
        ("Growth Stages", "You can track your growth in your status tab. Once you're fully grown, you can incubate in a cocoon to reach the next growth stage. Reaching juvenile lets you spit blood, and adults are extremely strong."),
        ("Ventcrawling", "Hatchlings can ventcrawl. Once you grow up, you lose the ability to ventcrawl, becoming reliant on doorcrawling, breaking doors and ID access to move around. Secure a good spot or a host before maturing to a juvenile."),
        ("Doorcrawling", "Hatchlings and juveniles can slide under doors, but adults can't, becoming entirely reliant on breaking doors and ID access to move around. Secure a really good spot or a host before maturing to an adult."),
        ("Reproduction", "Once you enter your final stage of growth as an adult, you can reproduce to create 3 new hatchlings, in exchange for reverting into one yourself."),
        ("Parasitism", "You have the supernatural ability to turn into blood upon command. This allows you to enter a corpse, taking it as your host."),
        ("Regeneration", "You slowly heal over time, taking roughly 5 minutes to fully heal from near-death. While in a host, this translates to recovering blood volume over time. You can inject blood into the damaged tissues of your host to rapidly heal them in exchange for your own health."),
        ("Life Support", "While inside of a host, your host doesn't need vital organs to survive, except for a brain. Lungs let you speak, and a liver lets you process chems. You can insert organs into your host by picking them up and right-clicking on your host with them. This works for cybernetics too."),
        ("Alien Mind", "Your mind is not that of a human. You don't experience cravings, fear, sadness or joy from normal sources, even while in a host."),
    };

    private static readonly (string Label, string Text)[] Weaknesses =
    {
        ("Extreme Cold", "Your species is highly pressure and cold resistant, but extremely low pressures and temperatures can still harm you. This doesn't apply to you while in a host and you can equip your host with a space suit to protect it too."),
        ("High Heat", "Your species is averse to heat and will rapidly burn up in hot environments. Your body is also flammable, so stay away from fires. This weakness applies even while in a host, but can be covered by equipping your host with fire-resistant gear."),
        ("Bleeding", "While in a host, you are transformed entirely into blood. This renders you extremely vulnerable to bleeding wounds. When your host bleeds, it directly damages you, and your hosts continue bleeding even while dead. Your hosts also bleed 50% faster than normal people."),
        ("Inferior Biology", "Your hosts lack your advanced senses, leaving them vulnerable to ordinary impediments like darkness and flashbangs. You can use human tools like night-vision goggles, eye protection and ear protection to circumvent this."),
        ("Testing", "The DeForest corporation has engineered single-use devices for detecting blood worms. They can be ordered by security and take no time to use, but using them is painful for the target and they're really expensive."),
    };

    private static readonly (string Label, string Text)[] Tips =
    {
        ("Stealthy Healing", "Using medbay to heal your host instead of spending blood will avoid leaving your host with deathly pale skin. As a bonus, you get to have more blood for spitting and healing later."),
        ("Surprise Worms", "You can leave your host to surprise attack people, which is especially effective as an adult. Be sure to block off any paths of escape first, as it takes 3 seconds to leave your host."),
        ("Door Stalking", "As a hatchling or a juvenile, you can slide under a door to stalk nearby victims. Be wary of anyone coming to open the door."),
        ("Meatshields", "Hosts are practically meatshields for you, just keep track of any fires, bleeding wounds, cremators or gibbing mechanisms. Remember to also heal your host periodically using Inject Blood whenever they get too low."),
        ("Life Insurance", "Because you can't control corpses while you have less than a tenth of your health in blood volume, you will be ejected from your host when you get really low. You can use this as insurance to get a last ditch escape attempt."),
        ("Medbay Buffet", "Medbay's blood freezers can be a decent source of synthetic blood if you can't find any monkeys. Be careful of nearby crew, as the sounds of breaking freezers can travel through walls."),
        ("Fast Food", "You can enter corpses to consume all of their blood extremely quickly. Blood gained while already in a host doesn't affect your growth. Duplicated blood does, but it's synthetic, limiting its effectiveness."),
        ("Nomadic", "You have night vision and no territory, meaning you can thrive anywhere. Hatchlings can ventcrawl, while juveniles and adults can break doors and other obstacles with their bare teeth. Nowhere is safe from you!"),
        ("Team Up", "Your kin often share your goals and are willing to work together. You have your own language, Wormspeak, which is only understandable to your kin. You can tell if someone is a blood worm host via a HUD icon."),
        ("Jail Time", "Sec got you? You can break any restraints on your host, including lockers and such, by right-clicking with Spit Blood active. You can also leave your host and ventcrawl out or break through the door."),
        ("Jumpstart", "As an adult, you can gather corpses for your offspring to use as hosts. Gathering blood can jumpstart the growth of your hatchlings to juveniles, or even send them all the way to adulthood."),
    };

    private static UiNode Titled(string key, string title, (string Label, string Text)[] items)
    {
        UiNode list = new UiNode(UiKind.LabeledList) { Key = key };
        foreach ((string label, string text) in items)
            list.With(new UiNode(UiKind.LabeledItem) { Key = label, Label = label }.With(new UiNode(UiKind.Box) { Key = label, Wrap = true, Text = text }));
        return new UiNode(UiKind.StackItem) { Key = key }.With(new UiNode(UiKind.Section) { Key = key, Title = title, Fill = true }.With(list));
    }

    // tg: AntagInfoBloodWorm.tsx:18
    public static UiNode Render(TguiContext c)
    {
        IReadOnlyList<UiValue> objectives = c.Data.Arr("objectives");
        UiValue team = c.Data.Get("team");
        // tg: AntagInfoBloodWorm.tsx:21  <Window width={800} height={500}><Section scrollable fill><Stack vertical>
        return c.Window(800, 500, null,
            new UiNode(UiKind.Section) { Key = "info", Scrollable = true, Fill = true }.With(
                new UiNode(UiKind.Stack) { Key = "stack", Vertical = true }.With(
                    // tg: AntagInfoBloodWorm.tsx:24  <Stack.Item textColor="red" fontSize="20px">
                    new UiNode(UiKind.StackItem) { Key = "you_are" }.With(
                        new UiNode(UiKind.Box) { Color = "red", FontSize = "20px", Text = "You are a Blood Worm!" }),
                    // tg: AntagInfoBloodWorm.tsx:27  <ObjectivePrintout objectives={objectives} />
                    new UiNode(UiKind.StackItem) { Key = "printout" }.With(Objectives.ObjectivePrintout(objectives)),
                    // tg: AntagInfoBloodWorm.tsx:30  "Your team status:" and the two totals
                    new UiNode(UiKind.StackItem) { Key = "team" }.With(
                        new UiNode(UiKind.Stack) { Key = "team_stack", Vertical = true }.With(
                            new UiNode(UiKind.StackItem) { Key = "team_title" }.With(new UiNode(UiKind.Box) { Bold = true, Text = "Your team status:" }),
                            new UiNode(UiKind.StackItem) { Key = "team_totals" }.With(
                                new UiNode(UiKind.Box) { Key = "consumed", Text = "- Total blood consumed: " + ((long)team.Num("blood_consumed_total")) + " units" },
                                new UiNode(UiKind.Box) { Key = "reproduced", Text = "- Total times reproduced: " + ((long)team.Num("times_reproduced_total")) + " times" }))),
                    Titled("powers", "Powers", Powers),
                    Titled("weaknesses", "Weaknesses", Weaknesses),
                    Titled("tips", "Tips", Tips))));
    }
}
