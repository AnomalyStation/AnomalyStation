# machine draft
is-now-deadchat-controllable = { CAPITALIZE(CASE($a1, "nom")) } теперь управляем дедчатом!
# machine draft
ghost-possession = Одержимость призрака!
# machine draft
input-accepted-you-are-now-on-cooldown = Ввод "{ $a1 }" принят. Вы на перезарядке { $a2 } { $a2 ->
        [one] секунду
       *[few] секунды
        [many] секунд
    }.
# machine draft
you-have-voted-for = Вы проголосовали за «{ $a1 }».
# machine draft
has-done-action-new-vote-started-it = <span class='deadsay italics bold'>{ CAPITALIZE(CASE($a1, "nom")) } выполнил{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } действие { $a2 }!<br>Начато новое голосование. Оно закончится через { $a3 } { $a3 ->
        [one] секунду
       *[few] секунды
        [many] секунд
    }.</span>
# machine draft
currently-under-deadchat-control-using-t = { CAPITALIZE(WORD($a1)) } сейчас управляется мёртвым чатом по правилам «{ $a2 ->
        [democracy] демократия
       *[anarchy] анархия
    }»!
# machine draft
your-deadchat-control-inputs-are-still-o = Ваше управление из чата мёртвых ещё перезаряжается: { $a1 } сек.
# machine draft
no-votes-were-cast-this-cycle = <span class='deadsay italics bold'>В этом цикле никто не проголосовал.</span>
# machine draft
type-a-command-into-chat-to-vote = Напишите команду в чат, чтобы проголосовать за действие. Это происходит раз в { $a1 } сек.
# machine draft
type-a-command-into-chat-to-perform = Напишите команду в чат, чтобы выполнить действие. Это можно делать раз в { $a1 } сек.
# machine draft
remove-deadchat-control-from = Отключить управление мертвецким чатом для { CASE($a1, "gen") }?
# machine draft
deadchat-plays = Мертвецкий чат играет за { CASE($a1, "acc") }
# machine draft
deadchat-can-no-longer-control = Мертвецкий чат больше не может управлять { CASE($a1, "ins") }.
# machine draft
command-list = <span class='notice'>Список команд:
# machine draft
your-deadchat-control-inputs-for-are-no = { CAPITALIZE($a1) } <span class='nicegreen'>Ваши команды мертвецкого чата для { CASE($a2, "gen") } больше не на перезарядке.</span>
