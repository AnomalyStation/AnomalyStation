# machine draft
it-has-some-bolts-that-look = У него есть <b>болты</b>, которые выглядят { $a1 }.
# machine draft
save-this-core-to-a-multitools-buffer = Сохраните это ядро в буфер мультитула и загрузите в стойку модулей, чтобы оно автоматически привязалось при первой загрузке. Иначе оно привяжется к первой найденной стойке.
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
its-transmitter-seems-to-be = Похоже, его передатчик <b>{ $a1 }</b>.
# machine draft
you-could-it-by-with-a-multitool = Вы можете { $a1 } это, { $a2 } с помощью мультитула.
# machine draft
error-ai-flush-is-in-progress-cannot = ОШИБКА: Идёт очистка ИИ, невозможно выполнить протокол переноса.
