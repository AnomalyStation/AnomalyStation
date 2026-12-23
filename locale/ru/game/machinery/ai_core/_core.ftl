# machine draft
it-has-some-bolts-that-look = У него есть <b>болты</b>, которые выглядят { $a1 ->
        [tightened] затянутыми
       *[loosened] ослабленными
    }.
# machine draft
save-this-core-to-a-multitools-buffer = Сохраните это ядро в буфер мультитула и загрузите в стойку модулей, чтобы оно автоматически привязалось при первой загрузке. Иначе оно привяжется{ $a1 } к первой найденной стойке.
# machine draft
there-is-a-slot-for-a-reinforced = Есть <b>слот</b> для панели из усиленного стекла, { CASE($a1, "acc") } можно <b>выломать</b>.
# machine draft
there-are-wires-which-could-be-hooked = Есть провода, которые можно подключить к <b>ММИ или позитронному мозгу</b> или <b>перерезать</b>.
# machine draft
the-monitors-connection-can-be-cut = Соединение монитора можно <b>перерезать</b>{ $a1 }
# machine draft
already-contains-an-active-mind = { CAPITALIZE(CASE($a1, "nom")) } уже содержит активный разум!
# machine draft
installed-in-is-completely-useless = { CAPITALIZE(CASE($a1, "nom")) }, установлен{ GENDER($a1) ->
       *[male] ный
        [female] ная
        [neuter] ное
        [plural] ные
    } в { CASE($a2, "pre") }, совершенно бесполезен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
transfer-successful = Перевод выполнен
# machine draft
there-is-no-ai-loaded-on-this = В этот терминал не загружен ИИ.
# machine draft
its-transmitter-seems-to-be = Похоже, его передатчик <b>{ $a1 ->
        [on] включён
       *[off] выключен
    }</b>.
# machine draft
you-could-it-by-with-a-multitool = Вы можете { $a1 ->
        [deactivate] отключить
       *[activate] включить
    } его с мультитулом: <b>щёлкните правой кнопкой мыши</b>.
# machine draft
error-ai-flush-is-in-progress-cannot = ОШИБКА: Идёт очистка ИИ, невозможно выполнить протокол переноса.
# machine draft
there-is-a-slot-for-a-circuit = Есть <b>слот</b> для платы, каркас можно <b>расплавить</b>.
# machine draft
the-circuit-board-can-be-screwed-into = Плату можно <b>прикрутить</b> на место или <b>поддеть</b> и вынуть.
# machine draft
the-frame-can-be-wired-the-circuit = В каркас можно <b>проложить провода</b>, плату можно <b>открутить</b>.
# machine draft
you-have-been-uploaded-to-a-stationary = Вы загружены в стационарный терминал. Связь с удалёнными устройствами восстановлена.
# machine draft
exe-installed-and-executed-successfully = { CAPITALIZE($a1) } ({ $a2 }.exe): установка и запуск выполнены успешно. Локальная копия удалена.
# machine draft
the-monitor-can-be-screwed-in-the = Монитор { $a1 }можно <b>привинтить</b>, а панель — <b>поддеть</b> и снять.
# machine draft
core-saved-to-buffer = ядро сохранено в буфер
# machine draft
transmitters = передатчики { $a1 ->
        [activated] включены
       *[deactivated] выключены
    }
# machine draft
to-the-stations-core-rack-or = {" "}к стойке ядер станции или
# machine draft
and-neural-interface = и нейроинтерфейс{" "}
# machine draft
the-neural-interface-can-be-screwed-in = {" "}— а нейроинтерфейс <b>привинтить</b>.
# machine draft
has-been-brought-online-at = {" "}выходит в сеть в <b>{ $a1 }</b>.
