# machine draft
meat-grinder = мясорубка
# machine draft
okay-if-i-if-i-chop-you = Окей, если я... если я порублю тебя в мясорубке, и единственное, что выйдет, что от тебя останется, - это твой глаз, ты - ты, ВЕРОЯТНО, МЁРТВ! Ты, скорее всего, - не ты, я просто говорю, типа, если - если кого-то, типа, затолкают в мясорубку, и, типа, у тебя - одна из костей пальца всё ещё цела, они же не подберут её и не скажут: ну вот, видишь, это не было смертельно, это не было мгновенное убийство! У тебя же всё ещё есть, типа, эта часть пальца!
# machine draft
the-status-display-reads-outputting-of-m = Дисплей состояния показывает: выход мяса <b>{ $a1 }%</b> после <b>{ $a2 }</b> { $a2 ->
        [one] секунды
       *[few] секунд
        [many] секунд
    } обработки.
# BandaStation: code/modules/food_and_drinks/machinery/gibber.dm
has-been-upgraded-to-process-inorganic-m = Машина была модернизирована для обработки неорганических материалов.
# BandaStation: code/modules/food_and_drinks/machinery/gibber.dm
its-locked-and-running = Машина работает, потому доступ заблокирован.
# BandaStation: code/modules/food_and_drinks/machinery/gibber.dm
cannot-be-used-unless-bolted-to-the = Нельзя использовать { CASE($a1, "acc") }, пока { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } не прикручена к полу!
# BandaStation: code/modules/food_and_drinks/machinery/gibber.dm
this-item-is-not-suitable-for = Этот предмет не подходит для { CASE($a1, "gen") }!
# BandaStation: code/modules/food_and_drinks/machinery/gibber.dm
is-attached-to-something = Тело { CASE($a1, "gen") } к чему-то пристегнуто!
# BandaStation: code/modules/food_and_drinks/machinery/gibber.dm
subject-may-not-have-abiotic-items-on = На объекте не должно быть абиотических предметов!
# BandaStation: code/modules/food_and_drinks/machinery/gibber.dm
starts-to-put-into = { CAPITALIZE(CASE($a1, "nom")) } начинает запихивать { CASE($a2, "acc") } в { CASE($a3, "acc") }!
# BandaStation: code/modules/food_and_drinks/machinery/gibber.dm
stuffs-into = { CAPITALIZE(CASE($a1, "nom")) } запихивает { CASE($a2, "acc") } в { CASE($a3, "acc") }!
# BandaStation: code/modules/food_and_drinks/machinery/gibber.dm
you-hear-a-loud-metallic-grinding-sound = Вы слышите громкий металлический скрежет.
# BandaStation: code/modules/food_and_drinks/machinery/gibber.dm
you-hear-a-very-short-metallic-grinding = Вы слышите очень короткий металлический скрежет.
# BandaStation: code/modules/food_and_drinks/machinery/gibber.dm
you-hear-a-loud-squelchy-grinding-sound = Вы слышите громкий хлюпающий скрежещущий звук.
# BandaStation: code/modules/mob/living/living_defense.dm
s = атаку { CAPITALIZE(CASE($a1, "acc")) }
