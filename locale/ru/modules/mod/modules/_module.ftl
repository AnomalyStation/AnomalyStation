# BandaStation: code/modules/antagonists/changeling/powers/defib_grasp.dm
one-of = одну из рук
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
or = {" "}или{" "}
# machine draft
requires-the-mod-unit-to-have-the = Требуется, чтобы у МОД-блока были следующие слоты: { $a1 }
# machine draft
complexity-level = Уровень сложности: { $a1 }
# machine draft
not-equipped = не экипировано!
# machine draft
not-active = не активно!
# machine draft
required-parts-inactive = нужные детали неактивны!
# machine draft
requires-these-slots-to-be-deployed = { CAPITALIZE(CASE($a1, "nom")) } требует, чтобы были свободны слоты: { $a2 }
# BandaStation: code/modules/station_goals/meteor_shield.dm
on-cooldown = на перезарядке!
# machine draft
unpowered = обесточено!
# machine draft
you-cannot-activate-this-right-now = Вы не можете активировать это прямо сейчас.
# machine draft
extended = { CAPITALIZE(CASE($a1, "nom")) } выдвинут{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }
# machine draft
cant-extend = нельзя выдвинуть { CASE($a1, "acc") }!
# machine draft
activated-click-to-use = { CAPITALIZE(CASE($a1, "nom")) } активирован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }, { $a2 }-клик для использования
# machine draft
retracted = { CAPITALIZE(CASE($a1, "nom")) } втянут{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }
# machine draft
deactivated = { CAPITALIZE(CASE($a1, "nom")) } деактивирован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }
# BandaStation: code/modules/mod/modules/modules_ninja.dm
not-enough-charge = недостаточно заряда!
