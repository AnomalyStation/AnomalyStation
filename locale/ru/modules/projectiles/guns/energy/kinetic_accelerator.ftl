# machine draft
mod-capacity-remaining = Осталось <b>{ $a1 }%</b> ёмкости модулей.
# BandaStation: code/modules/projectiles/guns/energy/kinetic_accelerator.dm
you-can-use-a-crowbar-to-remove = Вы можете использовать <b>ломик</b> для снятия всех модулей или <b>ПКМ</b> пустой рукой для снятия определенного.
# BandaStation: code/modules/projectiles/guns/energy/kinetic_accelerator.dm
there-is-installed-using-capacity = Имеет установленный модуль '{ $a1 }', использующий <b>{ $a2 }%</b> вместимости.
# BandaStation: code/modules/projectiles/guns/energy/kinetic_accelerator.dm
you-pry-all-the-modifications-out = Вы вытаскиваете все модули.
# BandaStation: code/modules/projectiles/guns/energy/kinetic_accelerator.dm
there-are-no-modifications-currently-ins = Не имеются установленные модули.
# BandaStation: code/modules/projectiles/guns/energy/kinetic_accelerator.dm
youre-struck-by-a = Вас поражает { $a1 }!
# BandaStation: code/modules/projectiles/guns/energy/kinetic_accelerator.dm
occupies-of-mod-capacity = Занимает <b>{ $a1 }%</b> вместимости модулей.
# BandaStation: code/modules/projectiles/guns/energy/kinetic_accelerator.dm
the-modkit-youre-trying-to-install-is = Этот модуль поддерживается только дронами.
# BandaStation: code/modules/projectiles/guns/energy/kinetic_accelerator.dm
the-modkit-youre-trying-to-install-is-2 = Этот модуль не поддерживается модулями.
# machine draft
the-modkit-youre-trying-to-install-would = Модкит, который вы пытаетесь установить, конфликтует с уже установленным. Сначала снимите существующие модкиты.
# machine draft
you-dont-have-room-remaining-needed-to = Для установки этого модкита недостаточно места (<b>{ $a1 }%</b> осталось, нужно { $a2 }%). Используйте лом или щёлкните правой кнопкой пустой рукой, чтобы снять существующие модкиты.
# BandaStation: code/modules/projectiles/guns/energy/kinetic_accelerator.dm
you-install-the-modkit = Вы устанавливаете модуль.
# BandaStation: code/modules/projectiles/guns/energy/kinetic_accelerator.dm
choose-color = Выбор цвета
# machine draft
weakened = { GENDER($a1) ->
        [female] ослабленная
        [neuter] ослабленное
        [plural] ослабленные
       *[male] ослабленный
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] ослабленной
        [neuter] ослабленного
        [plural] ослабленных
       *[male] ослабленного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] ослабленной
        [neuter] ослабленному
        [plural] ослабленным
       *[male] ослабленному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] ослабленную
        [neuter] ослабленное
        [plural] ослабленные
       *[male] ослабленный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] ослабленной
        [neuter] ослабленным
        [plural] ослабленными
       *[male] ослабленным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] ослабленной
        [neuter] ослабленном
        [plural] ослабленных
       *[male] ослабленном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
detach-a-modkit = Снять модкит
# machine draft
eject-all-modkits = Извлечь все модкиты
