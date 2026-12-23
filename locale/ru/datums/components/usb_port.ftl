# machine draft
there-is-a-usb-port-on-the = Спереди есть USB-порт.
# machine draft
is-connected-to-by-a-usb-port = { CAPITALIZE(CASE($a1, "nom")) } подключен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к { CASE($a2, "dat") } через USB-порт.
# machine draft
attached-to-with-a-usb-cable = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } подключен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к { CASE($a3, "dat") } USB-кабелем.
# machine draft
usb-already-connected = USB уже подключён
# machine draft
connect-to-a-shell-first = сначала подключитесь к оболочке
# machine draft
too-far-away = слишком далеко
# machine draft
shell-is-locked = оболочка заперта!
# machine draft
snap = *щёлк*
