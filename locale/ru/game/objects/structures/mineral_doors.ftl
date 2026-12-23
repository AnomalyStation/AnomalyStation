# machine draft
you-start-digging = Вы начинаете копать { CASE($a1, "acc") }...
# machine draft
you-finish-digging = Вы заканчиваете копать.
# machine draft
is-still-firmly-secured-to-the-ground = { CAPITALIZE(CASE($a1, "nom")) } всё ещё крепко прикреплён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к земле!
# machine draft
starts-to-weld-apart = { CAPITALIZE(CASE($a1, "nom")) } начинает разваривать { CASE($a2, "acc") }!
# machine draft
you-start-welding-apart = Вы начинаете разваривать { CASE($a1, "acc") }.
# machine draft
you-failed-to-weld-apart = Вам не удалось разварить { CASE($a1, "acc") }!
# machine draft
welded-into-pieces = { CAPITALIZE(CASE($a1, "nom")) } разрезает сваркой { CASE($a2, "acc") } на куски!
# machine draft
you-welded-apart = Вы разварили { CASE($a1, "acc") }!
# machine draft
starts-to-pry-apart = { CAPITALIZE(CASE($a1, "nom")) } начинает разнимать { CASE($a2, "acc") }!
# machine draft
you-start-prying-apart = Вы начинаете разнимать { CASE($a1, "acc") }.
# machine draft
you-failed-to-pry-apart = Вам не удалось разжать { CASE($a1, "acc") }!
# machine draft
pried-into-pieces = { CAPITALIZE(CASE($a1, "nom")) } разламывает { CASE($a2, "acc") } на куски!
# machine draft
you-pried-apart = Вы разломали { CASE($a1, "acc") }!
# machine draft
starts-to-patch-the-holes-in = { CAPITALIZE(CASE($a1, "nom")) } начинает заделывать дыры в { CASE($a2, "pre") }.
# machine draft
you-start-patching-some-of-the-holes = Вы начинаете латать дыры в { CASE($a1, "pre") }!
# machine draft
patches-some-of-the-holes-in = { CAPITALIZE(CASE($a1, "nom")) } латает некоторые дыры в { CASE($a2, "pre") }.
# machine draft
you-patch-some-of-the-holes-in = Вы заделываете часть дыр в { CASE($a1, "pre") }!
# machine draft
it-looks-a-bit-damaged-you-may = Выглядит немного повреждённым, возможно, это можно починить с помощью <b>бумаги</b>.
