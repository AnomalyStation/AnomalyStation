# machine draft
is-critically-damaged = { CAPITALIZE(CASE($a1, "nom")) } критически повреждён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
taking-damage = Получаете урон!
# machine draft
hits-nothing-happens = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a2, "acc") }. Ничего не происходит.
# machine draft
error-connection-to-equipment-control-un = Ошибка — соединение с блоком управления оборудованием потеряно.
# machine draft
initialization-of-mmi-failed = инициализация ММИ не удалась!
# machine draft
initialized-mmi = MMI инициализирован
# BandaStation: code/game/machinery/barsigns.dm
access-denied = в доступе отказано!
# machine draft
unable-to-set-id-lock = не удаётся установить блокировку по ID!
# machine draft
id-lock = Блокировка по ID { $a1 ->
        [enabled] включена
       *[disabled] отключена
    }!
# BandaStation: code/game/machinery/barsigns.dm
open-the-panel-first = нужно открыть панель!
# machine draft
already-installed = уже установлено!
# machine draft
installed-power-cell = батарея установлена
# machine draft
installed-scanning-module = модуль сканирования установлен
# machine draft
installed-capacitor = конденсатор установлен
# machine draft
installed-servo = сервопривод установлен
# BandaStation: code/modules/mob/living/carbon/alien/adult/adult_defense.dm
hit = ударяет
# BandaStation: code/_onclick/item_attack.dm
without-leaving-a-mark = , не оставляя следов!
# machine draft
with = { CAPITALIZE(CASE($a1, "nom")) } атакует { CASE($a4, "acc") } с помощью { CASE($a5, "gen") }{ $a6 }
# machine draft
you-with = Вы атакуете { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }{ $a4 }
# machine draft
you-hear-a = Вы слышите звук удара.
# machine draft
panel-blocked = панель заблокирована
# machine draft
panel-open = панель открыта
# machine draft
panel-closed = панель закрыта
# machine draft
access-with-this-dna-denied = доступ с этим ДНК запрещён!
# machine draft
no-parts = нет деталей!
# machine draft
which-part-to-remove = Какую часть снять?
# machine draft
part-removal = Удаление детали
# machine draft
youre-already-repairing-this = вы уже чините это!
# machine draft
its-not-damaged = не повреждено!
# machine draft
started-welding = начата сварка { CASE($a1, "gen") }
# machine draft
started-repairing = начат ремонт { CASE($a1, "gen") }
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-hear-welding = Вы слышите звук сварки.
# machine draft
repaired = Ремонт { CASE($a2, "gen") }: { $a1 ->
        [fully] полный
       *[partially] частичный
    }.
# machine draft
stopped-welding = сварка { CASE($a1, "gen") } прекращена
# machine draft
interrupted-the-repair = ремонт прерван!
# machine draft
the-box-is-empty = коробка пуста!
# machine draft
you-add-to = Вы добавляете в { CASE($a4, "acc") } боеприпасы: { CASE($a2, "nom") } — { $a1 } шт.
# machine draft
ammo-storage-is-full = хранилище боеприпасов заполнено!
# machine draft
cant-use-this-ammo = эти боеприпасы не подходят!
# machine draft
has-been-gibbed-by-having-their-mech = был растерзан из-за уничтожения своего меха.
