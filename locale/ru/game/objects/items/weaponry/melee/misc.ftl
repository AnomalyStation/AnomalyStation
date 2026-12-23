# machine draft
is-stabbing-self-in-the-throat-with = { CAPITALIZE(CASE($a1, "nom")) } колет { GENDER($a2) ->
       *[male] себя
        [female] себя
        [neuter] себя
        [plural] себя
    } в горло с помощью { CASE($a3, "gen") }! Похоже, { GENDER($a4) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a4) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой!
# BandaStation: code/modules/mob/living/carbon/human/human_defense.dm
disarms = { CAPITALIZE(CASE($a1, "nom")) } обезоруживает { CASE($a2, "acc") }!
# BandaStation: code/modules/mob/living/carbon/human/human_defense.dm
disarmed-you = { CAPITALIZE(CASE($a1, "nom")) } обезоруживает вас!
# machine draft
you-cant-retract-while-is-attached = Нельзя втянуть { CASE($a1, "acc") }, пока подключён{ GENDER($a2) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } { $a2 }!
# machine draft
text = { CAPITALIZE(CASE($a2, "nom")) }: { $a1 ->
        [extended] выдвинуто
       *[collapsed] сложено
    }
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
extended = вытянут
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
collapsed = втянуто
# machine draft
you-must-extend-to-attach-anything-to = Нужно выдвинуть { CASE($a1, "acc") }, чтобы что-то к нему прикрепить!
# machine draft
is-already-attached-to = { CAPITALIZE(CASE($a1, "nom")) } уже прикреплён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к { CASE($a2, "dat") }!
# machine draft
doesnt-seem-to-want-to-get-on = { CAPITALIZE(CASE($a1, "nom")) }, похоже, не хочет садиться на { CASE($a2, "acc") }!
# machine draft
you-send-towards = Вы отправляете { CASE($a1, "acc") } к { CASE($a2, "dat") }.
# machine draft
you-extend-towards = Вы протягиваете { CASE($a1, "acc") } к { CASE($a2, "dat") }.
# machine draft
you-finish-roasting = Вы заканчиваете жарить { CASE($a1, "acc") }.
# machine draft
roasted = { $a1 }-жареный { $a2 }
# machine draft
it-has-been-cooked-to-perfection-on = { CAPITALIZE($a1) } Приготовлено до совершенства на { CASE($a2, "pre") }.
# machine draft
you-put-away = Вы убираете { CASE($a1, "acc") }.
# machine draft
its-handle-is-made-of = { CAPITALIZE($a1) } Его рукоять сделана из { CASE($a2, "gen") }.
# machine draft
is-trying-to-impale-self-with-it = { CAPITALIZE(CASE($a1, "nom")) } пытается насадить { GENDER($a2) ->
       *[male] себя
        [female] себя
        [neuter] себя
        [plural] себя
    } на { CASE($a3, "acc") }! Это могло бы быть попыткой самоубийства, не будь оно таким дерьмовым.
# machine draft
you-try-to-impale-yourself-with-but = Вы пытаетесь насадить себя на { CASE($a1, "acc") }, но это БЕСПОЛЕЗНО...
# machine draft
real-world-tip = Совет из реального мира:
# machine draft
every-building-from-hospitals-to-homes-h = В каждом здании, от больниц до домов, есть помещение, служащее его сердцем и несущее кровь и питательные вещества к его конечностям. Попробуйте найти сердце вашего дома!
# machine draft
all-the-food-youve-tried-is-rotten = Вся еда, которую вы пробовали, гнилая. Вы никогда не ели свежей еды.
# machine draft
viruses-do-not-exist-illness-is-simply = Вирусов не существует. Болезнь - это просто наказание вашего тела за ваши проступки.
# machine draft
space-stations-must-have-at-least-50 = Космические станции должны иметь не менее 50 зубов млекопитающих, вмурованных в северные стены, по соображениям структурной безопасности.
# machine draft
queen-dragonfly-sleeps-and-smiles = Королева стрекоз спит и улыбается.
# machine draft
bamboo-staff = бамбуковый посох
# machine draft
bambo-staff = бамбуковый посох
# machine draft
bam-bo-staff = бамбуковый Бо
# machine draft
bam-boo-staff = бамбуковый посох
# machine draft
bam-boo-staff-2 = бамбуковый посох
# machine draft
bam-bo = бам Бо
# machine draft
bambo = бамбо
# machine draft
bam-bo-2 = бам-Бо
# machine draft
bamboo-bo = бамбуковый Бо
# machine draft
you-easily-splat = Вы легко давите { CASE($a1, "acc") }.
# machine draft
begins-to-tie-a-noose-with-s = { CAPITALIZE(CASE($a1, "nom")) } начинает вязать петлю из шнура { CASE($a2, "gen") }! Похоже на попытку самоубийства!
# machine draft
is-strangling-self-with-s-cord-it = { CAPITALIZE(CASE($a1, "nom")) } душит себя шнуром { CASE($a3, "gen") }! Похоже на попытку самоубийства!
