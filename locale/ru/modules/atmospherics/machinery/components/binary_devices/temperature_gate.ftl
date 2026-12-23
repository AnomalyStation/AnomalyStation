# machine draft
this-device-will-let-gas-flow-if = Это устройство пропускает газ, если температура газа на входе { $a1 ->
         [higher] выше
        *[lower] ниже
    } температуры, заданной в интерфейсе.
# machine draft
the-device-settings-can-be-restored-if = Настройки устройства можно восстановить, использовав на нём мультитул.
# machine draft
the-sensors-settings-can-be-changed-by = Настройки датчика можно изменить, применив к устройству мультитул.
# machine draft
turned = { $a1 ->
        [on] включено
       *[off] выключено
    }
# machine draft
target-temperature-set-to-k = целевая температура: { $a1 } К
# machine draft
maximize-target-temperature = Температура на максимум
# machine draft
turn = { $a1 ->
    [off] Выключить
   *[on] Включить
 }
# machine draft
you-cannot-unwrench-turn-it-off-first = Нельзя открутить { CASE($a1, "acc") }, сначала выключите!
# machine draft
you-set-the-s-sensors-to-release = Вы настраиваете датчики { CASE($a1, "gen") } на выпуск газов, когда температура выше заданной.
# machine draft
you-set-the-s-sensors-to-the = Вы возвращаете датчики { CASE($a1, "gen") } к настройкам по умолчанию.
