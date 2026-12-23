# machine draft
starts-charging-a-kick = { CAPITALIZE(CASE($a1, "nom")) } начинает заряжать удар ногой!
# machine draft
you-hear-a-charging-sound = Вы слышите звук зарядки.
# machine draft
you-start-charging = вы начинаете заряжаться...
# machine draft
unit-active = устройство активно!
# machine draft
select-look-to-change-into = Выберите облик для превращения
# machine draft
chameleon-settings = Настройки хамелеона
# machine draft
cant-reach-that = до этого не дотянуться!
# machine draft
cant-disable-apc = нельзя отключить ЛКП!
# BandaStation: code/modules/mod/modules/modules_ninja.dm
gets-discharged-from-contact = { CAPITALIZE(CASE($a1, "nom")) } отключается от контакта!
# machine draft
the-wraith-module-does-not-simply-bend = Модуль Призрака не просто изгибает свет вокруг владельца, чтобы скрыть его визуальный образ, но активно атакует и перегружает окружающие светоизлучающие объекты, перенаправляя эту энергию на питание костюма. Возможно, эта технология берёт начало в разработках Клана Паука, но точный источник модуля Призрака яростно оспаривается. Никакая группа не заявила о авторстве из-за политических последствий кражи технологий Клана Паука и неизбежного возмездия за такие проступки. Большинство указывает на Cybersun Industries, но шепчутся, что это могут быть ещё более тайные организации среди ветвей Синдиката. Как бы то ни было, если вы сейчас смотрите на такой модуль, не показывайте его космическому ниндзя.
# machine draft
mod-chameleon-module = МОД-модуль «Хамелеон»
    .gen = МОД-модуля «Хамелеон»
    .dat = МОД-модулю «Хамелеон»
    .acc = МОД-модуль «Хамелеон»
    .ins = МОД-модулем «Хамелеон»
    .pre = МОД-модуле «Хамелеон»
    .gender = male
# machine draft
a-module-using-chameleon-technology-to-d = Модуль, использующий технологию «хамелеон», чтобы маскировать костюм под другой предмет.
# machine draft
text = { $a2 } «{ $a1 }»
    .gen = { CASE($a2, "gen") } «{ $a1 }»
    .dat = { CASE($a2, "dat") } «{ $a1 }»
    .acc = { CASE($a2, "acc") } «{ $a1 }»
    .ins = { CASE($a2, "ins") } «{ $a1 }»
    .pre = { CASE($a2, "pre") } «{ $a1 }»
    .gender = { GENDER($a2) }
