# machine draft
ice = { GENDER($a1) ->
        [female] ледяная
        [neuter] ледяное
        [plural] ледяные
       *[male] ледяной
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] ледяной
        [neuter] ледяного
        [plural] ледяных
       *[male] ледяного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] ледяной
        [neuter] ледяному
        [plural] ледяным
       *[male] ледяному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] ледяную
        [neuter] ледяное
        [plural] ледяные
       *[male] ледяного
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] ледяной
        [neuter] ледяным
        [plural] ледяными
       *[male] ледяным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] ледяной
        [neuter] ледяном
        [plural] ледяных
       *[male] ледяном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
this-one-seems-to-have-a-blue = { $a1 }<br>Этот отливает синевой и приспособился к холоду.
# machine draft
youre-splattered-with-blood = Вы забрызганы кровью!
# machine draft
is-splattered-with-blood = { CAPITALIZE(CASE($a1, "nom")) } забрызган{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[other] {""}
    } кровью!
# machine draft
steps-onto-s-spike = { CAPITALIZE(CASE($a1, "nom")) } наступает на шип { CASE($a2, "gen") }!
# machine draft
you-step-onto-s-spike = Вы наступаете на шип { CASE($a1, "gen") }!
# machine draft
squashes-not-even-noticing-its-spike = { CAPITALIZE(CASE($a1, "nom")) } давит { CASE($a2, "acc") }, даже не заметив шипа.
# machine draft
you-squashed-not-even-noticing-its-spike = Вы раздавили { CASE($a1, "acc") }, даже не заметив шипа.
