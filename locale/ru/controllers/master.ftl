# machine draft
initializing-subsystems = Инициализация подсистем...
# machine draft
critical-failed-to-initialize = КРИТИЧНО: не удалось инициализировать { CASE($a1, "acc") }
# machine draft
initializations-complete-within-second = Инициализация завершена за { $a1 } { $a1 ->
        [one] секунду
       *[few] секунды
        [many] секунд
    }!
# BandaStation: code/modules/language/draconic.dm
s = с
# machine draft
failed-to-initialize-subsystem-after = Не удалось инициализировать подсистему { $a1 } после
# machine draft
initialized-subsystem-within = Подсистема { $a1 } инициализирована за
# machine draft
initialized-subsystem-with-errors-within = Подсистема { $a1 } инициализирована с ошибками в пределах
# machine draft
second = { CAPITALIZE($a1) } { $a2 } { $a2 ->
         [one] секунду
         [many] секунд
        *[few] секунды
    }!
