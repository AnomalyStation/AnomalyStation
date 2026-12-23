# machine draft
is-crushed-by = { CAPITALIZE(CASE($a1, "nom")) } раздавлен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } { CASE($a2, "ins") }!
# machine draft
you-are-crushed-by = Вас давит { CASE($a1, "ins") }!
# machine draft
tips-over-slamming-hard-onto = { CAPITALIZE(CASE($a1, "nom")) } опрокидывается, тяжело падая на { CASE($a2, "acc") }!
# machine draft
rebounds-comically-as-it-fails-to-slam = { CAPITALIZE(CASE($a1, "nom")) } комично отскакивает, не сумев врезаться в { CASE($a2, "acc") }!
# machine draft
s-legs-shatter-with-a-sickening-crunch = Ноги { CASE($a1, "gen") } разбиваются с тошнотворным хрустом!
# machine draft
s-spinal-cord-is-obliterated-with-a = Спинной мозг { CASE($a1, "gen") } уничтожается с тошнотворным хрустом!
# machine draft
crushed-by = раздавлено { CASE($a1, "ins") }
# machine draft
s-body-is-maimed-underneath-the-mass = Тело { CASE($a1, "gen") } калечится под массой { CASE($a2, "gen") }!
# machine draft
your-body-is-maimed-underneath-the-mass = Ваше тело калечится под массой { CASE($a1, "gen") }!
# machine draft
explodes-in-a-shower-of-gore-beneath = { CAPITALIZE(CASE($a1, "nom")) } взрывается фонтаном ошмётков под { CASE($a2, "ins") }!
# machine draft
tips-over = { CAPITALIZE(CASE($a1, "nom")) } опрокидывается!
# machine draft
is-pinned-underneath = { CAPITALIZE(CASE($a1, "nom")) } придавлен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } под { CASE($a2, "ins") }!
# machine draft
you-are-pinned-down-by = Вас прижимает { CASE($a1, "nom") }!
# machine draft
rights = { CAPITALIZE(CASE($a1, "nom")) } ставит { CASE($a2, "acc") } прямо.
# machine draft
you-right = Вы ставите { CASE($a1, "acc") } прямо.
# machine draft
your-legs-shatter-with-a-sickening-crunc = Ваши ноги ломаются с тошнотворным хрустом!
# machine draft
oh-f = Ох, бл-
