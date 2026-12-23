# machine draft
there-is-bound-to-by = { CAPITALIZE(CASE($a1, "nom")) } привязан к { CASE($a2, "dat") } { CASE($a3, "dat") } с помощью { CASE($a4, "gen") }.
# machine draft
binding-to-tugs-it-out-of-your = { CAPITALIZE(CASE($a1, "nom")) }, связывающий { CASE($a2, "acc") } с { CASE($a3, "ins") }, вырывает это из ваших рук!
# machine draft
cant-store-while-cuffed = нельзя хранить { CASE($a1, "acc") } в наручниках!
# machine draft
cuffed-to-someone-else = прикован к кому-то другому!
# machine draft
cuffed-to-by = { CAPITALIZE(CASE($a1, "nom")) } прикован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к { CASE($a2, "dat") } { CASE($a3, "dat") } { CASE($a4, "ins") }.
# BandaStation: code/datums/wounds/burns.dm
your = вас
# machine draft
s = { CASE($a1, "gen") }
# machine draft
cant-do-it-right-now = сейчас этого сделать нельзя!
# machine draft
cant-reach = не дотянуться до { CASE($a1, "gen") }!
# machine draft
tries-to-remove-binding-to = { CAPITALIZE(CASE($a1, "nom")) } пытается снять { CASE($a2, "acc") }, связывающий { CASE($a3, "acc") } с { CASE($a4, "ins") }
# machine draft
you-try-to-remove-binding-to-yourself = Вы пытаетесь снять { CASE($a1, "acc") }, связывающий { CASE($a2, "acc") } с вами...
# machine draft
tries-to-remove-binding-to-2 = { CAPITALIZE(CASE($a1, "nom")) } пытается снять { CASE($a2, "acc") }, которые связывают { CASE($a3, "acc") } с { CASE($a4, "ins") }...
# machine draft
tries-to-remove-binding-to-you = { CAPITALIZE(CASE($a1, "nom")) } пытается снять { CASE($a2, "acc") }, привязывающий { CASE($a3, "acc") } к вам...
# machine draft
removing-cuffs = снятие наручников...
# BandaStation: code/datums/elements/wall_tearer.dm
interrupted = прервано!
# machine draft
removes-binding-to = { CAPITALIZE(CASE($a1, "nom")) } снимает { CASE($a2, "acc") }, связывающую { CASE($a3, "acc") } с { CASE($a4, "ins") }.
# machine draft
you-remove-binding-to-yourself = Вы снимаете { CASE($a1, "acc") }, связывающий { CASE($a2, "acc") } с вами.
# machine draft
removes-binding-to-you = { CAPITALIZE(CASE($a1, "nom")) } снимает { CASE($a2, "acc") }, связывающую { CASE($a3, "acc") } с вами.
# machine draft
cuffs-removed-from-item = наручники сняты с предмета
