# machine draft
you-turn-the-jetpack-stabilization = Вы { $a1 ->
        [on] включаете
       *[off] выключаете
    } стабилизацию джетпака.
# BandaStation: code/modules/food_and_drinks/machinery/stove_component.dm
on = включить
# BandaStation: code/datums/components/seclight_attachable.dm
off = выключается
# machine draft
you-turn-the-jetpack-on = Вы включаете реактивный ранец.
# machine draft
you-fail-to-turn-the-jetpack-on = Вам не удаётся включить реактивный ранец.
# machine draft
you-turn-the-jetpack-off = Вы выключаете реактивный ранец.
# machine draft
what-the-fuck-is-carbon-dioxide = ЧТО ЗА ХРЕНЬ ЭТОТ УГЛЕКИСЛЫЙ ГАЗ?
# machine draft
is-suffocating-self-with-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } душит { GENDER($a2) ->
       *[male] себя
        [female] себя
        [neuter] себя
        [plural] себя
    } с помощью { CASE($a3, "gen") }! Похоже, { GENDER($a4) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } не прочитал{ GENDER($a4) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } надпись на этом реактивном ранце!
# machine draft
you-feel-your-jetpacks-engines-cut-out = Вы чувствуете, как двигатели вашего джетпака глохнут.
