# machine draft
is-in-maintenance-mode-voting-is-not = { CAPITALIZE(CASE($a1, "nom")) } в режиме обслуживания. Голосование сейчас невозможно.
# machine draft
voting = Голосование: <a href='byond://?src={ $a1 };act=toggle_vote'>{ $a2 }</a><br>
# BandaStation: code/__DEFINES/medical.dm
active = Активен
# machine draft
maintenance-mode = Режим обслуживания
# machine draft
one-vote-per-id = Один голос на ID: <a href='byond://?src={ $a1 };act=toggle_auth'>{ $a2 }</a><br>
# BandaStation: code/game/objects/items/cards_ids.dm
yes = Да
# BandaStation: code/game/objects/items/cards_ids.dm
no = Нет
# machine draft
draw-random-vote-raffle = Случайное голосование: <a href='byond://?src={ $a1 };act=raffle'>Розыгрыш</a><br>
# machine draft
shred-votes-shred = Голоса за уничтожение: <a href='byond://?src={ $a1 };act=shred'>Уничтожить</a><br>
# machine draft
tally-votes-tally = Подсчёт голосов: <a href='byond://?src={ $a1 };act=tally'>Подсчитать</a><br>
# machine draft
voting-box = Ящик для голосования
# machine draft
voting-box-operator-authorization-requir = Требуется авторизация оператора урны для голосования!
# machine draft
you-reset-the-voter-buffer-everyone-can = Вы сбрасываете буфер голосующих. Все могут голосовать снова.
# machine draft
you-register-to-your-id-card = Вы регистрируете { CASE($a1, "acc") } на свою ID-карту.
# machine draft
enter-a-new-description = Введите новое описание
# machine draft
vote-description = Описание голосования
# machine draft
requires-a-valid-id-card-to-vote = { CAPITALIZE(CASE($a1, "nom")) } требует действительную ID-карту для голосования!
# machine draft
allows-only-one-vote-per-person = { CAPITALIZE(CASE($a1, "nom")) } допускает только один голос на человека.
# machine draft
you-cast-your-vote = Вы проголосовали.
# machine draft
you-shred-the-current-votes = Вы уничтожаете текущие голоса.
# machine draft
you-can-only-retrieve-votes-if-maintenan = Вы можете забрать голоса, только если активен режим обслуживания!
# machine draft
you-open-vote-retrieval-hatch-and-dump = Вы открываете люк выдачи голосов и высыпаете все голоса.
# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# machine draft
pops-out-random-vote = { CAPITALIZE(CASE($a1, "nom")) } выдаёт случайный голос.
# machine draft
voting-results = <h1>Результаты голосования:</h1><br/><h2>{ $a1 }</h2><hr><ol>
# machine draft
vote = <li>"<span class='vote_box_content'>{ $a1 }</span>" - { $a2 } { $a2 ->
        [one] голос
       *[few] голоса
        [many] голосов
    }.</li>
# machine draft
voting-results-2 = Итоги голосования
# machine draft
prints-out-the-voting-tally = { CAPITALIZE(CASE($a1, "nom")) } печатает итоги голосования.
# machine draft
unregistered-swipe-id-card-to-register-a = <h1> Не зарегистрировано. Приложите ID-карту, чтобы зарегистрироваться оператором урны для голосования </h1>
# machine draft
set-description-set-description = Задать описание: <a href='byond://?src={ $a1 };act=set_desc'>Задать описание</a><br>
# machine draft
reset-voted-ids-reset = Сбросить проголосовавшие ID: <a href='byond://?src={ $a1 };act=reset_voted'>Сбросить</a><br>
