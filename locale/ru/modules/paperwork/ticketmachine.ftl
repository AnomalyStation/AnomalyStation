# machine draft
the-ticket-machine-shows-that-ticket-is = Автомат талонов показывает, что сейчас обслуживается талон №{ $a1 }.
# BandaStation: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm
saved-to-multitool-buffer = сохранён в буффер мультитула
# machine draft
bureaucratic-nightmare-engaged = бюрократический кошмар запущен
# machine draft
disperses = { CAPITALIZE(CASE($a1, "nom")) } рассеивается!
# machine draft
now-serving = Обслуживается { $a1 }!
# machine draft
vibrates = { CAPITALIZE(CASE($a1, "nom")) } вибрирует!
# machine draft
refuses-there-still-ticket-left = { CAPITALIZE(CASE($a1, "nom")) } отказывает { CASE($a2, "dat") }! Остал{ GENDER($a3) ->
       *[male] ся
        [female] ась
        [neuter] ось
        [plural] ись
    } ещё { $a4 } { $a4 ->
        [one] талон
       *[few] талона
        [many] талонов
    }!
# BandaStation: code/modules/language/calcic.dm
is = ис
# BandaStation: code/modules/language/common.dm
are = ар
# machine draft
you-insert-into-as-it-whirs-nondescriptl = Вы вставляете { CASE($a1, "acc") } в { CASE($a2, "acc") }, и { GENDER($a2) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } неопределённо жужж{ GENDER($a2) ->
       *[male] ит
        [female] ит
        [neuter] ит
        [plural] ат
    }.
# machine draft
you-press-the-button-but-nothing-happens = Вы нажимаете кнопку, но ничего не происходит...
# machine draft
ticket-supply-depleted-please-refill-thi = Запас талонов исчерпан, пополните этот аппарат картриджем для ручного этикетировщика!
# machine draft
you-already-have-a-ticket = У вас уже есть билет!
# machine draft
you-take-a-ticket-from-looks-like = Вы берёте талон у { CASE($a1, "gen") }, похоже, вы номер { $a2 } в очереди...
# machine draft
youve-linked-to = Вы связали { CASE($a1, "acc") } с { CASE($a2, "ins") }.
# machine draft
text = {" "}#{ $a1 }
# machine draft
you-can-take-a-ticket-out-with = Возьмите талон с помощью <b>ЛКМ</b>, чтобы стать номером { $a1 } в очереди.
# machine draft
you-start-to-refill-s-ticket-holder = Вы начинаете заправлять держатель талонов { CASE($a1, "gen") } (это сбросит счётчик талонов!).
# machine draft
the-button-light-indicates-that-there-ar = Индикатор на кнопке показывает, что талонов на обслуживание больше не осталось.
# machine draft
the-ticket-reads-shimmering-text-that-te = Мерцающий текст на талоне сообщает, что ваш номер в очереди - { $a1 }.
# machine draft
below-that-you-can-see-that-you = Ниже видно, что мест в очереди до вашего обслуживания: { $a1 }.
