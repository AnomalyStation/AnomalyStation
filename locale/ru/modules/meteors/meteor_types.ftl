# machine draft
on-second-thought-it-doesnt-look-too = Если подумать, он не выглядит таким уж крутым.
# machine draft
is-too-heavy-for-you = { CAPITALIZE(CASE($a1, "nom")) } слишком тяжёл{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } для вас!
# machine draft
has-no-gas-tank = В { CASE($a1, "pre") } нет газового баллона!
# machine draft
didnt-have-enough-gas-to-budge = { CAPITALIZE(CASE($a1, "nom")) } не хватило газа, чтобы сдвинуть { CASE($a2, "acc") }!
