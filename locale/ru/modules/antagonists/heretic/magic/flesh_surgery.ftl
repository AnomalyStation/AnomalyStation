# BandaStation: code/modules/antagonists/heretic/magic/flesh_surgery.dm
already-in-good-condition = уже в хорошем состоянии!
# BandaStation: code/datums/elements/wall_tearer.dm
interrupted = прервано!
# BandaStation: code/modules/antagonists/heretic/magic/flesh_surgery.dm
are-you-sure = Вы уверены?
# BandaStation: code/modules/projectiles/guns/ballistic.dm
removed = снятие { CASE($a1, "gen") }
# machine draft
insert-organ = Вставить орган
# machine draft
extract-organ = Извлечь орган
# machine draft
heal-minion = Исцелить прислужника
# machine draft
heal-summon = Исцелить призванное существо
# machine draft
pick-up-organ = Подобрать орган
# machine draft
heal-organ = Исцелить орган
# machine draft
already-holding-organ = вы уже держите орган!
# machine draft
cybernetic-organs-not-allowed = кибернетические органы не подходят!
# machine draft
couldnt-grab-organ = не удалось схватить орган!
# machine draft
drop-held-organ-first = сначала бросьте орган!
# machine draft
healing-organ = исцеление органа...
# machine draft
organ-healed = орган исцелён
# machine draft
s-hand-glows-a-brilliant-red-as = Рука { CASE($a1, "gen") } вспыхивает ярко-красным, восстанавливая { CASE($a4, "acc") } { $a5 ->
        [perfect] до идеального состояния!
       *[other] до лучшего состояния!
    }
# machine draft
your-hand-glows-a-brilliant-red-as = Ваша рука вспыхивает ярко-красным, и вы восстанавливаете { CASE($a1, "acc") } { $a2 ->
        [perfect] до идеального состояния!
       *[other] до лучшего состояния!
    }
# machine draft
healing = { $a1 ->
        [minion] лечение прислужника...
       *[other] лечение призванного существа...
    }
# machine draft
healed = { $a1 ->
        [minion] прислужник исцелён
       *[other] призванное существо исцелено
    }
# machine draft
s-hand-glows-a-brilliant-red-as-2 = Рука { CASE($a1, "gen") } вспыхивает ярко-красным, восстанавливая { CASE($a4, "acc") } до хорошего состояния!
# machine draft
your-hand-glows-a-brilliant-red-as-2 = Ваша рука вспыхивает ярко-красным, и вы восстанавливаете { CASE($a1, "acc") } до хорошего состояния!
# machine draft
no-organs = нет органов!
# machine draft
no-organs-there = там нет органов!
# machine draft
which-organ-do-you-want-to-extract = Какой орган вы хотите извлечь?
# machine draft
are-you-sure-you-want-to-remove = Вы уверены, что хотите извлечь собственный орган ({ $a1 })?
# machine draft
s-hand-glows-a-brilliant-red-as-3 = Рука { CASE($a1, "gen") } вспыхивает ярко-красным и погружается прямо в { CASE($a5, "acc") } { CASE($a1, "gen") }!
# machine draft
your-hand-glows-a-brilliant-red-as-3 = Ваша рука вспыхивает ярко-красным, и вы запускаете её прямо себе в { CASE($a1, "acc") }!
# machine draft
s-hand-glows-a-brilliant-red-as-4 = Рука { CASE($a1, "gen") } вспыхивает ярко-красным и погружается прямо в { CASE($a5, "acc") } { CASE($a4, "gen") }!
# machine draft
s-hand-glows-a-brilliant-red-as-5 = Рука { CASE($a1, "gen") } вспыхивает ярко-красным и погружается прямо вам в { CASE($a4, "acc") }!
# machine draft
extracting = извлечение: { $a1 }...
# machine draft
pulls-own-out-of = { CAPITALIZE(CASE($a1, "nom")) } вырывает у себя из { CASE($a5, "gen") } { CASE($a3, "acc") }!!
# machine draft
you-pull-your-own-out-of-your = Вы вырываете у себя из { CASE($a2, "gen") } { CASE($a1, "acc") }!!
# machine draft
pulls-s-out-of = { CAPITALIZE(CASE($a1, "nom")) } вырывает { CASE($a3, "acc") } из { CASE($a5, "gen") } { CASE($a2, "gen") }!!
# machine draft
pulls-your-out-of-your = { CAPITALIZE(CASE($a1, "nom")) } вырывает у вас из { CASE($a3, "gen") } { CASE($a2, "acc") }!!
# machine draft
nowhere-for-organ-to-go = органу некуда встать!
# machine draft
cant-replace-organ = нельзя заменить орган!
# machine draft
are-you-sure-you-want-to-replace = Вы уверены, что хотите заменить свой орган ({ $a1 }) на нефункциональный ({ $a2 })?
# machine draft
s-hand-glows-a-brilliant-red-as-6 = Рука { CASE($a1, "gen") } вспыхивает ярко-красным и начинает с силой вставлять { CASE($a4, "acc") } себе в { $a6 ->
         [l_arm] левую руку
         [r_arm] правую руку
         [l_leg] левую ногу
         [r_leg] правую ногу
        *[other] { CASE($a6, "acc") }
    }!!
# machine draft
you-begin-forcing-into-your = Вы начинаете с силой вставлять { CASE($a1, "acc") } в своё тело ({ $a2 })!
# machine draft
s-hand-glows-a-brilliant-red-as-7 = Рука { CASE($a1, "gen") } вспыхивает ярко-красным и начинает с силой вставлять { CASE($a4, "acc") } в { $a6 ->
         [l_arm] левую руку
         [r_arm] правую руку
         [l_leg] левую ногу
         [r_leg] правую ногу
        *[other] { CASE($a6, "acc") }
    } { CASE($a5, "gen") }!!
# machine draft
you-begin-forcing-into-s = Вы начинаете с силой вставлять { CASE($a1, "acc") } в тело { CASE($a2, "gen") } ({ $a3 }).
# machine draft
inserting = вставка { CASE($a1, "gen") }...
# machine draft
crams-into-own = { CAPITALIZE(CASE($a1, "nom")) } запихивает { CASE($a2, "acc") } себе в { $a4 ->
         [l_arm] левую руку
         [r_arm] правую руку
         [l_leg] левую ногу
         [r_leg] правую ногу
        *[other] { CASE($a4, "acc") }
    }!
# machine draft
forcing-out = , вытесняя { CASE($a2, "acc") }
# machine draft
you-finish-inserting-into-your = Вы заканчиваете вставлять { CASE($a1, "acc") } в своё тело ({ $a2 })
# machine draft
forcing-out-your = , вытесняя ваш орган: { $a1 }
# machine draft
crams-into-s = { CAPITALIZE(CASE($a1, "nom")) } запихивает { CASE($a2, "acc") } в тело { CASE($a3, "gen") } ({ $a4 })
# machine draft
you-finish-inserting-into-s = Вы заканчиваете вставлять { CASE($a1, "acc") } в тело { CASE($a2, "gen") } ({ $a3 })
# machine draft
inserted = вставлено: { $a1 }
