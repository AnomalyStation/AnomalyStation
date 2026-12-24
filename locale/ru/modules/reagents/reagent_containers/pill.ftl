# machine draft
its-shell-is-completely-dissolved = Его оболочка полностью растворена!
# machine draft
is-empty-theres-nothing-to-dissolve-in = { CAPITALIZE(CASE($a1, "nom")) } пуст{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }! Здесь нечего растворять в { CASE($a2, "pre") }.
# BandaStation: code/modules/antagonists/heretic/items/eldritch_flask.dm
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон.
# machine draft
slips-something-into = { CAPITALIZE(CASE($a1, "nom")) } что-то подсовывает в { CASE($a2, "acc") }!
# BandaStation: code/modules/food_and_drinks/machinery/deep_fryer.dm
you-dissolve-in = Вы растворяете { CASE($a1, "acc") } в { CASE($a2, "pre") }.
# machine draft
you-cannot-pour-s-contents-onto = Вы не можете вылить содержимое { CASE($a1, "gen") } на { CASE($a2, "acc") }!
# machine draft
s-coating-is-too-thick-for-you = Глазурь { CASE($a1, "gen") } слишком толстая, чтобы покрывать её ещё большим количеством сахара!
# machine draft
you-some-of-s-contents-onto-thickening = Вы { $a1 ->
        [squirt] капаете
       *[pour] наливаете
    } часть содержимого { CASE($a2, "gen") } на { CASE($a3, "acc") }, утолщая сахарную оболочку.
# machine draft
doesnt-have-any-more-external-layers-to = У { CASE($a1, "gen") } больше нет внешних слоёв, которые можно растворить!
# machine draft
you-some-of-s-contents-onto-dissolving = Вы { $a1 ->
        [squirt] капаете
       *[pour] наливаете
    } часть содержимого { CASE($a2, "gen") } на { CASE($a3, "acc") }, растворяя сахарную оболочку.
# machine draft
you-swallow-something-small = Вы проглатываете что-то маленькое. { $a1 }
# machine draft
was-that-in = Это было в { CASE($a1, "pre") }?
# machine draft
its-sugary-shell-will-last-approximately = Сахарная оболочка продержится в человеческом желудке примерно { $a1 } сек.
# machine draft
text = { WORD($a1) }
    .gen = { CASE($a1, "gen") }
    .dat = { CASE($a1, "dat") }
    .acc = { CASE($a1, "acc") }
    .ins = { CASE($a1, "ins") }
    .pre = { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
