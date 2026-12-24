# machine draft
you-cant-eat = Вы не можете съесть { CASE($a1, "acc") }!
# BandaStation: code/modules/clothing/clothing.dm
you-require-3-to-repair = Вам требуется три { CASE($a1, "gen") }, чтобы починить { $a2 }.
# BandaStation: code/modules/clothing/clothing.dm
you-begin-fixing-the-damage-to-with = Вы начинаете чинить повреждения на { CASE($a1, "pre") }...
# BandaStation: code/modules/clothing/clothing.dm
you-fix-the-damage-on = Вы починили повреждения на { CASE($a1, "pre") }.
# BandaStation: code/modules/clothing/clothing.dm
torn = рвётся
# BandaStation: code/modules/clothing/clothing.dm
burned = прогорает
# machine draft
the-on-s-is-away = Одежда { CASE($a2, "gen") } ({ $a3 }) { $a4 } на { CASE($a1, "pre") }!
# machine draft
the-on-your-is-away = Ваша одежда ({ $a2 }) { $a3 } на { CASE($a1, "pre") }!
# machine draft
damaged = { GENDER($a1) ->
        [female] повреждённая
        [neuter] повреждённое
        [plural] повреждённые
       *[male] повреждённый
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
            [female] повреждённой
            [neuter] повреждённого
            [plural] повреждённых
           *[male] повреждённого
        } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
            [female] повреждённой
            [neuter] повреждённому
            [plural] повреждённым
           *[male] повреждённому
        } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
            [female] повреждённую
            [neuter] повреждённое
            [plural] повреждённые
           *[male] повреждённый
        } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
            [female] повреждённой
            [neuter] повреждённым
            [plural] повреждёнными
           *[male] повреждённым
        } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
            [female] повреждённой
            [neuter] повреждённом
            [plural] повреждённых
           *[male] повреждённом
        } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
mangy = { GENDER($a1) ->
        [female] облезлая
        [neuter] облезлое
        [plural] облезлые
       *[male] облезлый
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
            [female] облезлой
            [neuter] облезлого
            [plural] облезлых
           *[male] облезлого
        } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
            [female] облезлой
            [neuter] облезлому
            [plural] облезлым
           *[male] облезлому
        } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
            [female] облезлую
            [neuter] облезлое
            [plural] облезлые
           *[male] облезлый
        } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
            [female] облезлой
            [neuter] облезлым
            [plural] облезлыми
           *[male] облезлым
        } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
            [female] облезлой
            [neuter] облезлом
            [plural] облезлых
           *[male] облезлом
        } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
tattered = { GENDER($a1) ->
        [female] потрёпанная
        [neuter] потрёпанное
        [plural] потрёпанные
       *[male] потрёпанный
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
            [female] потрёпанной
            [neuter] потрёпанного
            [plural] потрёпанных
           *[male] потрёпанного
        } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
            [female] потрёпанной
            [neuter] потрёпанному
            [plural] потрёпанным
           *[male] потрёпанному
        } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
            [female] потрёпанную
            [neuter] потрёпанное
            [plural] потрёпанные
           *[male] потрёпанный
        } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
            [female] потрёпанной
            [neuter] потрёпанным
            [plural] потрёпанными
           *[male] потрёпанным
        } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
            [female] потрёпанной
            [neuter] потрёпанном
            [plural] потрёпанных
           *[male] потрёпанном
        } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# BandaStation: code/modules/clothing/clothing.dm
completely-shredded-and-require-mending = <b>Материалы одежды повреждены и требуют починки, прежде чем можно будет носить!</b>
# machine draft
the-is-useless-and-requires-mending = <b>{ CAPITALIZE(CASE($a1, "nom")) } { GENDER($a1) ->
        [female] бесполезна
        [neuter] бесполезно
        [plural] бесполезны
       *[male] бесполезен
    } и { GENDER($a1) ->
        [plural] требуют
       *[other] требует
    } починки!</b>
