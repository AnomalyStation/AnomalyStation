# machine draft
use-a-to-set-its-id-to = Используйте { CASE($a1, "acc") }, чтобы установить его ID в соответствие с ID вашего контроллера зажигания.
# machine draft
it-could-be-apart = Это можно { $a1 } на части.
# machine draft
not-enough-fuel = не хватает топлива!
# machine draft
dismantling = разборка { CASE($a1, "gen") }
# machine draft
dismantled = { CAPITALIZE(CASE($a1, "nom")) } разобран{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }
# machine draft
set-the-igniter-controllers-id = Задайте ID контроллера воспламенителя
# machine draft
igniter-id = ID воспламенителя
# machine draft
id-set-to = id установлен на { CASE($a1, "acc") }
# machine draft
you-change-the-id-to = Вы меняете ID на { $a1 }.
# machine draft
set-the-sparker-controllers-id = Задайте ID контроллера искрителя
# machine draft
sparker-id = ID искрителя
# machine draft
disables = { CAPITALIZE(CASE($a1, "nom")) } отключает { CASE($a2, "acc") }!
# machine draft
you-disable-the-connection-to = Вы отключаете соединение с { CASE($a1, "ins") }.
# machine draft
reconnects = { CAPITALIZE(CASE($a1, "nom")) } заново подключает { CASE($a2, "acc") }!
# machine draft
you-fix-the-connection-to = Вы чините соединение с { CASE($a1, "ins") }.
