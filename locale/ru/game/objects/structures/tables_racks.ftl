# BandaStation: code/game/objects/structures/tables_racks.dm
its-been-flipped-on-its-side = Он перевёрнут на бок!
# BandaStation: code/game/objects/structures/tables_racks.dm
the-top-is-screwed-on-but-the = Верхняя часть <b>привинчена</b>, но также видны основные <b>болты</b>.
# BandaStation: code/game/objects/structures/tables_racks.dm
flipping-table = переворачиваем стол...
# BandaStation: code/game/objects/structures/tables_racks.dm
flipping-table-upright = поднимаем стол...
# BandaStation: code/game/objects/structures/tables_racks.dm
empties-on = { CAPITALIZE($a1) } опустошает { CASE($a2, "acc") } на { CASE($a3, "acc") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
you-start-disassembling = Вы начинаете разбирать { CASE($a1, "acc") }...
# BandaStation: code/game/objects/structures/tables_racks.dm
you-start-deconstructing = Вы начинаете разбирать { CASE($a1, "acc") }...
# BandaStation: code/game/objects/structures/tables_racks.dm
you-already-have-docked = Вы уже пристыковали { CASE($a1, "acc") }!
# BandaStation: code/game/objects/structures/tables_racks.dm
you-cant-collect-with-that-much-on = Нельзя собрать { CASE($a1, "acc") } с грузом сверху!
# BandaStation: code/game/objects/structures/tables_racks.dm
collects = { CAPITALIZE($a1) } собирает { CASE($a2, "acc") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
you-collect = Вы собираете { CASE($a1, "acc") }.
# machine draft
a-square-of-on-four-legs-it = Квадратный { $a1 } из { CASE($a2, "gen") } на четырёх ножках. Не двигается.
# BandaStation: code/game/objects/structures/tables_racks.dm
amalgamation = сплав
# BandaStation: code/game/objects/structures/tables_racks.dm
piece = кусок
# BandaStation: code/game/objects/structures/tables_racks.dm
breaks = { CAPITALIZE($a1) } разбивается!
# BandaStation: code/game/objects/structures/tables_racks.dm
you-hear-breaking-glass = Вы слышите звук разбивающегося стекла.
# BandaStation: code/game/objects/structures/tables_racks.dm
the-top-cover-has-been-welded-loose = Верхняя крышка была <i>приварена</i> неплотно, и <b>болты</b> основной рамы остались видны.
# BandaStation: code/game/objects/structures/tables_racks.dm
the-top-cover-is-firmly-welded-on = Верхняя крышка прочно <b>приварена</b>.
# BandaStation: code/game/objects/structures/tables_racks.dm
you-start-strengthening-the-reinforced-t = Вы начинаете усиливать укрепленный стол...
# BandaStation: code/game/objects/structures/tables_racks.dm
you-strengthen-the-table = Вы укрепляете стол.
# BandaStation: code/game/objects/structures/tables_racks.dm
you-start-weakening-the-reinforced-table = Вы начинаете ослаблять укрепленный стол...
# BandaStation: code/game/objects/structures/tables_racks.dm
you-weaken-the-table = Вы ослабляете стол.
# BandaStation: code/game/objects/structures/tables_racks.dm
lays-down-on = { CAPITALIZE($a1) } ложится на { CASE($a2, "acc") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
you-lay-down-on = Вы ложитесь на { CASE($a1, "acc") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
lays-down-on-2 = { CAPITALIZE($a1) } кладёт { CASE($a2, "acc") } на { CASE($a3, "acc") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
lays-you-down-on = { CAPITALIZE($a1) } кладёт вас на { CASE($a2, "acc") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
gets-up-from = { CAPITALIZE($a1) } встаёт с { CASE($a2, "gen") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
you-get-up-from = Вы встаёте с { CASE($a1, "gen") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
pulls-up-from = { CAPITALIZE($a1) } отстёгивает { CASE($a2, "acc") } с { CASE($a3, "gen") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
pulls-you-up-from = { CAPITALIZE($a1) } отстёгивает вас с { CASE($a2, "gen") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
mask-already-attached = маска уже прикреплена!
# BandaStation: code/game/objects/structures/tables_racks.dm
mask-attached = маска прикреплена
# BandaStation: code/game/objects/structures/tables_racks.dm
tank-already-attached = баллон уже подключён!
# BandaStation: code/game/objects/structures/tables_racks.dm
does-not-fit = не подходит!
# BandaStation: code/game/objects/structures/tables_racks.dm
tank-attached = баллон прикреплён
# BandaStation: code/game/objects/structures/tables_racks.dm
mask-detached = маска снята
# BandaStation: code/game/objects/structures/tables_racks.dm
detaching-the-tank = отсоединяем баллон...
# BandaStation: code/game/objects/structures/tables_racks.dm
tank-detached = баллон отсоединён
# machine draft
it-has-secured-to-it-with-a = К нему парой { $a2 } прикреплён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } { CASE($a1, "nom") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
bolts = болтов
# BandaStation: code/game/objects/structures/tables_racks.dm
you-can-connect-s-internals-to-by = Вы можете подключить { CASE($a2, "acc") } к { CASE($a1, "dat") } перетащив { CASE($a3, "acc") } на пациента.
# BandaStation: code/game/objects/structures/tables_racks.dm
it-has-an-attachment-slot-for-an = Под ним имеется прорезь для крепления баллона.
# machine draft
it-has-attached-to-its-side-the = Сбоку прикреплён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } { CASE($a1, "nom") }, трубка закреплена одним { $a2 }.
# BandaStation: code/game/objects/structures/tables_racks.dm
screw = винтом
# BandaStation: code/game/objects/structures/tables_racks.dm
you-can-detach-the-mask-by-right = Вы можете снять маску, щёлкнув правой кнопкой мыши по { CASE($a1, "dat") } пустой рукой.
# BandaStation: code/game/objects/structures/tables_racks.dm
theres-a-port-for-a-breathing-mask = На боку есть отверстие для трубки дыхательной маски.
# BandaStation: code/game/objects/structures/tables_racks.dm
no-mask-attached = нет прикреплённой маски
# BandaStation: code/game/objects/structures/tables_racks.dm
hands-busy = руки заняты!
# BandaStation: code/game/objects/structures/tables_racks.dm
you-pull-out-from = Вы вытаскиваете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
no-internals-connector = нет маски для подключения!
# BandaStation: code/game/objects/structures/tables_racks.dm
no-tank-attached = баллон не прикреплён!
# BandaStation: code/game/objects/structures/tables_racks.dm
begins-connecting-s-to-s = { CAPITALIZE($a1) } начинает подключать { CASE($a3, "acc") } от { CASE($a2, "gen") } к { GENDER($a4) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } { $a5 }.
# BandaStation: code/game/objects/structures/tables_racks.dm
you-begin-connecting-s-to-s = Вы начинаете подключать { $a2 } от { CASE($a1, "gen") } к { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } { $a4 }...
# BandaStation: code/game/objects/structures/tables_racks.dm
begins-connecting-s-to-your = { CAPITALIZE($a1) } начинает подключать { CASE($a3, "acc") } от { CASE($a2, "gen") } к вашим { $a4 }!
# machine draft
you-connect-s-to-s = Вы соединяете { CASE($a2, "acc") } { CASE($a1, "gen") } с { CASE($a4, "ins") } { CASE($a3, "gen") }.
# machine draft
connects-s-to-your = { CAPITALIZE(CASE($a1, "nom")) } соединяет { CASE($a3, "acc") } { CASE($a2, "gen") } с вашим { CASE($a4, "ins") }!
# BandaStation: code/game/objects/structures/tables_racks.dm
s-tube-overextends-and-it-comes-out = Трубка { CASE($a1, "gen") } слишком растягивается, и она выскальзывает у вас из рук!
# BandaStation: code/game/objects/structures/tables_racks.dm
snaps-back-into = { CAPITALIZE($a1) } возвращается в { CASE($a2, "acc") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
its-held-together-by-a-couple-of = Он скрепляется парой <b>болтов</b>.
# BandaStation: code/game/objects/structures/tables_racks.dm
kicks = { CAPITALIZE($a1) } пинает { CASE($a2, "acc") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
you-start-constructing-a-rack = Вы начинаете собирать подставку...
# BandaStation: code/game/objects/structures/tables_racks.dm
assembles = { CAPITALIZE($a1) } собирает { CASE($a2, "acc") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
you-assemble = Вы собираете { CASE($a1, "acc") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
smashes-into-bits = { CAPITALIZE($a1) } разбивается на куски!
# BandaStation: code/game/objects/structures/tables_racks.dm
you-hear-the-loud-cracking-of-wood = Вы слышите громкий треск раскалывающегося дерева.
# machine draft
deconstruct = Разобрать
# machine draft
disassemble = Разобрать
# machine draft
flip = Перевернуть
# machine draft
deal-card = Раздать карту
# machine draft
deal-card-faceup = Раздать карту лицом вверх
# machine draft
strengthen = Укрепить
# machine draft
weaken = Ослабить
# machine draft
take-mask = Снять маску
# machine draft
detach-mask = Отсоединить маску
# machine draft
attach-mask = Присоединить маску
# machine draft
detach-tank = Отсоединить баллон
# machine draft
attach-tank = Присоединить баллон
# machine draft
construct-rack = Собрать стеллаж
