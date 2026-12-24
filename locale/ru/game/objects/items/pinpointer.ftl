# machine draft
activates-pinpointer = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [de] деактивирует
       *[other] активирует
    } свой пинпоинтер.
# machine draft
you-activate-your-pinpointer = Вы { $a1 ->
        [de] деактивируете
       *[other] активируете
    } свой пинпоинтер.
# machine draft
it-is-currently-tracking = Сейчас отслеживает { CASE($a1, "acc") }.
# machine draft
deactivates-pinpointer = { CAPITALIZE(CASE($a1, "nom")) } деактивирует свой пинпоинтер.
# machine draft
you-deactivate-your-pinpointer = Вы деактивируете свой пинпоинтер.
# machine draft
the-pinpointer-doesnt-respond-it-seems-t = Пинпоинтер не отвечает. Похоже, он распознаёт только своего владельца.
# BandaStation: code/modules/mob/living/carbon/human/human_helpers.dm
unknown = Неизвестный
# machine draft
s-pinpointer-fails-to-detect-a-signal = Пинпоинтер { CASE($a1, "gen") } не обнаруживает сигнала.
# machine draft
your-pinpointer-fails-to-detect-a-signal = Ваш пинпоинтер не обнаруживает сигнала.
# machine draft
person-to-track = Цель для слежения
# machine draft
pinpoint = Точно
# machine draft
activates-pinpointer-2 = { CAPITALIZE(CASE($a1, "nom")) } активирует свой пинпоинтер.
# machine draft
you-activate-your-pinpointer-2 = Вы включаете свой пинпоинтер.
# machine draft
its-tracking-indicator-reads = Его индикатор слежения показывает{" "}
# machine draft
its-tracking-indicator-is-blank = Его индикатор слежения пуст.
# machine draft
extreme-danger-arming-signal-detected-ti = Крайняя опасность. Обнаружен сигнал взведения. Осталось времени: { $a1 }.
# machine draft
your-vibrates-and-lets-out-an-ominous = Ваш { $a1 } вибрирует и издаёт зловещий сигнал. О-хо-хо.
# machine draft
your-beeps-as-it-reconfigures-its-tracki = Ваш { $a1 } пищит, перенастраивая свои алгоритмы слежения.
# machine draft
its-pair-is-being-held-by = Его пару держит { CASE($a1, "nom") }.
# machine draft
located-s = Найдено { $a1 } { CASE($a2, "nom") }!
