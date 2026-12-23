# machine draft
is-locked = { CAPITALIZE(CASE($a1, "nom")) } заперт{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
s-door-wont-budge = Дверь { CASE($a1, "gen") } не поддаётся!
# machine draft
you-see-kicking-against-the-door-of = Вы видите, как { $a1 } бьёт ногами по двери { CASE($a2, "gen") }!
# machine draft
you-lean-on-the-back-of-and = Вы упираетесь в заднюю часть { CASE($a1, "gen") } и начинаете выталкивать дверь... (это займёт около { $a2 }.)
# machine draft
you-hear-a-metallic-creaking-from = Вы слышите металлический скрип из { CASE($a1, "gen") }.
# machine draft
successfully-broke-out-of = { CAPITALIZE(CASE($a1, "nom")) } успешно вырывается из { CASE($a2, "gen") }!
# machine draft
you-successfully-break-out-of = Вы успешно вырываетесь из { CASE($a1, "gen") }!
# machine draft
close-the-maintenance-panel-first = Сначала закройте техническую панель.