# machine draft
the-is-heavily-shredded = { CAPITALIZE(CASE($a1, "nom")) } сильно изорван{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
the-is-partially-shredded = { CAPITALIZE(CASE($a1, "nom")) } частично изорван{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
s-storage-opens-when-clicked = Хранилище { CASE($a1, "gen") } открывается по щелчку.{"\u000A"}
# machine draft
s-storage-opens-when-dragged-to-yourself = Хранилище { CASE($a1, "gen") } открывается, когда его перетаскивают на себя.{"\u000A"}
# machine draft
can-store-item-that-are-or-smaller = { CAPITALIZE(CASE($a1, "nom")) } может хранить { $a2 } { $a2 ->
        [one] предмет
       *[few] предмета
        [many] предметов
    } размера { $a3 } или меньше.{"\u000A"}
# machine draft
you-can-quickly-remove-an-item-from = Вы можете быстро достать предмет из { CASE($a1, "gen") } правым кликом.{"\u000A"}
# machine draft
adding-or-removing-items-from-makes-no = Добавление и извлечение предметов из { CASE($a1, "gen") } не издаёт шума.{"\u000A"}
# BandaStation: code/modules/clothing/clothing.dm
it-has-a-tag-listing-its-protection = Имеется <a href='byond://?src={ $a1 };list_armor=1'>бирка</a>, указывающая классы защиты.
# BandaStation: code/modules/clothing/clothing.dm
looks-crisp-and-pristine = { CAPITALIZE($a1) } выглядит свежим и нетронутым.
# BandaStation: code/modules/clothing/clothing.dm
thick = плотный
# BandaStation: code/modules/clothing/clothing.dm
protects-from-most-injections-and-sprays = Защищает от большинства инъекций и спреев.
# BandaStation: code/modules/clothing/clothing.dm
magical = магический
# BandaStation: code/modules/clothing/clothing.dm
allows-magical-beings-to-cast-spells-whe = Позволяет магическим существам произносить заклинания, пока надет { $a1 }.
# BandaStation: code/modules/clothing/clothing.dm
pressure-proof = герметичный
# BandaStation: code/modules/clothing/clothing.dm
protects-the-wearer-from-extremely-low-o = Защищает носителя от чрезвычайно низкого и высокого давления, например как вакуум космоса.
# BandaStation: code/modules/clothing/clothing.dm
pepper-proof = перцестойкий
# BandaStation: code/modules/clothing/clothing.dm
protects-the-wearer-from-the-effects-of = Защищает носителя от воздействия перцового баллончика.
# BandaStation: code/modules/clothing/clothing.dm
high = высоких
# BandaStation: code/modules/clothing/clothing.dm
very-high = очень высоких
# BandaStation: code/modules/clothing/clothing.dm
extremely-high = чрезвычайно высоких
# BandaStation: code/modules/clothing/clothing.dm
low = низких
# BandaStation: code/modules/clothing/clothing.dm
very-low = очень низких
# BandaStation: code/modules/clothing/clothing.dm
extremely-low = чрезвычайно низких
# BandaStation: code/modules/clothing/clothing.dm
thermally-insulated = термоизолированный
# machine draft
protects-the-wearer-from-temperatures = Защищает владельца от { $a1 } температур.
# BandaStation: code/__HELPERS/_lists.dm
and = {" "}и{" "}
# BandaStation: code/modules/clothing/clothing.dm
tactile = тактильный
# machine draft
decreases-the-time-it-takes-to-pick = Сокращает время подбора существ на { $a1 }.
# BandaStation: code/modules/clothing/clothing.dm
n2-seconds = две секунды
# BandaStation: code/modules/clothing/clothing.dm
n1-second = одну секунду
# BandaStation: code/modules/clothing/clothing.dm
sterile = стерильный
# BandaStation: code/modules/clothing/clothing.dm
increases-the-speed-at-which-reagents-ar = Увеличивает скорость введения реагентов на { $a1 }%.
# BandaStation: code/modules/clothing/clothing.dm
secure = сдерживающий
# BandaStation: code/modules/clothing/clothing.dm
increases-the-speed-at-which-you-apply = Увеличивает скорость, с которой вы применяете стяжки или наручники.
# BandaStation: code/modules/clothing/clothing.dm
emp-resistant = ЭМИ-устойчивый
# BandaStation: code/modules/clothing/clothing.dm
reduces-the-effects-of-incoming-electrom = Снижает воздействие электромагнитных импульсов на носителя.
# BandaStation: code/modules/clothing/clothing.dm
clothing = надеваемый предмет
# BandaStation: code/modules/clothing/clothing.dm
armor-i-x = <b><u>БРОНЯ (I-X)</u></b>
# BandaStation: code/modules/clothing/clothing.dm
durability-i-x = <b><u>ПРОЧНОСТЬ (I-X)</u></b>
# BandaStation: code/modules/clothing/clothing.dm
because-this-item-is-worn-on-the = Поскольку этот предмет носится на голове и закрывает рот, он блокирует щупальца лицехвата, убивая его.
# BandaStation: code/modules/clothing/clothing.dm
facehuggers = лицехватов
# BandaStation: code/modules/clothing/clothing.dm
pepperspray = перцовый баллончик
# BandaStation: code/modules/clothing/clothing.dm
coverage = <b><u>ПОКРЫТИЕ</u></b>
# BandaStation: code/modules/clothing/clothing.dm
it-will-block = Блокирует { $a1 }.
# BandaStation: code/__HELPERS/mobs.dm
head = голова
# BandaStation: code/modules/clothing/clothing.dm
torso = торс
# BandaStation: code/modules/clothing/clothing.dm
arms = руки
# BandaStation: code/modules/clothing/clothing.dm
legs = ноги
# BandaStation: code/modules/clothing/clothing.dm
it-covers-the-wearers = Покрывает { $a1 } носителя.
# BandaStation: code/modules/clothing/clothing.dm
it = Защищает
# machine draft
when-sealed-it = В запечатанном виде оно
# machine draft
will-protect-the-wearers-bodyparts-that = { $a1 ->
        [It] Защищает
       *[other] В герметичном состоянии защищает
    } прикрываемые части тела владельца от этой угрозы: { $a2 }.
# machine draft
low-pressure = низкое давление
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
minor = лёгкие
# BandaStation: code/modules/clothing/clothing.dm
some = небольшую
# BandaStation: code/modules/clothing/clothing.dm
extreme = экстремальную
# BandaStation: code/modules/clothing/clothing.dm
offers-the-wearer-protection-from-heat-u = { CAPITALIZE(CASE($a1, "nom")) } обеспечивает владельцу { $a2 } защиту от перегрева с точностью до { $a3 }° по Кельвину.
# machine draft
it-will-insulate-the-wearer-from = Он изолирует владельца от { CASE($a1, "gen") }.
# BandaStation: code/modules/clothing/clothing.dm
while-not-as-dangerous-as-the-lack = Хотя это и не так опасно, как отсутствие давления, чрезвычайно низкая температура в космосе также представляет опасность.
# BandaStation: code/modules/clothing/clothing.dm
the-cold-of-space-down-to-kelvin = холода космоса до { $a1 }° по Кельвину
# BandaStation: code/modules/clothing/clothing.dm
cold-down-to-kelvin = холода до { $a1 }° по Кельвину
# BandaStation: code/modules/clothing/clothing.dm
no-armor-or-durability-information-avail = Нет информации о прочности или защите.
# BandaStation: code/modules/clothing/clothing.dm
protection-classes = <b>КЛАССЫ ЗАЩИТЫ</b><hr>{ $a1 }
# machine draft
your-start-to-fall-apart = { GENDER($a1) ->
        [female] Ваша
        [neuter] Ваше
        [plural] Ваши
       *[male] Ваш
    } { $a1 } { GENDER($a1) ->
        [plural] начинают
       *[other] начинает
    } разваливаться!
# machine draft
start-to-fall-apart = { CAPITALIZE(CASE($a1, "nom")) } { GENDER($a1) ->
        [plural] начинают
       *[other] начинает
    } разваливаться!
# BandaStation: code/modules/clothing/clothing.dm
is-consumed-until-naught-but-shreds-rema = { CAPITALIZE(CASE($a1, "nom")) } поглощается, оставляя от себя только небольшие ошмётки!
# BandaStation: code/modules/clothing/clothing.dm
falls-apart-into-little-bits = { CAPITALIZE(CASE($a1, "nom")) } распадается на маленькие кусочки!
# machine draft
s-fall-off-completely-shredded = { CAPITALIZE(CASE($a2, "nom")) } { GENDER($a2) ->
        [plural] разваливаются на кусочки и спадают
       *[other] разваливается на кусочки и спадает
    } с { CASE($a1, "gen") }!
# machine draft
your-fall-off-completely-shredded = <b>{ CAPITALIZE(CASE($a1, "nom")) } { GENDER($a1) ->
        [plural] разваливаются на кусочки и спадают
       *[other] разваливается на кусочки и спадает
    } с вас!</b>
# machine draft
fall-apart-completely-shredded = { CAPITALIZE(CASE($a1, "nom")) } { GENDER($a1) ->
        [plural] разваливаются
       *[other] разваливается
    } на кусочки!
# machine draft
shredded = { GENDER($a1) ->
        [female] изорванная
        [neuter] изорванное
        [plural] изорванные
       *[male] изорванный
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
            [female] изорванной
            [neuter] изорванного
            [plural] изорванных
           *[male] изорванного
        } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
            [female] изорванной
            [neuter] изорванному
            [plural] изорванным
           *[male] изорванному
        } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
            [female] изорванную
            [neuter] изорванное
            [plural] изорванные
           *[male] изорванный
        } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
            [female] изорванной
            [neuter] изорванным
            [plural] изорванными
           *[male] изорванным
        } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
            [female] изорванной
            [neuter] изорванном
            [plural] изорванных
           *[male] изорванном
        } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# BandaStation: code/modules/clothing/clothing.dm
the-damaged-threads-on-your-chafe = Порванные нити на { CASE($a1, "pre") } трутся и натирают кожу!
# BandaStation: code/modules/clothing/clothing.dm
you-push-out-of-the-way = Вы убираете { $a1 }.
# BandaStation: code/modules/clothing/clothing.dm
you-push-back-into-place = Вы ставите обратно { $a1 }.
# machine draft
the-extremely-low-pressure-is-the-bigges = Главная опасность космического вакуума — крайне низкое давление.
# machine draft
can-store-item = { CAPITALIZE(CASE($a1, "nom")) } может хранить { $a2 } <a href='byond://?src={ $a3 };show_valid_pocket_items=1'>{ $a2 ->
        [one] предмет
        [few] предмета
       *[many] предметов
    }</a>.{"\u000A"}
