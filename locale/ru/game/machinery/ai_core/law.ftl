# machine draft
fasten-it-first = сначала закрепите!
# machine draft
nothing-to-secure-to = не к чему прикрепить!
# machine draft
unsecure-it-first = сначала открепите!
# machine draft
fastened = { $a1 ->
        [un] не закреплено
       *[other] закреплено
    }
# machine draft
securing-to-floor = { $a1 ->
        [un] открепление от пола
       *[other] прикрепление к полу
    }...
# machine draft
secured = { $a1 ->
        [un] откреплено
       *[other] закреплено
    }
# machine draft
linked-core-to-rack = ядро связано со стойкой
# machine draft
to-see-what-modules-are-installed = <b>Осмотрите внимательнее</b>, чтобы увидеть установленные модули.
# machine draft
otherwise-you-can-see-that-out-of = В остальном видно, что заполнено { $a1 } из { $a2 } слотов.
# machine draft
you-also-note-that-the-core-slot = Вы также замечаете, что слот ядра пуст!
# machine draft
it-is-to-the-floor = Оно <b>прикручено</b> к полу{ $a2 }.
# machine draft
and = {" "}и <b>закреплено металлическими кабелями</b>
# machine draft
but-not = , но не <b>закреплено металлическими кабелями</b>
# machine draft
you-cant-quite-make-out-which-modules = Отсюда вы не можете как следует разглядеть, какие модули установлены в { CASE($a1, "pre") }.
# machine draft
text = &bull; { $a1 ->
        [Core] Ядро
       *[other] { $a1 }
    }: { $a2 }
# machine draft
its-smoking = Он дымится.
# machine draft
your-programming-forbids-you-from-using = Ваше программирование запрещает вам это использовать.
# machine draft
you-need-to-hold-an-ai-module = Чтобы вставить модуль ИИ, нужно держать его в руках!
# machine draft
has-no-slots-for-core-modules = У { CASE($a1, "gen") } нет слотов для основных модулей!
# machine draft
you-cant-install-a-core-module-in = Нельзя установить модуль ядра в слот, не предназначенный для ядра!
# machine draft
you-can-only-install-core-modules-in = Модули ядра можно устанавливать только в слот ядра!
# machine draft
you-cant-seem-to-insert-into = Вы не можете вставить { CASE($a1, "acc") } в { CASE($a2, "acc") }!
# machine draft
inserted-slot = вставлено в слот { $a1 }
# machine draft
removed-slot = слот { $a1 } убран
# machine draft
screwing-slot = { $a1 ->
        [un] откручивание
       *[other] прикручивание
    } слота { $a2 }...
# machine draft
welding-slot = { $a1 ->
        [un] срезание сварки со слота
       *[other] приваривание слота
    } { $a2 }...
# machine draft
failed-to-unlink = не удалось отвязать!
# machine draft
unlinked-from = отвязано от { CASE($a1, "gen") }
# machine draft
failed-to-link = не удалось связать!
# machine draft
linked-to = привязано к { CASE($a1, "dat") }
# machine draft
unlinked-silicon = синтетик отвязан
# machine draft
unlinked = отвязано { $a1 }
# machine draft
linked-silicon = синтетик привязан
# machine draft
rack-connection-lost-recalculating-direc = Соединение со стойкой потеряно. Пересчёт директив...
# machine draft
this-is-your-module-rack = Это <b>ваша</b> стойка модулей.
# machine draft
if-you-got-a-bit-closer-you = Подойдя чуть ближе, вы, вероятно, сможете <b>осмотреть внимательнее</b> и увидеть, какие модули установлены.
# machine draft
slot = Слот { $a1 }
# machine draft
text-2 = { CASE($a1, "nom") } «{ $a2 }»
    .gen = { CASE($a1, "gen") } «{ $a2 }»
    .dat = { CASE($a1, "dat") } «{ $a2 }»
    .acc = { CASE($a1, "acc") } «{ $a2 }»
    .ins = { CASE($a1, "ins") } «{ $a2 }»
    .pre = { CASE($a1, "pre") } «{ $a2 }»
    .gender = { GENDER($a1) }
# machine draft
fasten = Закрепить
# machine draft
secure = Закрепить
# machine draft
unfasten = Открепить
# machine draft
unsecure = Открепить
# machine draft
weld-modules-in-ui = Приварить модули (в интерфейсе)
# machine draft
screw-modules-in-ui = Прикрутить модули (в интерфейсе)
# machine draft
repair-modules-in-ui = Починить модули (в интерфейсе)
# machine draft
link-core-to-rack = Привязать ядро к стойке
# machine draft
insert-module = Вставить модуль
