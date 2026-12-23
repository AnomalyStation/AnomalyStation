# machine draft
is-already-connected-to = { CAPITALIZE(CASE($a1, "nom")) } уже подключён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к { CASE($a2, "dat") }!
# machine draft
is-too-far-away-to-get-a = { CAPITALIZE(CASE($a1, "nom")) } слишком далеко, чтобы поймать сигнал соединения!
# machine draft
you-connect-to-from-the-multitools-buffe = Вы подключаете { CASE($a1, "acc") } к { CASE($a2, "dat") } из буфера мультитула.
# machine draft
no-access-to-material-storage-please-con = Нет доступа к хранилищу материалов, обратитесь к квартирмейстеру.
# machine draft
mineral-access-is-on-hold-please-contact = Доступ к минералам приостановлен, обратитесь к квартирмейстеру.
