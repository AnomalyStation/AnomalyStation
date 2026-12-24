# machine draft
text = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [explodes] взрывается
       *[activates] срабатывает
    }!
# machine draft
activates-youve-ran-out-of-time = { CAPITALIZE(CASE($a1, "nom")) } активируется! Время вышло!
# machine draft
squeezes-which-promptly-starts-to-flash = { CAPITALIZE(CASE($a1, "nom")) } сжимает { CASE($a2, "acc") }, который тут же начинает вспыхивать раскалёнными красными цветами!
# machine draft
you-squeeze-activating-its-countdown-and = Вы сжимаете { CASE($a1, "acc") }, активируя его обратный отсчёт и механизм крепления!
# machine draft
you-hear-a-mechanical-click-and-a = Вы слышите механический щелчок и громкий писк!
# machine draft
is-flashing-red-hot-you-should-probably = { CAPITALIZE(CASE($a1, "nom")) } раскалён докрасна! Вам, вероятно, стоит от этого избавиться!
# machine draft
s-timer-looks-to-be-at = Таймер { CASE($a1, "gen") }, похоже, на { $a2 }!
# machine draft
you-have-a-really-bad-feeling-about = У вас очень плохое предчувствие насчёт { CASE($a1, "gen") }!
# machine draft
refuses-to-attach-to-a-non-sapient = { CAPITALIZE(CASE($a1, "nom")) } отказывается крепиться к неразумному существу!
# machine draft
refuses-to-attach-to-someone-incapable-o = { CAPITALIZE(CASE($a1, "nom")) } отказывается крепиться к тому, кто не способен им пользоваться!
# machine draft
forces-onto = { CAPITALIZE(CASE($a1, "nom")) } насильно надевает { CASE($a2, "acc") } на { CASE($a3, "acc") }!
# machine draft
you-force-onto = Вы насильно надеваете { CASE($a1, "acc") } на { CASE($a2, "acc") }!
# machine draft
you-hear-a-mechanical-click-and-a-2 = Вы слышите механический щелчок и писк.
# machine draft
tried-to-force-onto-but-it-could = { CAPITALIZE(CASE($a1, "nom")) } пытается силой надеть { CASE($a2, "acc") } на { CASE($a3, "acc") }, но { GENDER($a2) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } не прикрепляется!
# machine draft
you-try-to-force-onto-but-it = Вы пытаетесь силой надеть { CASE($a1, "acc") } на { CASE($a2, "acc") }, но { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } не может прикрепиться!
# machine draft
you-hear-a-mechanical-click-and-two = Вы слышите механический щелчок и два жужжания.
# machine draft
has-primed-a-hot-potato = { CAPITALIZE(CASE($a1, "nom")) } запускает Горячую картошку!
# machine draft
hot-hot-hot = Горячо-горячо-горячо!
# machine draft
primed = { GENDER($a1) ->
         [female] активированная
         [neuter] активированное
         [plural] активированные
        *[other] активированный
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
         [female] активированной
         [neuter] активированного
         [plural] активированных
        *[other] активированного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
         [female] активированной
         [neuter] активированному
         [plural] активированным
        *[other] активированному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
         [female] активированную
         [neuter] активированное
         [plural] активированные
        *[other] активированный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
         [female] активированной
         [neuter] активированным
         [plural] активированными
        *[other] активированным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
         [female] активированной
         [neuter] активированном
         [plural] активированных
        *[other] активированном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
