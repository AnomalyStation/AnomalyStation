# machine draft
is-trying-to-adjust-your = { CAPITALIZE(CASE($a1, "nom")) } пытается поправить ваш { CASE($a2, "acc") }.
# machine draft
successfully-adjusted-your = { CAPITALIZE(CASE($a1, "nom")) } успешно поправляет ваш { CASE($a2, "acc") }.
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
adjust-suit-sensors = Переключение датчиков комбинезона
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
adjust-sensors = Переключение датчиков
# BandaStation: code/datums/components/slide_under_doors.dm
cant-reach = не достать!
# machine draft
is-trying-to-adjust-your-s-sensor = { CAPITALIZE(CASE($a1, "nom")) } пытается настроить датчик { CASE($a2, "gen") }.
# BandaStation: code/modules/antagonists/brother/brother.dm
failed = неудача!
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
changed-sensors = датчики переключены
# machine draft
successfully-adjusted-your-s-sensor = { CAPITALIZE(CASE($a1, "nom")) } успешно настраивает датчик { CASE($a2, "gen") }.
# machine draft
select-which-accessory-to-strip = Выберите, какой аксессуар снять
# machine draft
select-accessory = Выберите аксессуар
# machine draft
is-trying-to-take-off-of = { CAPITALIZE(CASE($a1, "nom")) } пытается снять { CASE($a2, "acc") } с { CASE($a3, "gen") }!
# machine draft
has-taken-off-of = { CAPITALIZE(CASE($a1, "nom")) } снимает { CASE($a2, "acc") } с { CASE($a3, "gen") }.
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
you-try-to-empty-s-pocket = Вы пытаетесь опустошить { $a2 } карман { CASE($a1, "gen") }.
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
you-feel-your-pocket-being-fumbled-with = Вы чувствуете, как ваш { $a1 } карман трогают!
# machine draft
tries-to-the-valve-on-s = { CAPITALIZE(CASE($a1, "nom")) } пытается { $a2 } вентиль на { CASE($a4, "pre") } у { CASE($a3, "gen") }.
# BandaStation: code/game/objects/items/storage/lockbox.dm
open = открыть
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
close = перекрыть
# machine draft
tries-to-the-valve-on-your = { CAPITALIZE(CASE($a1, "nom")) } пытается { $a2 } вентиль у вас на { CASE($a3, "pre") }.
# machine draft
you-try-to-the-valve-on-s = Вы пытаетесь { $a1 } вентиль на { CASE($a3, "pre") } у { CASE($a2, "gen") }...
# machine draft
the-valve-on-s = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } вентиль на { CASE($a4, "pre") } у { CASE($a3, "gen") }.
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
closes = перекрывает
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
opens = открывает
# machine draft
the-valve-on-your = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } вентиль у вас на { CASE($a3, "pre") }.
# machine draft
you-the-valve-on-s = Вы { $a1 ->
        [close] перекрываете
       *[open] открываете
    } вентиль на { CASE($a3, "pre") } у { CASE($a2, "gen") }.
