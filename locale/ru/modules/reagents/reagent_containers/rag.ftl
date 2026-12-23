# machine draft
adding-or-to-it-would-make-it = Добавление { CASE($a1, "gen") } или { CASE($a2, "gen") } сделает его заметно лучше в очистке.
# machine draft
the-is-a-bit-dirty-but-it = { CAPITALIZE(CASE($a1, "nom")) } немного грязн{ GENDER($a1) ->
       *[male] ый
        [female] ая
        [neuter] ое
        [plural] ые
    }, но для уборки всё равно сгодится.
# machine draft
this-is-dirty-but-it-still-probably = Этот { $a1 } грязный! Но, вероятно, в нём ещё осталось несколько протираний.
# machine draft
this-is-filthy-i-couldnt-clean-a = { CAPITALIZE(CASE($a1, "nom")) } грязный! Им ничего не очистить!
# machine draft
wringing-out = отжимание...
# machine draft
spray-is-empty = спрей пуст!
# machine draft
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
spritzed = { CAPITALIZE(CASE($a1, "nom")) } обрызгано
# machine draft
smothers-with = { CAPITALIZE(CASE($a1, "nom")) } накрывает { CASE($a2, "acc") } { CASE($a3, "ins") }!
# machine draft
smothers-you-with = { CAPITALIZE(CASE($a1, "nom")) } душит вас с помощью { CASE($a2, "gen") }!
# machine draft
you-hear-some-struggling-and-muffled-cri = Вы слышите возню и приглушённые крики удивления.
# machine draft
touches-with = { CAPITALIZE(CASE($a1, "nom")) } касается { CASE($a2, "gen") } с помощью { CASE($a3, "gen") }.
# machine draft
is-too-dirty = { CAPITALIZE(CASE($a1, "nom")) } слишком грязн{ GENDER($a1) ->
       *[male] ый
        [female] ая
        [neuter] ое
        [plural] ые
    }!
# machine draft
is-too-dirty-to-clean-anything-else = { CAPITALIZE(CASE($a1, "nom")) } слишком грязен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }, чтобы чистить что-то ещё! Сначала помойте { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    }!
# machine draft
is-smothering-self-with-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } душит себя с помощью { CASE($a3, "gen") }! Похоже на попытку самоубийства!
