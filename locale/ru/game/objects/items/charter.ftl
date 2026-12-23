# machine draft
the-has-already-been-named = { CAPITALIZE(CASE($a1, "nom")) } уже получил{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } имя!
# machine draft
the-crew-has-already-settled-into-the = Экипаж уже втянулся в смену. Вероятно, не стоит переименовывать { CASE($a1, "acc") } прямо сейчас.
# machine draft
youre-still-waiting-for-approval-from-yo = Вы всё ещё ждёте одобрения работодателей на предложенную смену имени, лучше пока подождать.
# machine draft
what-do-you-want-to-name-keep = Как вы хотите назвать { CASE($a1, "acc") }? Помните, что особенно ужасные имена могут быть отклонены работодателями, а имена в стандартном формате принимаются автоматически.
# machine draft
station-name = Название станции
# machine draft
your-name-has-been-automatically-approve = Ваше имя автоматически одобрено.
# machine draft
your-name-has-been-sent-to-your = Ваше имя отправлено вашим работодателям на утверждение.
# BandaStation: code/game/objects/items/charter.dm
has-designated-your-station-as = { $a1 } переименовал вашу станцию в { $a2 }
# BandaStation: code/game/objects/items/charter.dm
captains-charter = Капитанская хартия
# machine draft
station-charter-for = устав станции { CASE($a1, "gen") }
# machine draft
an-official-document-entrusting-the-gove = Официальный документ, поручающий управление { CASE($a1, "ins") } и окружающим космосом капитану { CASE($a2, "dat") }.
# BandaStation: code/game/objects/items/charter.dm
has-designated-the-as = { $a1 } переименовал { $a2 } в { $a3 }
# BandaStation: code/game/objects/items/charter.dm
captains-banner = Флаг капитана
# machine draft
banner-of = знамя { CASE($a1, "gen") }
# machine draft
the-banner-bears-the-official-coat-of = Знамя несёт официальный герб Нанотрейзен, означающий, что капитан { $a2 } от имени компании заявил права на { CASE($a1, "acc") }.
# machine draft
the-proposed-changes-disappear-from-it-l = Предложенные изменения исчезают из { CASE($a1, "gen") }; похоже, их отклонили.
