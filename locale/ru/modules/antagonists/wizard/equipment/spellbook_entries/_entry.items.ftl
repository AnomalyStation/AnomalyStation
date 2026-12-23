# machine draft
has-been-summoned = { CAPITALIZE(CASE($a1, "nom")) } призван{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } { $a2 }.
# BandaStation: code/__DEFINES/inventory.dm
in-your-hands = в руках
# BandaStation: code/datums/quirks/_quirk.dm
at-your-feet = у ваших ног
# machine draft
no-refund = Возврата нет.
