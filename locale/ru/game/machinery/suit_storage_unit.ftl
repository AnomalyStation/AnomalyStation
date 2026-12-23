# machine draft
install-reader = Установить считыватель
# machine draft
access-panel = { $a1 ->
         [Unlock] Разблокировать
        *[Lock] Заблокировать
    } панель доступа
# BandaStation: code/modules/power/apc/apc_contextual_tips.dm
unlock = Разблокировать
# BandaStation: code/modules/power/apc/apc_contextual_tips.dm
lock = Заблокировать
# machine draft
change-access = Изменить доступ
# machine draft
swipe-your-id-to-change-access-levels = Проведите ID-картой, чтобы изменить уровни доступа.
# machine draft
use-a-multitool-to-access-panel-after = Используйте мультитул, чтобы { $a1 ->
         [unlock] разблокировать
        *[lock] заблокировать
    } панель доступа после её открытия.
# machine draft
unlock-2 = отпереть
# machine draft
lock-2 = замок
# machine draft
not-your-unit = не ваш блок!
# BandaStation: code/game/machinery/barsigns.dm
access-denied = в доступе отказано!
# machine draft
alert-safeties-triggered-occupant-detect = Внимание: сработала защита, обнаружен пациент!
# machine draft
theres-nothing-inside-to-disinfect = В { CASE($a1, "pre") } нечего дезинфицировать!
# machine draft
away = прочь
# machine draft
alive = жив
# machine draft
the-units-doors-are-shut = Двери юнита закрыты!
# machine draft
the-unit-is-not-operational = Устройство не функционирует!
# machine draft
its-too-cluttered-inside-to-fit-in = Внутри слишком тесно, чтобы поместиться!
# machine draft
starts-squeezing-into = { CAPITALIZE(CASE($a1, "nom")) } начинает втискиваться в { CASE($a2, "acc") }!
# machine draft
you-start-working-your-way-into = Вы начинаете пробираться в { CASE($a1, "acc") }...
# machine draft
starts-shoving-into = { CAPITALIZE(CASE($a1, "nom")) } начинает заталкивать { CASE($a2, "acc") } в { CASE($a3, "acc") }!
# machine draft
starts-shoving-you-into = { CAPITALIZE(CASE($a1, "nom")) } начинает заталкивать вас в { CASE($a2, "acc") }!
# machine draft
slips-into-and-closes-the-door-behind = { CAPITALIZE(CASE($a1, "nom")) } проскальзывает в { CASE($a2, "acc") } и закрывает за собой дверь!
# machine draft
you-slip-into-s-cramped-space-and = Вы проскальзываете в тесное пространство { CASE($a1, "gen") } и закрываете дверь.
# machine draft
pushes-into-and-shuts-its-door = { CAPITALIZE(CASE($a1, "nom")) } заталкивает { CASE($a2, "acc") } в { CASE($a3, "acc") } и закрывает дверцу!
# machine draft
shoves-you-into-and-shuts-the-door = { CAPITALIZE(CASE($a1, "nom")) } заталкивает вас в { CASE($a2, "acc") } и закрывает дверь!
# machine draft
s-door-creaks-open-with-a-loud = Дверь { CASE($a1, "gen") } со скрипом и громким воем открывается. Из камеры вырывается облако зловонного чёрного дыма.
# machine draft
s-door-wont-budge = Дверь { CASE($a1, "gen") } не поддаётся!
# machine draft
you-see-kicking-against-the-doors-of = Вы видите, как { $a1 } колотит в двери { CASE($a2, "gen") }!
# machine draft
you-start-kicking-against-the-doors-this = Вы начинаете бить по дверям... (это займёт около { $a1 }.)
# machine draft
you-hear-a-thump-from = Вы слышите глухой стук из { CASE($a1, "gen") }.
# machine draft
successfully-broke-out-of = { CAPITALIZE(CASE($a1, "nom")) } успешно вырывается из { CASE($a2, "gen") }!
# machine draft
you-successfully-break-out-of = Вы успешно вырываетесь из { CASE($a1, "gen") }!
# machine draft
you-start-kicking-against-the-doors = Вы начинаете бить ногами по дверям...
# machine draft
you-see-burst-out-of = Вы видите, как { CASE($a1, "nom") } вырывается из { CASE($a2, "gen") }!
# machine draft
you-escape-the-cramped-confines-of = Вы выбираетесь из тесного заточения { CASE($a1, "gen") }!
# machine draft
unlock-first = сначала отоприте!
# machine draft
access-panel-2 = панель доступа { $a1 ->
         [locked] заблокирована
        *[unlocked] разблокирована
    }
