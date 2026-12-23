# machine draft
now = теперь { $a1 }
# machine draft
look-slightly-dented = { CAPITALIZE(CASE($a1, "nom")) } выгляд{ GENDER($a1) ->
       *[male] {""}
        [female] и
        [neuter] и
        [plural] я
    }т слегка помятым.
# machine draft
look-severely-dented = { CAPITALIZE(CASE($a1, "nom")) } выгляд{ GENDER($a1) ->
       *[male] {""}
        [female] и
        [neuter] и
        [plural] я
    }т сильно помятым!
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
