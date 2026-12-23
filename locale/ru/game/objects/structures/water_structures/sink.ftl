# machine draft
a-water-recycler-is-installed-it-looks = Установлен водный рециркулятор. Похоже, его можно вынуть ломом.
# machine draft
liquids-remaining = Осталось жидкостей: { $a1 }/{ $a2 }.
# machine draft
you-could-it-with-a-container-to = <b>ПКМ</b> по раковине с ёмкостью в руке, чтобы вылить содержимое в слив.
# machine draft
the-sink-is-dry = Раковина пуста!
# machine draft
someones-already-washing-here = Кто-то уже моется здесь!
# machine draft
face = лицо
# machine draft
hands = руки
# machine draft
starts-washing = { CAPITALIZE(CASE($a1, "nom")) } начинает мыть { $a3 }...
# machine draft
you-start-washing-your = Вы начинаете мыть { $a1 ->
        [face] лицо
       *[hands] руки
    }...
# machine draft
your-hands-are-covered-by-something = Ваши руки чем-то покрыты!
# machine draft
washes-using = { CAPITALIZE(CASE($a1, "nom")) } моет { $a3 } с помощью { CASE($a4, "gen") }.
# machine draft
you-wash-your-using = Вы моете { $a1 ->
        [face] лицо
       *[hands] руки
    } с помощью { CASE($a2, "gen") }.
# machine draft
is-dry = { CAPITALIZE(CASE($a1, "nom")) } пуст{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
you-fill-from = Вы наполняете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
you-wet-in = Вы смачиваете { CASE($a1, "acc") } в { CASE($a2, "pre") }.
# machine draft
there-is-already-has-a-water-recycler = Здесь уже установлен рекуператор воды.
# machine draft
looks-like-theres-something-left-in-the = Похоже, в банке что-то осталось
# machine draft
you-washed-the-jar-ridding-it-of = Вы промыли банку, избавив её от рассола.
# machine draft
you-start-washing = Вы начинаете мыть { CASE($a1, "acc") }...
# machine draft
shocks-self-while-attempting-to-wash-the = { CAPITALIZE(CASE($a1, "nom")) } бьёт себя током, пытаясь вымыть { GENDER($a3) ->
         [female] включённую
         [neuter] включённое
         [plural] включённые
        *[male] включённый
    } { CASE($a3, "acc") }!
# machine draft
you-unwisely-attempt-to-wash-while-its = Вы неразумно пытаетесь постирать { CASE($a1, "acc") }, пока { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } на вас.
# machine draft
washes-using-2 = { CAPITALIZE(CASE($a1, "nom")) } моет { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
you-wash-using = Вы моете { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# machine draft
empties-into = { CAPITALIZE(CASE($a1, "nom")) } высыпает { CASE($a2, "acc") } в { CASE($a3, "acc") }.
# machine draft
you-empty-into-washing-its-contents-down = Вы выливаете { CASE($a1, "acc") } в { CASE($a2, "acc") }, смывая содержимое в слив.
# machine draft
there-isnt-a-water-recycler-to-remove = Нет водоочистителя, который можно снять.
# machine draft
you-remove-the-water-reclaimer-from = Вы снимаете рекуператор воды с { CASE($a1, "gen") }.
# machine draft
it-has-a-installed = Установлен <b>рециркулятор воды</b>.
# machine draft
it-can-be-fitted-with-a = Сюда можно установить <b>рециркулятор воды</b>.
# machine draft
already-empty = уже пусто!
# machine draft
water-recycler-installed = установлен рециркулятор воды!
# machine draft
wash-hands = Вымыть руки
# machine draft
fill-container = Наполнить ёмкость
# machine draft
drain-container = Слить из ёмкости
# machine draft
wet-mop = Намочить швабру
# machine draft
wash-out-mop = Прополоскать швабру
# machine draft
install-recycler = Установить переработчик
# machine draft
clean-pickle-jar = Помыть банку из-под огурцов
# machine draft
clean-item = Помыть предмет
