# machine draft
the-machine-is-locked-you-are-unable = Машина заблокирована, вы не можете ею пользоваться!
# machine draft
the-panel-must-be-closed-before-operatin = Перед работой с этой машиной панель должна быть закрыта!
# machine draft
deactivated = { CAPITALIZE(CASE($a1, "nom")) } деактивировал{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } { CASE($a2, "acc") }.
# machine draft
you-deactivate = Вы деактивируете { CASE($a1, "acc") }.
# machine draft
you-hear-heavy-droning-fade-out = Вы слышите, как затихает тяжёлый гул.
# machine draft
activated = { CAPITALIZE(CASE($a1, "nom")) } активировал{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } { CASE($a2, "acc") }.
# machine draft
you-activate = Вы активируете { CASE($a1, "acc") }.
# machine draft
you-hear-heavy-droning = Вы слышите тяжёлое гудение.
# machine draft
the-device-must-first-be-secured-to = Устройство сначала нужно закрепить на полу!
# machine draft
you-open-the-panel-and-expose-the = Вы открываете панель и обнажаете проводку.
# machine draft
you-close-the-panel = Вы закрываете панель.
# machine draft
the-bolts-are-covered-unlocking-this-wou = Болты закрыты! Разблокировка втянет крышки.
# machine draft
secured = закреплено
# machine draft
unsecured = не закреплено
# machine draft
shuts-off = { CAPITALIZE(CASE($a1, "nom")) } выключается!
# machine draft
you-need-one-length-of-cable-to = Нужен один моток кабеля, чтобы починить { CASE($a1, "acc") }!
# machine draft
you-begin-to-replace-the-wires = Вы начинаете заменять провода...
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-repair = Вы чините { CASE($a1, "acc") }.
# machine draft
error-access-controller-damaged = Ошибка, контроллер доступа повреждён!
# BandaStation: code/modules/antagonists/space_ninja/equipment/ninja_explosive.dm
access-denied = Доступ запрещен.
# machine draft
you-the-controls = Вы { $a1 ->
        [lock] блокируете
       *[unlock] разблокируете
    } управление.
# machine draft
the-access-controller-is-damaged = Контроллер доступа повреждён!
# machine draft
shuts-down-due-to-lack-of-power = { CAPITALIZE(CASE($a1, "nom")) } отключается из-за нехватки питания!
# machine draft
if-this-message-is-ever-seen-something = Если вы видите это сообщение, что-то не так.
# machine draft
turn-off-the-shield-generator-first = Сначала выключите генератор щита!
# machine draft
unlock-first = сначала отоприте!
# machine draft
malfunctioning = неисправно!
# machine draft
no-access = нет доступа!
# machine draft
locked = заперто!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
unlocked = разблокирован
# BandaStation: code/modules/food_and_drinks/machinery/microwave.dm
not-secured = нужно прикрутить!
# machine draft
needs-to-be-powered-by-wire = должен питаться от провода!
# machine draft
panel-open = панель открыта!
# machine draft
turned-off = { CAPITALIZE(CASE($a1, "nom")) } выключает { CASE($a2, "acc") }.
# machine draft
you-turn-off = Вы выключаете { CASE($a1, "acc") }.
# machine draft
turned-on = { CAPITALIZE(CASE($a1, "nom")) } включил{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } { CASE($a2, "acc") }.
# machine draft
you-turn-on = Вы включаете { CASE($a1, "acc") }.
# machine draft
is-suddenly-occupying-the-same-space-as = { CAPITALIZE(CASE($a1, "nom")) } внезапно занимает то же место, что и { CASE($a2, "nom") }!
# BandaStation: code/game/machinery/computer/apc_control.dm
access-controller-shorted = управление доступами замкнуто
