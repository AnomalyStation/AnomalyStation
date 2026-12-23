# machine draft
it-appears-to-have-eaten-monkey-cube = Похоже, съело { $a1 } { $a1 ->
        [one] обезьяний кубик
       *[few] обезьяньих кубика
        [many] обезьяньих кубиков
    }
# machine draft
is-still-digesting = { CAPITALIZE(CASE($a1, "nom")) } всё ещё переваривается!
# machine draft
there-are-no-monkey-cubes-in-the = В био-мешке нет обезьяньих кубиков!
# machine draft
you-feed-monkey-cube-to-and-it = Вы скармливаете { CASE($a1, "dat") } { $a2 } { $a2 ->
        [one] обезьяний кубик
       *[few] обезьяньих кубика
        [many] обезьяньих кубиков
    }, и { CASE($a3, "nom") } тихо пульсирует.
# machine draft
the-rejects = { CAPITALIZE(CASE($a1, "nom")) } отвергает { CASE($a2, "acc") }!
# machine draft
you-feed-to-and-it-pulses-gently = Вы скармливаете { CASE($a1, "acc") } { CASE($a2, "dat") }, и { GENDER($a2) ->
       *[male] он мягко пульсирует
        [female] она мягко пульсирует
        [neuter] оно мягко пульсирует
        [plural] они мягко пульсируют
    }.
# machine draft
appears-to-be-full-but-is-not = { CAPITALIZE(CASE($a1, "nom")) } выглядит сытым, но не переваривает! Может быть, если его потыкать, он начнёт переваривать.
