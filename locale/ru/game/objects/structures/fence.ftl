# machine draft
there-is-a-large-hole-in = В { CASE($a1, "pre") } большая дыра.
# machine draft
has-been-completely-cut-through = { CAPITALIZE(CASE($a1, "nom")) } полностью прорезан{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
this-section-of-the-fence-cant-be = Эту секцию забора нельзя перерезать!
# machine draft
this-fence-is-too-strong-to-cut = Этот забор слишком прочен, чтобы его перерезать!
# machine draft
this-fence-has-too-much-cut-out = В этом заборе уже слишком много вырезано!
# machine draft
starts-cutting-through-with = { CAPITALIZE(CASE($a1, "nom")) } начинает прорезать { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
you-start-cutting-through-with = Вы начинаете резать { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# machine draft
cuts-into-some-more = { CAPITALIZE(CASE($a1, "nom")) } ещё глубже врезается в { CASE($a2, "acc") }.
# machine draft
you-could-probably-fit-yourself-through = Теперь вы, вероятно, могли бы пролезть в это отверстие. Хотя пролезть было бы гораздо быстрее, если сделать его ещё больше.
# machine draft
completely-cuts-through = { CAPITALIZE(CASE($a1, "nom")) } полностью прорезает { CASE($a2, "acc") }.
# machine draft
the-hole-in-is-now-big-enough = Дыра в { CASE($a1, "pre") } теперь достаточно велика, чтобы пройти.
# machine draft
text = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [opens] открывает
       *[closes] закрывает
    } { CASE($a3, "acc") }.
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
opens = открывает
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
closes = перекрывает
