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
