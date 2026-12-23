# machine draft
the-wheels-and-bottom-storage-of-this = Колёса и нижнее хранилище этой медицинской тележки убраны, оставив на их месте громоздкий поднос.
# machine draft
you-can-click-and-drag-it-to = Вы можете перетащить это на себя, чтобы подобрать, а затем использовать в руке, чтобы превратить в тележку!
# machine draft
you-can-click-and-drag-it-to-2 = Вы можете щёлкнуть и перетащить его на себя, чтобы превратить в поднос!
# machine draft
the-top-is-screwed-on = Крышка <b>привинчена</b>.
# machine draft
s-wheels = { CAPITALIZE($a1) } { $a2 } колёса { CASE($a3, "gen") }.
# machine draft
retracts = втягивает
# machine draft
extends = выдвигает
# machine draft
you-s-wheels = Вы { $a1 ->
        [retract] втягиваете
       *[extend] выдвигаете
    } колёса { CASE($a2, "gen") }.
# machine draft
retract = втянуть
# machine draft
extend = выдвинуть
# machine draft
cant-deploy = нельзя развернуть!
# machine draft
tray-stuck = лоток застрял!
# machine draft
empty = пусто!
# machine draft
you-begin-taking-apart = Вы начинаете разбирать { CASE($a1, "acc") }.
# machine draft
has-been-taken-apart = { CAPITALIZE(CASE($a1, "nom")) } разобран{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
take-a-random-tool = Взять случайный инструмент
# machine draft
take-a-specific-tool = Взять нужный инструмент
