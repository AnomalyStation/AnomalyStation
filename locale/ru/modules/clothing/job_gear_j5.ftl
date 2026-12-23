# machine draft
steps-on-damaging-it = { CAPITALIZE(CASE($a1, "nom")) } наступает на { CASE($a2, "acc") }, повреждая { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    }!
# machine draft
welds-back-together = { CAPITALIZE(CASE($a1, "nom")) } заново сваркой соединяет { CASE($a2, "acc") }.
# machine draft
you-weld-back-together = Вы заново сваркой соединяете { CASE($a1, "acc") }.
# machine draft
bursts-into-flame = { CAPITALIZE(CASE($a1, "nom")) } вспыхивает!
# machine draft
your-bursts-into-flame = Ваш { CASE($a1, "nom") } вспыхивает пламенем!
# machine draft
use-in-hand-to-untie-it-to = Используйте в руке, чтобы развязать и носить как маску!
# machine draft
alt-click-to-untie-it-to-wear = Alt-клик, чтобы развязать и носить как маску!
# machine draft
use-in-hand-to-tie-it-up = Используйте в руке, чтобы завязать и носить как шляпу!
# machine draft
alt-click-to-tie-it-up-to = Alt-клик, чтобы завязать и носить на шее!
# machine draft
you-must-undo-in-order-to-push = Вы должны расстегнуть { CASE($a1, "acc") }, чтобы запихнуть { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } в шляпу!
# machine draft
you-cant-tie-while-wearing-it = Вы не можете завязать { CASE($a1, "acc") }, пока носите это!
# machine draft
you-must-undo-before-you-can-tie = Вы должны развязать { CASE($a1, "acc") }, прежде чем завязать это как шейный платок!
# machine draft
you-must-be-holding-in-order-to = Вы должны держать { CASE($a1, "acc") }, чтобы завязать!
# machine draft
ties-up-like-a-neckerchief = { CAPITALIZE(CASE($a1, "nom")) } завязывает { CASE($a2, "acc") } как шейный платок.
# machine draft
you-tie-up-like-a-neckerchief = Вы завязываете { CASE($a1, "acc") } как шейный платок.
# machine draft
unties-the-neckerchief = { CAPITALIZE(CASE($a1, "nom")) } развязывает шейный платок.
# machine draft
you-untie-the-neckerchief = Вы развязываете шейный платок.
# machine draft
is-strangling-self-with-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } душит себя { CASE($a3, "ins") }! Похоже на попытку самоубийства!
# machine draft
text = { $a1 } { $a2 }
