# machine draft
what-the-is-stuck-to-your-hand = Что за... { CAPITALIZE(CASE($a1, "nom")) } прилип{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    } к вашей руке!
# machine draft
huh-how-does-this-thing-work = А? Как эта штука работает?
# machine draft
the-timer-is-set-to = Таймер установлен на { $a1 }.
# machine draft
is-set-for-instant-detonation = { CAPITALIZE(CASE($a1, "nom")) } настроен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } на мгновенный подрыв.
# machine draft
it-looks-like-already-been-used = Похоже, это уже использовали.
# machine draft
you-try-prying-off-your-hand = Вы пытаетесь стащить { CASE($a1, "acc") } со своей руки...
# machine draft
you-manage-to-remove-from-your-hand = Вам удаётся снять { CASE($a1, "acc") } с руки.
# machine draft
you-prime = Вы взводите { CASE($a1, "acc") }! { $a2 }!
# machine draft
you-modify-the-time-delay-its-set = Вы меняете задержку времени. Она установлена мгновенной.
# machine draft
you-modify-the-time-delay-its-set-2 = Вы меняете задержку времени. Установлено: { $a1 }.
# machine draft
hits-s-setting-it-off-what-a = { CAPITALIZE(CASE($a1, "nom")) } попадает в { CASE($a3, "acc") } { CASE($a2, "gen") }, вызывая взрыв! Какой выстрел!
# machine draft
primes-then-eats-it-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } взводит { CASE($a2, "acc") } и съедает! Похоже, это попытка покончить с собой!
# machine draft
you-pull-the-pin-on-attached-to = Вы выдёргиваете чеку из { CASE($a1, "gen") }. К ней привязана розовая ленточка с надписью «{ $a2 }»
# machine draft
please-enter-a-new-detonation-time = Введите новое время детонации
# machine draft
detonation-timer = Таймер детонации
