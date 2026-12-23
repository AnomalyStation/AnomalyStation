# machine draft
someones-already-washing-here = Кто-то уже моется здесь!
# machine draft
face = лицо
# machine draft
hands = руки
# machine draft
starts-washing = { CAPITALIZE(CASE($a1, "nom")) } начинает мыть { $a3 }...
# machine draft
you-start-washing-your = Вы начинаете мыть { $a1 ->
        [face] лицо
       *[hands] руки
    }...
# machine draft
your-hands-are-covered-by-something = Ваши руки чем-то покрыты!
# machine draft
washes-using = { CAPITALIZE(CASE($a1, "nom")) } моет { $a3 } с помощью { CASE($a4, "gen") }.
# machine draft
you-wash-your-using = Вы моете { $a1 ->
        [face] лицо
       *[hands] руки
    } с помощью { CASE($a2, "gen") }.
# machine draft
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
you-fill-from = Вы наполняете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
shocks-self-while-attempting-to-wash-the = { CAPITALIZE(CASE($a1, "nom")) } бьёт себя током, пытаясь вымыть { GENDER($a3) ->
         [female] включённую
         [neuter] включённое
         [plural] включённые
        *[male] включённый
    } { CASE($a3, "acc") }!
# machine draft
you-unwisely-attempt-to-wash-while-its = Вы неразумно пытаетесь постирать { CASE($a1, "acc") }, пока { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } на вас.
# machine draft
you-wet-in = Вы смачиваете { CASE($a1, "acc") } в { CASE($a2, "pre") }.
# machine draft
you-start-washing = Вы начинаете мыть { CASE($a1, "acc") }...
# machine draft
washes-using-2 = { CAPITALIZE(CASE($a1, "nom")) } моет { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
you-wash-using = Вы моете { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# machine draft
scooping-tadpoles = вылавливание головастиков...
# machine draft
got-a-tadpole = пойман головастик
# machine draft
scoop-tadpoles = Зачерпнуть головастиков
