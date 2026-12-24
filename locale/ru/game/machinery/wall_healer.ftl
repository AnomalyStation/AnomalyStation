# machine draft
no-wall-to-install-on = нет стены для установки!
# machine draft
charges-by-the-second-though-all-costs = Взимает плату посекундно, хотя при красной тревоге все расходы отменяются.
# machine draft
a-bandage-with = {" "}{ $a1 } повязку: { $a2 }.
# machine draft
purchase = Купить
# machine draft
retrieve = Достать
# machine draft
right-click = правый клик
# machine draft
it-has-bandage-stocked = Запас бинтов: { $a1 }.{ $a2 }
# machine draft
currently-has-in-it = { CAPITALIZE(CASE($a1, "nom")) } сейчас держит внутри { CASE($a3, "acc") }.
# machine draft
currently-is-using-it = { CAPITALIZE(CASE($a1, "nom")) } сейчас им пользуется.
# machine draft
sparks-fly-out-of = Из { CASE($a1, "gen") } летят искры!
# machine draft
safeties-disabled = предохранители отключены
# BandaStation: code/modules/clothing/belts/polymorph_belt.dm
incompatible = несовместимо!
# machine draft
get-closer = подойди ближе!
# machine draft
bring-closer = поднесите { CASE($a1, "acc") } ближе!
# machine draft
removes-hand-from = { CAPITALIZE(CASE($a1, "nom")) } убирает руку из { CASE($a3, "gen") }.
# machine draft
you-remove-your-hand-from = Вы убираете руку из { CASE($a1, "gen") }.
# machine draft
you-hear-a-click = Вы слышите щелчок.
# machine draft
removes-hand-from-and-puts-it-in = { CAPITALIZE(CASE($a1, "nom")) } вынимает руку из { CASE($a3, "gen") } и суёт туда другую.
# machine draft
you-remove-your-hand-from-and-put = Вы убираете руку с { CASE($a1, "gen") } и кладёте её в другую руку.
# machine draft
tries-to-put-hand-in-but-is = { CAPITALIZE(CASE($a1, "nom")) } пытается сунуть руку в { CASE($a3, "acc") }, но аппарат уже занимает { CASE($a4, "nom") }.
# machine draft
you-try-to-put-your-hand-in = Вы пытаетесь сунуть руку в { CASE($a1, "acc") }, но { CAPITALIZE(CASE($a2, "nom")) } уже занят{ GENDER($a2) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } ею.
# machine draft
you-put-your-hand-in-but-it = Вы кладёте руку в { CASE($a1, "acc") }, но { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } не реагирует.
# machine draft
you-remove-s-hand-from = Вы убираете руку { CASE($a1, "gen") } из { CASE($a2, "gen") }.
# machine draft
removes-s-hand-from = { CAPITALIZE(CASE($a1, "nom")) } убирает руку { CASE($a2, "gen") } из { CASE($a3, "gen") }.
# machine draft
remove-your-hand-from = { CAPITALIZE(CASE($a1, "nom")) } убирает вашу руку из { CASE($a2, "gen") }.
# machine draft
you-remove-s-hand-from-and-put = Вы вынимаете руку { CASE($a1, "gen") } из { CASE($a2, "gen") } и суёте туда другую.
# machine draft
removes-your-hand-from-and-puts-it = { CAPITALIZE(CASE($a1, "nom")) } убирает вашу руку с { CASE($a2, "gen") } и перекладывает её в другую вашу руку.
# machine draft
you-try-to-put-s-hand-in = Вы пытаетесь сунуть руку { CASE($a1, "gen") } в { CASE($a2, "acc") }, но { CAPITALIZE(CASE($a3, "nom")) } уже занят{ GENDER($a3) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } ею.
# machine draft
tries-to-put-s-hand-in-but = { CAPITALIZE(CASE($a1, "nom")) } пытается вложить руку { CASE($a2, "gen") } в { CASE($a3, "acc") }, но { $a4 } уже занят{ GENDER($a4) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
tries-to-put-your-hand-in-but = { CAPITALIZE(CASE($a1, "nom")) } пытается вложить вашу руку в { CASE($a2, "acc") }, но { $a3 } уже занят{ GENDER($a3) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
puts-your-hand-in-but-it-doesnt = { CAPITALIZE(CASE($a1, "nom")) } кладёт вашу руку в { CASE($a2, "acc") }, но { GENDER($a2) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } не реагирует.
# machine draft
you-try-to-retrieve-some-gauze-but = Вы пытаетесь достать бинт, но { CAPITALIZE(CASE($a1, "nom")) } не отвечает.
# machine draft
you-try-to-retrieve-some-gauze-but-2 = Вы пытаетесь достать бинт, но в { CASE($a1, "pre") } он закончился.
# machine draft
no-id-card-found-aborting = ID-карта не найдена. Отмена.
# machine draft
retrieves-from = { CAPITALIZE(CASE($a1, "nom")) } достаёт { CASE($a2, "acc") } из { CASE($a3, "gen") }.
# machine draft
you-retrieve-from = Вы достаёте { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
you-try-to-restock-with-but-it = Вы пытаетесь пополнить запасы { CASE($a1, "gen") } с помощью { CASE($a2, "gen") }, но оно, кажется, прилипло к вашей руке.
# machine draft
restocks-with = { CAPITALIZE(CASE($a1, "nom")) } пополняет { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
you-restock-with = Вы пополняете { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# machine draft
nothing-happens-seems-doesnt-recognize-n = Ничего не происходит. { CAPITALIZE(CASE($a1, "nom")) }, кажется, не распознаёт { $a2 ->
         [limbs] неорганические конечности
        *[beings] неорганических существ
    }.
# machine draft
limbs = конечности
# machine draft
beings = существа
# machine draft
nothing-happens-seems-cant-find-any-expo = Ничего не происходит. Похоже, { CAPITALIZE(CASE($a1, "nom")) } не находит открытой плоти для работы.
# machine draft
you-feel-a-sharp-pain-as-the = Вы чувствуете резкую боль: аппарат даёт сбой, вонзая в вас несколько инструментов и игл!
# BandaStation: code/modules/language/beachbum.dm
body = тело
# machine draft
nothing-happens-seems-like-needs-to-rech = Ничего не происходит. Похоже, { CAPITALIZE(CASE($a1, "nom")) } нужно перезарядиться.
# machine draft
nothing-happens-seems-like-youre-in-good = Ничего не происходит. Кажется, вы и так в достаточно хорошей форме.
# machine draft
puts-hand-in-and-immediately-some-kind = { CAPITALIZE(CASE($a1, "nom")) } суёт руку в { CASE($a3, "acc") }, и какой-то датчик тут же сканирует эту руку.
# machine draft
you-put-your-hand-in-and-immediately = Вы суёте руку в { CASE($a1, "acc") }, и какой-то датчик тут же сканирует вашу руку.
# machine draft
puts-hand-in-but-it-doesnt-respond = { CAPITALIZE(CASE($a1, "nom")) } суёт руку в { CASE($a3, "acc") }, но ответа нет. Похоже, аппарат неисправен.
# machine draft
you-put-s-hand-in-and-immediately = Вы суёте руку { CASE($a1, "gen") } в { CASE($a2, "acc") }, и какой-то датчик тут же сканирует эту руку.
# machine draft
puts-your-hand-in-and-immediately-some = { CAPITALIZE(CASE($a1, "nom")) } суёт вашу руку в { CASE($a2, "acc") }, и какой-то датчик тут же сканирует вашу руку.
# machine draft
you-put-s-hand-in-but-it = Вы суёте руку { CASE($a1, "gen") } в { CASE($a2, "acc") }, но ответа нет. Похоже, аппарат неисправен.
# machine draft
you-try-to-retrieve-some-gauze-but-3 = Вы пытаетесь достать марлю, но она застревает в окне выдачи.
# machine draft
several-instruments-and-syringes-work-on = Несколько инструментов и шприцев трудятся над участком: { WORD($a1) }. Вам становится немного лучше.
# machine draft
deconstruct = Разобрать
# machine draft
panel = { $a1 ->
    [Close] Закрыть панель
    [close] Закрыть панель
   *[Open] Открыть панель
 }
# machine draft
restock = Пополнить
# machine draft
heal-self = Вылечить себя
# machine draft
get-gauze = Взять марлю
# machine draft
text = { WORD($a1) } { WORD($a2) }
