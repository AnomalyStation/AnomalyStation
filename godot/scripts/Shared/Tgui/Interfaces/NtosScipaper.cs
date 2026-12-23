using System.Collections.Generic;
using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_NtosScipaper;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/NtosScipaper.jsx: the NT Frontier app in an NtOS
// window: the four tabs (the submission form with its file, experiment, tier and partner dropdowns, the author, title and abstract
// and the expected results with the publish button; the published papers; the ordnance experiments with their optimal amounts per
// tier; the scientific partners with their relations, bonuses, accepted experiments and node boosts to purchase). tgui-core's
// BlockQuote is a box. Engine-free.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class NtosScipaper
{
    // tg: NtosScipaper.jsx:19
    public static UiNode Render(TguiContext c) => NtosWindow.Render(c, 600, 600, null, NtosScipaperContent(c));

    // tg: NtosScipaper.jsx:384
    public static UiNode NtosScipaperContent(TguiContext c)
    {
        UiValue data = c.Data;
        double currentTab = data.Num("currentTab");
        var content = new UiNode(UiKind.Fragment);
        if (!data.Truthy("has_techweb"))
            content.With(new UiNode(UiKind.Section) { Key = "no-techweb", Title = Tx.no_techweb_detected.Text, Text = Tx.please_sync_this_application_to_a_valid.Text });
        UiNode Tab(int tab, string text) => new UiNode(UiKind.Tab)
        {
            Key = "tab" + tab, Selected = currentTab == tab, Text = text, OnClick = () => c.Act("change_tab", ("new_tab", tab)),
        };
        content.With(new UiNode(UiKind.Tabs) { Key = "navigation", Fluid = true, Align = "center" }.With(
            Tab(1, Tx.publish_papers.Text), Tab(2, Tx.publications.Text), Tab(3, Tx.experiments.Text), Tab(4, Tx.scientific_partners.Text)));
        if (currentTab == 1)
            content.With(PaperPublishing(c));
        else if (currentTab == 2)
            content.With(PaperBrowser(c));
        else if (currentTab == 3)
            content.With(ExperimentBrowser(c));
        else if (currentTab == 4)
            content.With(PartnersBrowser(c));
        return content;
    }

    // A labeled row whose label carries the info button tg puts in its buttons slot.
    private static UiNode Info(string key, string label, string tooltip, UiNode content) =>
        new UiNode(UiKind.LabeledItem)
        {
            Key = key, Label = label, Buttons = new UiNode(UiKind.Button) { Key = key + "-info", Tooltip = tooltip, Icon = "info-circle" },
        }.With(content);

    // tg: NtosScipaper.jsx:28
    private static UiNode PaperPublishing(TguiContext c)
    {
        UiValue data = c.Data;
        IReadOnlyList<KeyValuePair<string, UiValue>> fileList = data.Obj("fileList");
        IReadOnlyList<KeyValuePair<string, UiValue>> expList = data.Obj("expList");
        IReadOnlyList<UiValue> allowedTiers = data.Arr("allowedTiers");
        IReadOnlyList<KeyValuePair<string, UiValue>> allowedPartners = data.Obj("allowedPartners");
        UiValue gains = data.Field("gains");
        string coopIndex = data.Str("coopIndex");
        string fundingIndex = data.Str("fundingIndex");
        UiValue tier = data.Field("tier");

        var form = new UiNode(UiKind.Section) { Key = "form", Title = Tx.submission_form.Text };
        if (fileList.Count == 0)
            form.With(new UiNode(UiKind.NoticeBox) { Key = "no-files", Text = Tx.use_data_disk_to_download_files_from.Text });
        form.With(new UiNode(UiKind.LabeledList) { Key = "fields" }.With(
            Info("file", Tx.file_required.Text, Tx.the_selected_file_containing_experimenta.Text,
                new UiNode(UiKind.Dropdown)
                {
                    Key = "select_file", Width = "100%", Options = fileList.Select(f => f.Key).ToList(), TextValue = data.Str("selectedFile", null),
                    OnSelected = name => c.Act("select_file", ("selected_uid", fileList.FirstOrDefault(f => f.Key == name).Value)),
                }),
            Info("experiment", Tx.experiment_required.Text, Tx.the_topic_we_want_to_publish_our.Text,
                new UiNode(UiKind.Dropdown)
                {
                    Key = "select_experiment", Width = "100%", Options = expList.Select(e => e.Key).ToList(), TextValue = data.Str("selectedExperiment", null),
                    OnSelected = name => c.Act("select_experiment", ("selected_expath", expList.FirstOrDefault(e => e.Key == name).Value)),
                }),
            Info("tier", Tx.tier_required.Text, Tx.the_tier_we_want_to_publish_on.Text,
                new UiNode(UiKind.Dropdown)
                {
                    Key = "select_tier", Width = "100%", Options = allowedTiers.Select(t => t.AsStr()).ToList(), TextValue = tier == null ? "null" : tier.AsStr(),
                    OnSelected = value => c.Act("select_tier", ("selected_tier", double.Parse(value, System.Globalization.CultureInfo.InvariantCulture))),
                }),
            Info("partner", Tx.partner_required.Text, Tx.which_organization_to_partner_with_we_ca.Text,
                new UiNode(UiKind.Dropdown)
                {
                    Key = "select_partner", Width = "100%", Options = allowedPartners.Select(p => p.Key).ToList(), TextValue = data.Str("selectedPartner", null),
                    OnSelected = name => c.Act("select_partner", ("selected_partner", allowedPartners.FirstOrDefault(p => p.Key == name).Value)),
                }),
            new UiNode(UiKind.LabeledItem)
            {
                Key = "author", Label = Tx.principal_author.Text,
                Buttons = new UiNode(UiKind.Button) { Key = "et_alia", Tooltip = Tx.multiple.Text, Selected = data.Truthy("etAlia"), Icon = "users", OnClick = () => c.Act("et_alia") },
            }.With(new UiNode(UiKind.Input) { Key = "author-input", Fluid = true, TextValue = data.Str("author"), OnCommit = value => c.Act("rewrite", ("author", value)) }),
            new UiNode(UiKind.LabeledItem) { Key = "title", Label = Tx.title.Text }.With(
                new UiNode(UiKind.Input) { Key = "title-input", Fluid = true, TextValue = data.Str("title"), OnCommit = value => c.Act("rewrite", ("title", value)) }),
            new UiNode(UiKind.LabeledItem) { Key = "abstract", Label = Tx.@abstract.Text }.With(
                new UiNode(UiKind.Input) { Key = "abstract-input", Fluid = true, TextValue = data.Str("abstract"), OnCommit = value => c.Act("rewrite", ("abstract", value)) })));

        UiNode results = new UiNode(UiKind.Section) { Key = "rewards", Title = Tx.expected_results.Text }.With(
            new UiNode(UiKind.Stack) { Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "coop", Grow = 1 }.With(
                    new UiNode(UiKind.Button) { Key = "coop-info", Tooltip = Tx.how_much_will_our_relation_improve_with.Text, Icon = "info-circle" },
                    new UiNode(UiKind.Box) { Key = "coop-label", Text = Tx.cooperation.Text },
                    new UiNode(UiKind.Box) { Key = "coop-value", Text = gains.Str(coopIndex) }),
                new UiNode(UiKind.StackItem) { Key = "funding", Grow = 1 }.With(
                    new UiNode(UiKind.Button) { Key = "funding-info", Tooltip = Tx.how_much_grant_will_we_be_endowed.Text, Icon = "info-circle" },
                    new UiNode(UiKind.Box) { Key = "funding-label", Text = Tx.funding.Text },
                    new UiNode(UiKind.Box) { Key = "funding-value", Text = gains.Str(fundingIndex) })),
            new UiNode(UiKind.Button) { Key = "publish", Icon = "upload", TextAlign = "center", Fluid = true, Text = Tx.publish_paper.Text, OnClick = () => c.Act("publish") });
        return new UiNode(UiKind.Fragment).With(form, results);
    }

    // tg: NtosScipaper.jsx:212
    private static UiNode PaperBrowser(TguiContext c)
    {
        UiValue data = c.Data;
        IReadOnlyList<UiValue> publishedPapers = data.Arr("publishedPapers");
        string coopIndex = data.Str("coopIndex");
        string fundingIndex = data.Str("fundingIndex");
        if (publishedPapers.Count == 0)
            return new UiNode(UiKind.NoticeBox) { Key = "no-papers", Text = Tx.no_published_papers.Text };
        return new UiNode(UiKind.Fragment).With(publishedPapers.Select(paper =>
            new UiNode(UiKind.Collapsible) { Key = "paper-" + paper.Str("experimentName") + paper.Str("tier"), Title = paper.Str("title") }.With(
                new UiNode(UiKind.Section).With(new UiNode(UiKind.LabeledList).With(
                    new UiNode(UiKind.LabeledItem) { Key = "topic", Label = Tx.topic.Text, Text = paper.Str("experimentName") + " - " + paper.Str("tier") },
                    new UiNode(UiKind.LabeledItem) { Key = "author", Label = Tx.author.Text, Text = paper.Str("author") + (paper.Truthy("etAlia") ? Tx.et_al.Text : "") },
                    new UiNode(UiKind.LabeledItem) { Key = "partner", Label = Tx.partner.Text, Text = paper.Str("partner") },
                    new UiNode(UiKind.LabeledItem) { Key = "yield", Label = Tx.yield.Text }.With(new UiNode(UiKind.LabeledList).With(
                        new UiNode(UiKind.LabeledItem) { Key = "cooperation", Label = Tx.cooperation_2.Text, Text = paper.Field("gains").Str(coopIndex) },
                        new UiNode(UiKind.LabeledItem) { Key = "funding", Label = Tx.funding_2.Text, Text = paper.Field("gains").Str(fundingIndex) })),
                    new UiNode(UiKind.LabeledItem) { Key = "abstract", Label = Tx.@abstract.Text, Text = paper.Str("abstract") })))));
    }

    // tg: NtosScipaper.jsx:256
    private static UiNode ExperimentBrowser(TguiContext c)
    {
        IReadOnlyList<UiValue> experimentInformation = c.Data.Arr("experimentInformation");
        return new UiNode(UiKind.Fragment).With(experimentInformation.Select(experiment =>
        {
            IReadOnlyList<UiValue> target = experiment.Arr("target");
            return new UiNode(UiKind.Section) { Key = "exp-" + experiment.Str("name"), Title = experiment.Str("name") }.With(
                new UiNode(UiKind.Box) { Key = "description", Text = experiment.Str("description") },
                new UiNode(UiKind.LabeledList) { Key = "tiers" }.With(target.Select((amount, tier) =>
                    new UiNode(UiKind.LabeledItem)
                    {
                        Key = "tier" + tier,
                        Label = Loc.T(Tx.optimal_amount_tier, experiment.Str("prefix"), tier + 1),
                        Text = amount.AsStr() + " " + experiment.Str("suffix"),
                    })));
        }));
    }

    // tg: NtosScipaper.jsx:284
    private static UiNode PartnersBrowser(TguiContext c)
    {
        UiValue data = c.Data;
        IReadOnlyList<UiValue> partnersInformation = data.Arr("partnersInformation");
        string coopIndex = data.Str("coopIndex");
        string fundingIndex = data.Str("fundingIndex");
        UiValue purchaseableBoosts = data.Field("purchaseableBoosts");
        UiValue relations = data.Field("relations");
        var visibleNodes = data.Arr("visibleNodes").Select(n => n.AsStr()).ToHashSet();
        return new UiNode(UiKind.Fragment).With(partnersInformation.Select(partner =>
        {
            string path = partner.Str("path");
            var boosts = purchaseableBoosts.Arr(path).Select(n => n.AsStr()).ToHashSet();
            string relation = relations.Str(path, "undefined");
            UiNode table = new UiNode(UiKind.Table) { Key = "boosts" }.With(partner.Arr("boostedNodes").Select(node =>
            {
                string id = node.Str("id");
                return new UiNode(UiKind.TableRow) { Key = "node-" + id }.With(
                    new UiNode(UiKind.TableCell) { Key = "name", Text = visibleNodes.Contains(id) ? node.Str("name") : Tx.unknown_technology.Text },
                    new UiNode(UiKind.TableCell) { Key = "buy" }.With(new UiNode(UiKind.Button)
                    {
                        Key = "purchase-" + id, Fluid = true, TextAlign = "center", Disabled = !boosts.Contains(id), Text = Tx.purchase.Text,
                        Tooltip = Loc.T(Tx.discount, node.Str("discount")),
                        OnClick = () => c.Act("purchase_boost", ("purchased_boost", id), ("boost_seller", path)),
                    }));
            }));
            return new UiNode(UiKind.Section) { Key = "partner-" + path, Title = partner.Str("name") }.With(
                new UiNode(UiKind.Collapsible) { Key = "relations-" + path, Title = Loc.T(Tx.relations, relation) }.With(
                    new UiNode(UiKind.LabeledList).With(
                        new UiNode(UiKind.LabeledItem) { Key = "description", Label = Tx.description.Text, Text = partner.Str("flufftext") },
                        new UiNode(UiKind.LabeledItem) { Key = "relations", Label = Tx.relations_2.Text, Text = relation },
                        new UiNode(UiKind.LabeledItem) { Key = "coop", Label = Tx.cooperation_bonus.Text, Text = partner.Field("multipliers").Str(coopIndex) + "x" },
                        new UiNode(UiKind.LabeledItem) { Key = "funding", Label = Tx.funding_bonus.Text, Text = partner.Field("multipliers").Str(fundingIndex) + "x" },
                        new UiNode(UiKind.LabeledItem) { Key = "accepted", Label = Tx.accepted_experiments.Text }.With(
                            partner.Arr("acceptedExperiments").Select(e => new UiNode(UiKind.Box) { Key = "accepted-" + e.AsStr(), Text = e.AsStr() })),
                        new UiNode(UiKind.LabeledItem) { Key = "sharing", Label = Tx.technology_sharing.Text }.With(table))));
        }));
    }
}
