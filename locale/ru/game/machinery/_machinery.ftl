# BandaStation: code/game/machinery/_machinery.dm
this-machine-requires-sight-to-use = Чтобы воспользоваться этой машиной, нужно иметь зрение.
# machine draft
smashes-with = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a2, "acc") } { $a4 ->
        [hand] своей рукой
        [hands] своими руками
        [paw] своей лапой
        [paws] своими лапами
       *[other] своей косовидной конечностью
    }.
# machine draft
you-smash-with-your = Вы бьёте { CASE($a1, "acc") } { $a2 ->
        [hand] своей рукой
        [hands] своими руками
        [paw] своей лапой
        [paws] своими лапами
       *[other] своей косовидной конечностью
    }.
# machine draft
you-hear-a = Вы слышите { $a1 ->
        [smash] грохот удара
       *[thud] глухой удар
    }.
# BandaStation: code/game/machinery/_machinery.dm
you-can-no-longer-connect-to-this = Вы больше не можете взаимодействовать с этим устройством!
# BandaStation: code/game/machinery/_machinery.dm
pries-open = { CAPITALIZE(CASE($a1, "nom")) } вскрывает { CASE($a2, "acc") }.
# BandaStation: code/game/machinery/_machinery.dm
you-pry-open = Вы вскрываете { CASE($a1, "acc") }.
# machine draft
maintenance-hatch = техлюк { $a1 ->
        [opened] открыт
       *[closed] закрыт
    }
# BandaStation: code/game/machinery/_machinery.dm
you-rotate = Вы поворачиваете { CASE($a1, "acc") }.
# machine draft
replaced-with = { CAPITALIZE(CASE($a1, "nom")) } заменён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } на { CASE($a2, "acc") }.
# BandaStation: code/game/machinery/_machinery.dm
it-contains-the-following-parts = Внутри имеются следующие компоненты:
# machine draft
text = { CAPITALIZE($a1) } { CASE($a2, "nom") }.
# BandaStation: code/game/machinery/_machinery.dm
it-looks-broken-and-non-functional = Выглядит сломано и нефункционально.
# BandaStation: code/game/machinery/_machinery.dm
it-looks-slightly-damaged = Имеет незначительные повреждения.
# BandaStation: code/game/machinery/_machinery.dm
it-appears-heavily-damaged = Имеет значительные повреждения.
# BandaStation: code/game/machinery/_machinery.dm
its-falling-apart = Разваливается на части!
# BandaStation: code/game/machinery/_machinery.dm
machine = машина
# machine draft
network-alert-hacking-attempt-detected = Сетевая тревога: обнаружена попытка взлома{ $a1 }.
# BandaStation: code/game/machinery/_machinery.dm
in = {" "}в { $a1 }
# BandaStation: code/game/machinery/_machinery.dm
unable-to-pinpoint-location = . Невозможно определить местоположение
# machine draft
who-do-you-wish-to-unbuckle = Кого вы хотите отстегнуть?
# machine draft
unbuckle = Отстегнуть
