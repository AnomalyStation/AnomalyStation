# machine draft
it-can-be-with-a-pen = На нём можно сделать пометку <b>ручкой</b>.
# machine draft
marked = отмечено
# machine draft
it-can-be-shut = Его можно <b>заварить</b>.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
welded = приварены
# machine draft
its-shut = Он <b>заварен</b>.
# machine draft
it-can-be-to-the-ground = Его можно <b>прикрутить болтами</b> к полу.
# machine draft
bolted = заблокирован болтами
# machine draft
its-to-the-ground = Крепление к полу: { $a1 }.
# machine draft
attached-firmly = надёжно прикреплено
# machine draft
it-can-be-with-another-texture = Его можно <b>перекрасить</b>, сменив текстуру.
# machine draft
painted = покрашено
# machine draft
if-you-bump-into-while-running-you = Если врезаться на бегу, вы запрыгнете внутрь.
# machine draft
you-can-install-airlock-electronics-for = Вы можете установить электронику шлюза для контроля доступа.
# machine draft
its-airlock-electronics-are-in-place = Электроника шлюза <b>привинчена</b> на место.
# BandaStation: code/modules/bitrunning/objects/byteforge.dm
screwed = закрыта
# machine draft
you-can-install-a-card-reader-for = Вы можете установить кардридер для дополнительного контроля доступа.
# machine draft
the-card-reader-could-be-out = Кард-ридер можно вынуть <b>ломом</b>.
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
pried = ломом
# machine draft
swipe-your-pda-with-an-id-card = Проведите КПК с ID-картой или просто ID-картой, чтобы изменить уровни доступа.
# machine draft
use-multitool-to-the-access-panel = Используйте мультитул, чтобы { $a1 ->
        [unlock] отпереть
       *[lock] запереть
    } панель доступа.
# machine draft
unlock = отпереть
# machine draft
lock = замок
# machine draft
has-an-incredibly-strong-grip-on-prevent = { CAPITALIZE(CASE($a1, "nom")) } очень крепко держит { CASE($a2, "acc") }, не давая ему открыться.
# machine draft
theres-something-large-on-top-of-prevent = На { CASE($a1, "pre") } лежит что-то большое, не дающее ему открыться.
# machine draft
is-in-the-way = { CAPITALIZE(CASE($a1, "nom")) } мешает!
# machine draft
theres-something-too-large-in-preventing = В { CASE($a1, "pre") } находится что-то слишком большое, не дающее закрыться.
# machine draft
access-panel = панель доступа { $a1 ->
         [locked] заблокирована
        *[unlocked] разблокирована
    }
# machine draft
set-closet-paintjob = Задать покраску шкафа
# machine draft
paintjob = Покраска
# machine draft
installs-the-electronics-into-the = { CAPITALIZE(CASE($a1, "nom")) } устанавливает электронику в { CASE($a2, "acc") }.
# machine draft
you-start-to-install-electronics-into-th = Вы начинаете устанавливать электронику в { CASE($a1, "acc") }...
# machine draft
electronics-installed = электроника установлена
# machine draft
is-installing-a-card-reader = { CAPITALIZE(CASE($a1, "nom")) } устанавливает кард-ридер.
# machine draft
you-begin-installing-the-card-reader = Вы начинаете устанавливать кардридер.
# machine draft
card-reader-installed = считыватель карт установлен
# machine draft
now-owned-by = теперь принадлежит { CASE($a1, "dat") }
# machine draft
set-to = установлено на { CASE($a1, "acc") }
# machine draft
cut-apart = { CAPITALIZE(CASE($a1, "nom")) } разрезал{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } { CASE($a2, "acc") }.
# machine draft
you-cut-apart-with = Вы разрезаете { CASE($a1, "acc") } на части с помощью { CASE($a2, "gen") }.
# machine draft
its-broken = оно сломано!
# machine draft
unlock-first = сначала отоприте!
# machine draft
attached-to-reader = прикреплено к считывателю!
# machine draft
no-electronics-inside = внутри нет электроники!
# machine draft
begins-to-remove-the-electronics-from-th = { CAPITALIZE(CASE($a1, "nom")) } начинает извлекать электронику из { CASE($a2, "gen") }.
# machine draft
you-begin-to-remove-the-electronics-from = Вы начинаете извлекать электронику из { CASE($a1, "gen") }...
# machine draft
electronics-removed = электроника снята
# machine draft
begins-to-pry-the-card-reader-out = { CAPITALIZE(CASE($a1, "nom")) } начинает вытаскивать считыватель карт из { CASE($a2, "gen") }.
# machine draft
you-begin-to-pry-the-card-reader = Вы начинаете вытаскивать считыватель карт из { CASE($a1, "gen") }...
# machine draft
card-reader-removed = считыватель карт снят
# machine draft
you-cant-cut-apart = Вы не можете разрезать { CASE($a1, "acc") }!
# machine draft
you-begin-cutting-apart = Вы начинаете разрезать { CASE($a1, "acc") } на части...
# machine draft
slices-apart = { CAPITALIZE(CASE($a1, "nom")) } разрезает { CASE($a2, "acc") } на части.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-hear-welding = Вы слышите звук сварки.
# machine draft
text = { $a2 ->
         [unwelded] { CAPITALIZE(CASE($a1, "nom")) } разваривает { CASE($a3, "acc") }.
        *[other] { CAPITALIZE(CASE($a1, "nom")) } заваривает { CASE($a3, "acc") }.
    }
