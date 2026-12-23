# machine draft
cig-in-the-way = сигарета мешает!
# machine draft
there-is-a-jammed-into-the-filter = В слот фильтра застрял{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } { $a1 }.
# machine draft
has-slot-for-filters = В { CASE($a1, "pre") } { $a2 } { $a2 ->
        [one] слот
       *[few] слота
        [many] слотов
    } для фильтров.
# machine draft
currently-there-filter-with-durability = Сейчас установлено: { $a2 } { $a2 ->
        [one] фильтр
        [few] фильтра
       *[many] фильтров
    } с прочностью { $a3 }%.
# machine draft
the-filters-can-be-removed-by-right = Фильтры можно снять правым кликом пустой рукой по { CASE($a1, "dat") }.
# machine draft
cant-hold-that = нельзя это держать!
# machine draft
filters-in-the-mask = фильтры в маске!
# machine draft
your-clown-mask-has-now-morphed-into = Ваша маска клоуна теперь превратилась в { CASE($a1, "acc") }, хвала Хонкматери!
# machine draft
your-mime-mask-has-now-morphed-into = Ваша маска мима превратилась в { CASE($a1, "acc") }!
# machine draft
the-tiki-mask-has-now-changed-into = Маска тики превратилась в маску { CASE($a1, "gen") }!