# BandaStation: code/modules/power/apc/apc_tool_act.dm
locked = заблокирован
# BandaStation: code/modules/power/apc/apc_tool_act.dm
unlocked = разблокирован
# machine draft
is-installing-a-card-reader = { CAPITALIZE(CASE($a1, "nom")) } устанавливает кард-ридер.
# machine draft
you-begin-installing-the-card-reader = Вы начинаете устанавливать кардридер.
# machine draft
card-reader-installed = считыватель карт установлен
# machine draft
close-panel = закройте панель!
# machine draft
access-panel-locked = панель доступа заблокирована!
# machine draft
set-access-type = Задать тип доступа
# machine draft
access-type = Тип доступа
# machine draft
now-owned-by = теперь принадлежит { CASE($a1, "dat") }
# machine draft
set-to = установлено на { CASE($a1, "acc") }
# machine draft
you-cant-open-the-panel-while-its = Вы не можете открыть панель, пока { $a1 ->
         [locked] камера заблокирована
        *[decontaminating] идёт обеззараживание
    }
# machine draft
decontaminating = обеззараживание
# machine draft
not-yours-to-rename = не вам переименовывать!
# machine draft
the-unit-already-contains-a-suit = В устройстве уже есть костюм!
# machine draft
the-unit-already-contains-a-helmet = В устройстве уже есть шлем!
# machine draft
the-unit-already-contains-a-mask = В устройстве уже есть маска!
# machine draft
the-unit-already-contains-a-backpack-or = В устройстве уже есть рюкзак или МОД!
# machine draft
the-auxiliary-storage-compartment-is-ful = Вспомогательный отсек хранения заполнен!
# machine draft
inserts-into = { CAPITALIZE(CASE($a1, "nom")) } вставляет { CASE($a2, "acc") } в { CASE($a3, "acc") }
# machine draft
you-load-into = Вы загружаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
a-card-reader-can-be-installed-for = После открытия панели можно установить считыватель карт для дополнительного контроля доступа.
# machine draft
s-confines-grow-warm-then-hot-then = Внутри { CASE($a1, "gen") } становится тепло, потом горячо, потом нестерпимо жарко. Вы горите { $a2 ->
         [away] дотла
        *[alive] заживо
    }!
# machine draft
s-door-slides-open-the-glowing-yellow = Дверь { CASE($a1, "gen") } открывается. Жёлтые огни тускнеют до мягкого зелёного.
# machine draft
s-door-slides-open-barraging-you-with = Дверь { CASE($a1, "gen") } открывается, и вас обдаёт тошнотворным запахом горелой плоти.
# machine draft
suit-storage-unit = блок хранения скафандров ({ WORD($a1) })
    .gen = блока хранения скафандров ({ WORD($a1) })
    .dat = блоку хранения скафандров ({ WORD($a1) })
    .acc = блок хранения скафандров ({ WORD($a1) })
    .ins = блоком хранения скафандров ({ WORD($a1) })
    .pre = блоке хранения скафандров ({ WORD($a1) })
    .gender = male
# machine draft
owned-by = Владелец: { $a1 }. { $a2 }
# machine draft
its-a-suit-storage-unit = Блок хранения скафандров для должности: { WORD($a1) }. { $a2 }
