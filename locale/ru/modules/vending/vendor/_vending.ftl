# machine draft
panel = { $a1 ->
        [Close] Закрыть
       *[Open] Открыть
    } панель
# machine draft
restock-vending-machine = Пополнить торговый автомат{ $a1 }
# machine draft
and-collect = {" "}и собрать { CASE($a1, "acc") }
# machine draft
its-maintenance-panel-can-be = Его техническую панель можно { $a2 ->
        [closed] <b>закрутить</b>
       *[open] <b>открутить</b>
    } отвёрткой.
# machine draft
the-machine-may-be-apart = Машину можно разобрать <b>ломом</b>.
# machine draft
can-be-restocked-with-with-the-panel = { CAPITALIZE(CASE($a1, "nom")) } можно пополнить { CASE($a2, "ins") } при открытой панели.
# machine draft
text = { $a1 } { $a2 }
# machine draft
is-fully-stocked = { CAPITALIZE(CASE($a1, "nom")) } полностью заполнен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
it-should-have-a-handfull-of-stored = Судя по недостающим предметам, там должна храниться горсть { CASE($a1, "gen") }.
# machine draft
it-should-have-at-least-a-full = Внутри должна быть как минимум целая зарплата в кредитах!
# machine draft
this-boards-card-reader-component-has-be = Модуль считывателя карт на этой плате вырезан вместе с диском выбора бренда.
# machine draft
product-lock-disabled = блокировка товаров отключена
# machine draft
deconstruct = Разобрать
# machine draft
secure = Закрепить
# machine draft
unsecure = Открепить
# machine draft
right-machine = Поставить автомат на ножки
# machine draft
load-item = Загрузить товар
