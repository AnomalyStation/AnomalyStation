# machine draft
traveling-to = Путь в { CASE($a1, "acc") }.
# machine draft
traveling-back-to-station = Возвращение на станцию.
# machine draft
exploring = Исследование { CASE($a1, "gen") }.
# machine draft
idle = Простой.
# machine draft
launched-from-and-set-course-for = Запущен из { CASE($a1, "gen") }, курс на { CASE($a2, "acc") }
# machine draft
arrived-at-landing-at = Прибыл в { CASE($a1, "acc") }. Посадка в { CASE($a2, "pre") }.
# machine draft
arrived-at-emergency-landing-at = Прибытие: { $a1 }. Аварийная посадка: { $a2 }.
# machine draft
free-space = Свободное место
# machine draft
acquired = Получено { $a1 }.
# machine draft
abandoned-due-to-lack-of-space = { CAPITALIZE(CASE($a1, "nom")) } брошен из-за нехватки места.
# machine draft
it-seems-theres-nothing-interesting-left = Похоже, вокруг { CASE($a1, "gen") } не осталось ничего интересного.
# machine draft
no-launcher = Нет пускателя
# machine draft
no-fuel-in-launcher = В пусковой установке нет топлива
# machine draft
launcher-fuel-used-up = Топливо пусковой установки израсходовано
# machine draft
busy = Занято
# machine draft
sustained-damage = Получено урона: { $a1 }.
# machine draft
you-can-remove-the-with-a-prying = Вы можете снять { CASE($a1, "acc") } с помощью <b>монтировки</b>.
# machine draft
theres-already-fuel-loaded-inside = В { CASE($a1, "pre") } уже загружено топливо!
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
you-remove-from = Вы извлекаете { CASE($a1, "acc") } из { CASE($a2, "acc") }.
