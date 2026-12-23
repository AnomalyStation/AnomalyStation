# machine draft
now = { $a1 ->
        [attacking] теперь атакует
        [collecting] теперь собирает
       *[other] режим переключён
    }
# machine draft
look-slightly-dented = { CAPITALIZE(WORD($a1)) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } слегка помят{ GENDER($a1) ->
        [female] ой
        [neuter] ым
        [plural] ыми
       *[other] ым
    }.
# machine draft
look-severely-dented = { CAPITALIZE(WORD($a1)) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } сильно помят{ GENDER($a1) ->
        [female] ой
        [neuter] ым
        [plural] ыми
       *[other] ым
    }!
# machine draft
mod-capacity-remaining = Осталось <b>{ $a1 }%</b> ёмкости модулей.
# BandaStation: code/modules/projectiles/guns/energy/kinetic_accelerator.dm
there-is-installed-using-capacity = Имеет установленный модуль '{ $a1 }', использующий <b>{ $a2 }%</b> вместимости.
# machine draft
the-appears-to-be-in-sleep-mode = { CAPITALIZE(CASE($a1, "nom")) }, похоже, в <b>спящем режиме</b>. Вы можете восстановить нормальные функции, <b>постучав</b> по нему.
# machine draft
cant-repair-in-attack-mode = нельзя чинить в режиме атаки!
# machine draft
at-full-integrity = полная целостность!
# machine draft
successfully-repaired = успешно починено!
# machine draft
you-dump-your-stored-ore = Вы вываливаете накопленную руду.
