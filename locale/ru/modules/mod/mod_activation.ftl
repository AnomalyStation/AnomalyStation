# machine draft
currently = сейчас идёт { $a1 ->
        [unsealing] разгерметизация
       *[sealing] герметизация
    }!
# machine draft
unsealing = распечатывание
# machine draft
sealing = запечатывается
# machine draft
s-its-parts-with-a-mechanical-hiss = { CAPITALIZE(CASE($a2, "nom")) } { CASE($a1, "gen") } с механическим шипением { $a3 ->
        [deploys] развёртывает
       *[retracts] втягивает
    } свои части.
# machine draft
deploys = развёртывает
# machine draft
retracts = втягивает
# machine draft
its-parts-with-a-mechanical-hiss = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } свои детали с механическим шипением.
# machine draft
you-hear-a-mechanical-hiss = Вы слышите механическое шипение.
# machine draft
already-deployed = уже развёрнуто!
# machine draft
s-deploy-with-a-mechanical-hiss = { CAPITALIZE(CASE($a2, "nom")) } { CASE($a1, "gen") } раскрыва{ $a3 ->
        [s] ется
       *[other] ются
    } с механическим шипением.
# machine draft
deploy-with-a-mechanical-hiss = { CAPITALIZE(CASE($a1, "nom")) } разворачива{ $a2 ->
        [s] ется
       *[other] ются
    } с механическим шипением.
# machine draft
cant-seal-retracting = не удаётся запечатать, втягивается!
# machine draft
bodypart-clothed = часть тела одета!
# machine draft
already-retracted = уже втянуто!
# machine draft
cant-unseal = нельзя распечатать!
# machine draft
s-retract-back-into-with-a-mechanical = { CAPITALIZE(CASE($a2, "nom")) } { CASE($a1, "gen") } втягива{ $a3 ->
        [s] ется
       *[other] ются
    } обратно в { CASE($a4, "acc") } с механическим шипением.
# machine draft
retract-back-into-with-a-mechanical-hiss = { CAPITALIZE(CASE($a1, "nom")) } втягива{ $a2 ->
        [s] ется
       *[other] ются
    } обратно в { CASE($a3, "acc") } с механическим шипением.
# machine draft
not-equipped = не экипировано!
# machine draft
access-insufficient = недостаточно доступа!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
no-power-source = нет источника питания!
# machine draft
panel-open = панель открыта!
# machine draft
already = уже идёт { $a1 }!
# machine draft
shutting-down = выключение
# machine draft
starting-up = запуск
# machine draft
modsuit = МОД-костюм: { $a1 }.
# machine draft
control-unit-offline-module-capability-r = Блок управления отключён. Возможность модуля удалена.
# machine draft
critical-error-in-sealing-systems-revert = Критическая ошибка в системах герметизации. Откат процесса.
# machine draft
systems = Системы { $a1 }, { $a2 }.
# machine draft
started-up-parts-sealed-welcome = запущено. Части загерметизированы. Добро пожаловать
# machine draft
shut-down-parts-unsealed-goodbye = выключено. Части разгерметизированы. До свидания
# machine draft
systems-2 = <b>СИСТЕМЫ { $a1 }: "{ $a2 }"</b>
# machine draft
activated-welcome = АКТИВИРОВАНЫ. ДОБРО ПОЖАЛОВАТЬ
# machine draft
deactivated-goodbye = ДЕАКТИВИРОВАНЫ. ПРОЩАЙТЕ
# machine draft
text = { CAPITALIZE($a1) } { $a2 }.
