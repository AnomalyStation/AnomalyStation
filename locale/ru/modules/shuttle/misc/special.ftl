# machine draft
opens-its-eyes = <span class='revenboldnotice'>{ CAPITALIZE(CASE($a1, "nom")) } открывает глаза.</span>
# machine draft
closes-its-eyes = <span class='revenboldnotice'>{ CAPITALIZE(CASE($a1, "nom")) } закрывает глаза.</span>
# machine draft
the-glow-from-fades-away = <span class='revennotice'>Свечение { CASE($a1, "gen") } угасает.</span>
# machine draft
while-you-slumber-you-have-the-strangest = Пока вы спите, вам снится странный сон, будто вы видите себя со стороны.
# machine draft
no-climbing-on-the-bar-please = Пожалуйста, не лазайте по барной стойке.
# machine draft
stowaway-detected-please-exit-the-vehicl = Обнаружен безбилетник. Пожалуйста, сначала покиньте транспорт.
# machine draft
stowaway-detected-please-exit-the-struct = Обнаружен безбилетник. Пожалуйста, сначала покиньте конструкцию.
# machine draft
this-id-card-doesnt-have-an-owner = У этой ID-карты нет привязанного владельца!
# machine draft
try-pulling-a-valid-id-space-cash = Попробуйте втянуть в { CASE($a1, "acc") } действующую ID-карту, космические деньги, голочип или монету!
# machine draft
welcome-to-first-class = Добро пожаловать в первый класс, { $a1 }!{ $a2 }
# machine draft
here-is-your-change = {" "}Вот ваша сдача.
# machine draft
received-you-need-more = { $a1 } { $a2 } получено. Вам нужно ещё { $a3 } { CASE($a4, "gen") }.
# machine draft
a-strange-purple-glow-wraps-itself-aroun = Странное фиолетовое свечение окутывает { CASE($a1, "acc") }, и сознание внезапно покидает тело.
# machine draft
oh-no-not-again = О нет, только не снова.
# machine draft
inert = { GENDER($a1) ->
        [female] инертная
        [neuter] инертное
        [plural] инертные
       *[male] инертный
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] инертной
        [neuter] инертного
        [plural] инертных
       *[male] инертного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] инертной
        [neuter] инертному
        [plural] инертным
       *[male] инертному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] инертную
        [neuter] инертное
        [plural] инертные
       *[male] инертный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] инертной
        [neuter] инертным
        [plural] инертными
       *[male] инертным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] инертной
        [neuter] инертном
        [plural] инертных
       *[male] инертном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