# machine draft
you-with = Вы { $a1 ->
         [unwelded] развариваете
        *[weld] завариваете
    } { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
no-anchor-bolts = нет анкерных болтов!
# machine draft
nothing-to-anchor-to = не к чему закрепить!
# machine draft
stuff-into = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }запихивает { CASE($a3, "acc") } в { CASE($a4, "acc") }.
# machine draft
you-stuff-into = Вы { $a1 }запихиваете { CASE($a2, "acc") } в { CASE($a3, "acc") }.
# machine draft
you-hear-clanging = Вы слышите лязг.
# machine draft
stuffs-into = { CAPITALIZE(CASE($a1, "nom")) } запихивает { CASE($a2, "acc") } в { CASE($a3, "acc") }.
# machine draft
you-stuff-into-2 = Вы запихиваете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
you-hear-a-loud-metal-bang = Вы слышите громкий металлический стук.
# machine draft
s-door-wont-budge = Дверь { CASE($a1, "gen") } не поддаётся!
# machine draft
this-mob-type-cant-use-this-verb = Этот тип мобов не может использовать этот глагол.
# machine draft
begins-to-shake-violently = { CAPITALIZE(CASE($a1, "nom")) } начинает сильно трястись!
# machine draft
you-lean-on-the-back-of-and = Вы упираетесь в заднюю часть { CASE($a1, "gen") } и начинаете выталкивать дверь... (это займёт около { $a2 }.)
# machine draft
you-hear-banging-from = Вы слышите стук из { CASE($a1, "gen") }.
# machine draft
successfully-broke-out-of = { CAPITALIZE(CASE($a1, "nom")) } успешно вырывается из { CASE($a2, "gen") }!
# machine draft
you-successfully-break-out-of = Вы успешно вырываетесь из { CASE($a1, "gen") }!
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
you-fail-to-break-out-of = Вы не смогли выбраться из { CASE($a1, "gen") }!
# machine draft
not-your-locker = не ваш шкафчик!
# BandaStation: code/game/machinery/barsigns.dm
access-denied = в доступе отказано!
# machine draft
text-3 = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
         [unlocks] отпирает
        *[locks] запирает
    } { CASE($a3, "acc") }.
# machine draft
you = Вы { $a1 ->
         [unlocked] отпираете
        *[locked] запираете
    } { CASE($a2, "acc") }.
# BandaStation: code/game/objects/structures/crates_lockers/closets.dm
sparks-fly-from = Искры вылетают из панели замка!
# BandaStation: code/game/objects/structures/crates_lockers/closets.dm
you-hear-a-faint-electrical-spark = Вы слышите слабый электрический треск.
# machine draft
shoves-into = { CAPITALIZE(CASE($a1, "nom")) } заталкивает { CASE($a2, "acc") } в { CASE($a3, "acc") }!
# machine draft
youre-shoved-into-by = { CAPITALIZE(CASE($a2, "nom")) } заталкивает вас в { CASE($a1, "acc") }!
# BandaStation: code/modules/mob/living/carbon/human/human_defense.dm
you-hear-aggressive-shuffling-followed-b = Вы слышите агрессивное шарканье с последующим громким стуком!
# machine draft
you-shove-into = Вы заталкиваете { CASE($a1, "acc") } в { CASE($a2, "acc") }!
# machine draft
not-yours-to-rename = не вам переименовывать!
# machine draft
stabs-with-precision-s-electronics-with = { CAPITALIZE(CASE($a1, "nom")) } точными ударами повреждает электронику { CASE($a2, "gen") } с помощью { CASE($a3, "gen") }!
# machine draft
you-stab-with-precision-s-electronics-wi = Вы точными ударами повреждаете электронику { CASE($a1, "gen") } с помощью { CASE($a2, "gen") }!
# machine draft
text-2 = { $a1 ->
        [anchored] закреплено
        [unanchored] откреплено
       *[other] { $a1 }
    }
# machine draft
s-locker = шкафчик ({ WORD($a1) })
    .gen = шкафчика ({ WORD($a1) })
    .dat = шкафчику ({ WORD($a1) })
    .acc = шкафчик ({ WORD($a1) })
    .ins = шкафчиком ({ WORD($a1) })
    .pre = шкафчике ({ WORD($a1) })
    .gender = male
# machine draft
it-has-been-id-locked-to = { CAPITALIZE($a1) } Привязан к ID-карте: { $a2 }.
# machine draft
it-has-been-access-locked-to-s = { CAPITALIZE($a1) } Доступ только по должности: { WORD($a2) }.
# machine draft
lock-broken-open = замок взломан
# machine draft
access-panel-2 = { $a1 ->
    [Unlock] Отпереть панель доступа
   *[Lock] Запереть панель доступа
 }
# machine draft
anchor = Закрепить
# machine draft
close = Закрыть
# machine draft
deconstruct = Разобрать
# machine draft
install-electronics = Установить электронику
# machine draft
lock-2 = Запереть
# machine draft
open = Открыть
# machine draft
remove-electronics = Вынуть электронику
# machine draft
unanchor = Открепить
# machine draft
unlock-2 = Отпереть
# machine draft
unweld = Разварить
# machine draft
weld = Заварить
# machine draft
install-reader = Установить считыватель
# machine draft
remove-reader = Снять считыватель
# machine draft
rename = Переименовать
# machine draft
change-access = Изменить доступ
# machine draft
tries-to = с усилием{" "}
# machine draft
try-to = с усилием{" "}
# machine draft
set-access-type = Задать тип доступа
# machine draft
access-type = Тип доступа
