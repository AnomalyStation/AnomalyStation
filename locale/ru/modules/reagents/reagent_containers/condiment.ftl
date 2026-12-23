# machine draft
is-trying-to-eat-the-entire-it = { CAPITALIZE(CASE($a1, "nom")) } пытается проглотить { CASE($a2, "acc") } целиком! Кажется, { WORD($a3) } забыл{ GENDER($a3) ->
        [female] а
        [neuter] о
        [plural] и
       *[male] {""}
    }, как работает еда!
# BandaStation: code/modules/reagents/reagent_containers/condiment.dm
swallows-some-of-the-contents-of = { CAPITALIZE(CASE($a1, "nom")) } проглатывает немного содержимого { CASE($a2, "gen") }.
# BandaStation: code/modules/reagents/reagent_containers/condiment.dm
you-swallow-some-of-the-contents-of = Вы проглотили немного содержимого { CASE($a1, "gen") }.
# BandaStation: code/modules/reagents/reagent_containers/condiment.dm
attempts-to-feed-from = { CAPITALIZE(CASE($a1, "nom")) } пытается накормить { CASE($a2, "acc") } c помощью { CASE($a3, "gen") }.
# BandaStation: code/modules/reagents/reagent_containers/condiment.dm
attempts-to-feed-you-from = { CAPITALIZE(CASE($a1, "nom")) } пытается накормить вас { CASE($a2, "ins") }.
# BandaStation: code/modules/reagents/reagent_containers/condiment.dm
fed-from = { CAPITALIZE(CASE($a1, "nom")) } кормит { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# BandaStation: code/modules/reagents/reagent_containers/condiment.dm
fed-you-from = { CAPITALIZE(CASE($a1, "nom")) } кормит вас { CASE($a2, "ins") }
# BandaStation: code/modules/reagents/reagent_containers/condiment.dm
begins-to-swap-forms-with-the-salt = { CAPITALIZE(CASE($a1, "nom")) } начинает меняться формами с солонкой! Кажется, { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пытается совершить самоубийство!
# machine draft
salt-from-dead-crew-presumably = Соль. Предположительно от мёртвого экипажа.
# BandaStation: code/modules/reagents/reagent_containers/condiment.dm
you-dont-have-enough-salt-to-make = У вас недостаточно соли, чтобы сделать горсть!
# BandaStation: code/modules/reagents/reagent_containers/condiment.dm
shakes-some-salt-onto = { CAPITALIZE(CASE($a1, "nom")) } посыпает солью { CASE($a2, "acc") }.
# BandaStation: code/modules/reagents/reagent_containers/condiment.dm
you-shake-some-salt-onto = Вы посыпаете солью { CASE($a1, "acc") }.
# BandaStation: code/modules/reagents/reagent_containers/condiment.dm
you-tear-open-but-theres-nothing-in = Вы вскрываете { CASE($a1, "acc") }, но внутри пусто.
# BandaStation: code/modules/reagents/reagent_containers/condiment.dm
you-tear-open-but-is-stacked-so = Вы вскрываете { CASE($a1, "acc") }, но { $a2 } заполнен настолько, что всё просто стекает!
# BandaStation: code/modules/reagents/reagent_containers/condiment.dm
you-tear-open-above-and-the-condiments = Вы вскрываете { CASE($a1, "acc") } над { CASE($a2, "ins") } и добавляете содержимое в блюдо.
# machine draft
milk-enzyme-and-you-got-cheese = { CAPITALIZE($a1) } молоко, { $a2 } фермент — и вот вам сыр.
# BandaStation: code/modules/reagents/reagent_containers/condiment.dm
remember-the-enzyme-isnt-used-up-so = Помните, что энзим лишь катализатор, не забудьте вернуть его в бутылку!
# machine draft
flour-sugar-and-either-egg-yolk-egg = { CAPITALIZE($a1) } муки, { $a2 } сахара и либо { $a3 } яичного желтка + { $a4 } яичного белка, либо { $a5 } соевого молока дают тесто для торта. Из него можно сделать тесто для пирога.
# BandaStation: code/modules/reagents/reagent_containers/condiment.dm
you-retreat-inward-and-recall-the-teachi = <b><i>Вы копаетесь в своих мыслях и вспоминаете рецепт... теста...</i></b>
# machine draft
flour-egg-yolk-or-soy-milk-sugar = { CAPITALIZE($a1) } муки, { $a2 } яичного желтка (или соевого молока), { $a3 } сахара - получается тесто для торта. Из него можно сделать тесто для пирога.
# machine draft
flour-water-makes-normal-dough-you-can = { CAPITALIZE($a1) } муки и { $a2 } воды дают обычное тесто. Из него можно сделать плоское тесто.
# machine draft
a-small-condiment-pack-it-is-empty = Маленький пакетик приправы. Он пуст.
# machine draft
a-small-condiment-pack-the-label-says = Маленький пакетик приправы. На этикетке написано, что внутри { $a1 }.
