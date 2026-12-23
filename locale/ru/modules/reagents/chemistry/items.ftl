# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# machine draft
you-take-out-of = Вы достаёте { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
has-already-been-used = { CAPITALIZE(CASE($a1, "nom")) } уже использован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
lights-up-the = { CAPITALIZE(CASE($a1, "nom")) } освещает { CASE($a2, "acc") }.
# machine draft
you-heat-up-the-with-the = Вы нагреваете { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# machine draft
is-empty-and-cant-be-poured = { CAPITALIZE(CASE($a1, "nom")) } пуст и из него нельзя лить!
# BandaStation: code/modules/antagonists/heretic/items/eldritch_flask.dm
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон.
# machine draft
you-fill-with-unit-of-the-contents = Вы наполняете { CASE($a1, "acc") } содержимым { CASE($a4, "gen") } (ед.: { $a2 }).
# machine draft
heats-up = { CAPITALIZE(CASE($a1, "nom")) } нагревает { CASE($a2, "acc") }.
# machine draft
you-heat-up = Вы нагреваете { CASE($a1, "acc") }.
# machine draft
lights-up = { CAPITALIZE(CASE($a1, "nom")) } зажигает { CASE($a2, "acc") }.
# machine draft
you-light-up = Вы зажигаете { CASE($a1, "acc") }.
# machine draft
snuffs-out-s-flame = { CAPITALIZE(CASE($a1, "nom")) } гасит пламя { CASE($a2, "gen") }.
# machine draft
you-add-the-to = Вы добавляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# BandaStation: code/modules/surgery/organs/autosurgeon.dm
you-remove-the-from = Вы убираете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
you-switch-the-chemical-analyzer-to-prov = Вы переключаете химический анализатор на подробное описание каждого реагента.
# machine draft
you-switch-the-chemical-analyzer-to-not = Вы переключаете химический анализатор так, чтобы в отчёте не было описаний реагентов.
# machine draft
the-paper-looks-to-be-around-a = { $a1 } Судя по виду бумажки, pH около { $a2 }.
# machine draft
used = { GENDER($a1) ->
        [female] использованная
        [neuter] использованное
        [plural] использованные
       *[male] использованный
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] использованной
        [neuter] использованного
        [plural] использованных
       *[male] использованного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] использованной
        [neuter] использованному
        [plural] использованным
       *[male] использованному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] использованную
        [neuter] использованное
        [plural] использованные
       *[male] использованный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] использованной
        [neuter] использованным
        [plural] использованными
       *[male] использованным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] использованной
        [neuter] использованном
        [plural] использованных
       *[male] использованном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
an-electrode-attached-to-a-small-circuit = Электрод, подключённый к небольшой коробке со схемой, которая показывает сведения о растворе. Можно включить вывод описания каждого реагента. На экране сейчас: объём: { $a1 }, pH: { $a2 }.
# machine draft
the-chemistry-meter-beeps-and-displays = <i>Химический измеритель пищит и показывает:</i>
